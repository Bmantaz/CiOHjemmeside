using Dapper;

namespace CiOHjemmeside.Data.Services
{
    /// <summary>
    /// Runs all schema-creation/migration DDL once at application startup.
    /// This replaces the previous pattern of running CREATE TABLE IF NOT EXISTS /
    /// ALTER TABLE ADD COLUMN IF NOT EXISTS on every request inside individual
    /// service methods, which added unnecessary DDL overhead to every query.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(IDbConnectionFactory connectionFactory)
        {
            using var connection = await connectionFactory.CreateConnectionAsync();

            const string sql = @"
                CREATE TABLE IF NOT EXISTS sales (
                    id SERIAL PRIMARY KEY,
                    soldat TIMESTAMPTZ NOT NULL,
                    soldbyuserid INT NOT NULL,
                    totalamount NUMERIC(10,2) NOT NULL
                );
                CREATE TABLE IF NOT EXISTS saleitems (
                    id SERIAL PRIMARY KEY,
                    saleid INT NOT NULL REFERENCES sales(id) ON DELETE CASCADE,
                    productgroupname TEXT NOT NULL,
                    variantname TEXT NOT NULL,
                    quantity INT NOT NULL,
                    unitprice NUMERIC(10,2) NOT NULL,
                    lineamount NUMERIC(10,2) NOT NULL
                );
                CREATE INDEX IF NOT EXISTS idx_sales_soldat ON sales (soldat);
                CREATE INDEX IF NOT EXISTS idx_saleitems_saleid ON saleitems (saleid);

                CREATE TABLE IF NOT EXISTS epkassets (
                    id SERIAL PRIMARY KEY,
                    category TEXT NOT NULL,
                    title TEXT NOT NULL,
                    filename TEXT NOT NULL,
                    contenttype TEXT NOT NULL,
                    filesize BIGINT NOT NULL,
                    content BYTEA NOT NULL,
                    thumbnail BYTEA,
                    sortorder INT NOT NULL DEFAULT 0,
                    uploadedat TIMESTAMPTZ NOT NULL
                );
                CREATE INDEX IF NOT EXISTS idx_epkassets_category ON epkassets (category, sortorder);

                -- Produktbilleder gemmes i databasen (ikke wwwroot), saa de overlever en ny deploy.
                ALTER TABLE productgroups ADD COLUMN IF NOT EXISTS imagedata BYTEA;
                ALTER TABLE productgroups ADD COLUMN IF NOT EXISTS imagecontenttype TEXT;

                -- false = ingen lagerstyring (fx klistermaerker). Eksisterende produkter beholder lagerstyring.
                ALTER TABLE productgroups ADD COLUMN IF NOT EXISTS tracksstock BOOLEAN NOT NULL DEFAULT true;

                ALTER TABLE concerts ADD COLUMN IF NOT EXISTS otherbands TEXT;
                ALTER TABLE concerts ADD COLUMN IF NOT EXISTS facebookeventlink TEXT;

                ALTER TABLE users ADD COLUMN IF NOT EXISTS isactive BOOLEAN NOT NULL DEFAULT true;
                ALTER TABLE users ADD COLUMN IF NOT EXISTS mustresetpassword BOOLEAN NOT NULL DEFAULT false;

                -- Knytter et salg til en konkret koncert, saa vi kan se HVOR merch er solgt.
                -- Nullable, fordi aeldre salg ikke har en lokation (vises som 'Ukendt').
                ALTER TABLE sales ADD COLUMN IF NOT EXISTS concertid INT NULL REFERENCES concerts(id) ON DELETE SET NULL;
                CREATE INDEX IF NOT EXISTS idx_sales_concertid ON sales (concertid);

                -- Hvem stod bag disken. soldbyuserid er den indloggede konto (ofte den
                -- faelles 'Sales'-bruger), sellername er det bandmedlem der faktisk solgte.
                -- Nullable, fordi aeldre salg ikke har en saelger (vises som 'Ukendt').
                ALTER TABLE sales ADD COLUMN IF NOT EXISTS sellername TEXT NULL;

                -- Heldags-events i kalenderen. Aeldre raekker er false; Kan ikke (Unavailable) behandles altid som hel dag i koden.
                ALTER TABLE calendarevents ADD COLUMN IF NOT EXISTS isallday BOOLEAN NOT NULL DEFAULT false;

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'calendarevents_eventtype_check') THEN
                        ALTER TABLE calendarevents DROP CONSTRAINT calendarevents_eventtype_check;
                    END IF;
                    ALTER TABLE calendarevents
                        ADD CONSTRAINT calendarevents_eventtype_check
                        CHECK (eventtype IN ('Gig','Practice','Discord','Other','Unavailable'));
                END $$;
            ";

            await connection.ExecuteAsync(sql);
        }
    }
}
