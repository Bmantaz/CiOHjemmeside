using CiOHjemmeside.Data.Models;
using Dapper;

namespace CiOHjemmeside.Data.Services
{
    public class SalesService : ISalesService
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<SalesService> _logger;

        public SalesService(IDbConnectionFactory connectionFactory, ILogger<SalesService> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        public async Task<List<ProductGroup>> GetAllProductGroupsWithVariantsAsync()
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();

            const string sql = @"
                SELECT 
                    g.id, g.groupname, g.imageurl, g.tracksstock,
                    v.id, v.productgroupid, v.variantname, v.stockquantity, v.price
                FROM productgroups g
                LEFT JOIN productvariants v ON g.id = v.productgroupid
                ORDER BY g.groupname, v.variantname";

            var groupDict = new Dictionary<int, ProductGroup>();

            await connection.QueryAsync<ProductGroup, ProductVariant, ProductGroup>(
                sql,
                (group, variant) =>
                {
                    if (!groupDict.TryGetValue(group.Id, out var currentGroup))
                    {
                        currentGroup = group;
                        currentGroup.Variants = new List<ProductVariant>();
                        groupDict.Add(group.Id, currentGroup);
                    }

                    if (variant != null && variant.Id > 0)
                    {
                        currentGroup.Variants.Add(variant);
                    }

                    return currentGroup;
                },
                splitOn: "id");

            return groupDict.Values.ToList();
        }

        public async Task RecordSaleAsync(int soldByUserId, IEnumerable<SaleItemInput> items, DateTime? soldAtUtc = null, int? concertId = null, string? sellerName = null)
        {
            var normalizedItems = items.Where(i => i.Quantity > 0).ToList();
            if (!normalizedItems.Any()) return;

            using var connection = await _connectionFactory.CreateConnectionAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                var soldAt = soldAtUtc ?? DateTime.UtcNow;
                var totalAmount = normalizedItems.Sum(i => i.Quantity * i.UnitPrice);

                // 1. Opret salgs-hovedpost
                var saleId = await connection.QuerySingleAsync<int>(
                    @"INSERT INTO sales (soldat, soldbyuserid, totalamount, concertid, sellername)
                      VALUES (@SoldAt, @SoldByUserId, @TotalAmount, @ConcertId, @SellerName)
                      RETURNING id",
                    new
                    {
                        SoldAt = soldAt,
                        SoldByUserId = soldByUserId,
                        TotalAmount = totalAmount,
                        ConcertId = concertId,
                        SellerName = string.IsNullOrWhiteSpace(sellerName) ? null : sellerName.Trim()
                    },
                    transaction);

                foreach (var item in normalizedItems)
                {
                    // 2. Indsæt salgslinje
                    await connection.ExecuteAsync(
                        @"INSERT INTO saleitems (saleid, productgroupname, variantname, quantity, unitprice, lineamount)
                          VALUES (@SaleId, @ProductGroupName, @VariantName, @Quantity, @UnitPrice, @LineAmount)",
                        new
                        {
                            SaleId = saleId,
                            item.ProductGroupName,
                            item.VariantName,
                            item.Quantity,
                            item.UnitPrice,
                            LineAmount = item.Quantity * item.UnitPrice
                        },
                        transaction);

                    // 3. Lås varianten og verificér at der er nok på lager, før vi trækker fra det.
                    // FOR UPDATE forhindrer to samtidige salg i at overtrække samme variant.
                    var stock = await connection.QuerySingleOrDefaultAsync<StockRow>(
                        @"SELECT v.stockquantity AS StockQuantity, g.tracksstock AS TracksStock
                          FROM productvariants v
                          JOIN productgroups g ON g.id = v.productgroupid
                          WHERE v.variantname = @VariantName
                          AND g.id = (SELECT id FROM productgroups WHERE groupname = @ProductGroupName LIMIT 1)
                          FOR UPDATE OF v",
                        new { item.VariantName, item.ProductGroupName },
                        transaction);

                    if (stock == null)
                    {
                        throw new InvalidOperationException(
                            $"Varianten '{item.VariantName}' under '{item.ProductGroupName}' findes ikke på lager.");
                    }

                    // Uden lagerstyring (fx klistermaerker): salget registreres, lageret roeres ikke.
                    if (!stock.TracksStock)
                    {
                        continue;
                    }

                    var currentStock = stock.StockQuantity;
                    if (currentStock < item.Quantity)
                    {
                        throw new InvalidOperationException(
                            $"Ikke nok på lager af '{item.VariantName}' ({item.ProductGroupName}). " +
                            $"Ønsket: {item.Quantity}, på lager: {currentStock}.");
                    }

                    // 4. Opdater det faktiske lager i databasen
                    await connection.ExecuteAsync(
                        @"UPDATE productvariants 
                          SET stockquantity = stockquantity - @Quantity 
                          WHERE variantname = @VariantName 
                          AND productgroupid = (SELECT id FROM productgroups WHERE groupname = @ProductGroupName LIMIT 1)",
                        new { item.Quantity, item.VariantName, item.ProductGroupName },
                        transaction);
                }

                transaction.Commit();
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogWarning(ex, "Salg kunne ikke gennemføres for bruger {SoldByUserId}. Transaktionen er rullet tilbage.", soldByUserId);
                throw;
            }
        }

        public async Task<List<VenueSalesSummary>> GetSalesByVenueAsync(DateTime from, DateTime to)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();

            // Grupperer paa koncert. Salg uden koncert (concertid IS NULL) falder
            // sammen i én "Ukendt"-gruppe, saa historiske salg stadig taeller med.
            const string sql = @"
                SELECT
                    c.id AS ConcertId,
                    COALESCE(c.venuename, 'Ukendt') AS VenueName,
                    c.city AS City,
                    c.country AS Country,
                    c.eventdate AS EventDate,
                    COALESCE(SUM(si.quantity), 0)::int AS TotalItemsSold,
                    COALESCE(SUM(si.lineamount), 0)::numeric AS TotalRevenue
                FROM sales s
                JOIN saleitems si ON si.saleid = s.id
                LEFT JOIN concerts c ON c.id = s.concertid
                WHERE s.soldat >= @From AND s.soldat < @To
                GROUP BY c.id, c.venuename, c.city, c.country, c.eventdate
                HAVING COALESCE(SUM(si.quantity), 0) > 0
                ORDER BY TotalItemsSold DESC";

            var rows = await connection.QueryAsync<VenueSalesSummary>(
                sql,
                new { From = from.Date, To = to.Date.AddDays(1) });

            return rows.ToList();
        }

        public async Task<List<SellerSalesSummary>> GetSalesBySellerAsync(DateTime from, DateTime to)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();

            // Antal salg taelles paa sales-niveau, varer/omsaetning paa linje-niveau.
            const string sql = @"
                SELECT
                    COALESCE(s.sellername, 'Ukendt') AS SellerName,
                    COUNT(DISTINCT s.id)::int AS SaleCount,
                    COALESCE(SUM(si.quantity), 0)::int AS TotalItemsSold,
                    COALESCE(SUM(si.lineamount), 0)::numeric AS TotalRevenue
                FROM sales s
                JOIN saleitems si ON si.saleid = s.id
                WHERE s.soldat >= @From AND s.soldat < @To
                GROUP BY COALESCE(s.sellername, 'Ukendt')
                ORDER BY TotalRevenue DESC";

            var rows = await connection.QueryAsync<SellerSalesSummary>(
                sql,
                new { From = from.Date, To = to.Date.AddDays(1) });

            return rows.ToList();
        }

        public Task<SalesStatisticsResult> GetStatisticsForDateAsync(DateTime date)
        {
            return GetStatisticsForRangeInternalAsync(date.Date, date.Date, date.Date.AddDays(1));
        }

        public Task<SalesStatisticsResult> GetStatisticsForRangeAsync(DateTime from, DateTime to)
        {
            return GetStatisticsForRangeInternalAsync(from.Date, from.Date, to.Date.AddDays(1));
        }

        private async Task<SalesStatisticsResult> GetStatisticsForRangeInternalAsync(DateTime resultDate, DateTime rangeStart, DateTime rangeEndExclusive)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();

            var rows = (await connection.QueryAsync<SalesStatisticRow>(
                @"SELECT
                      si.productgroupname AS ProductGroupName,
                      si.variantname AS VariantName,
                      SUM(si.quantity)::int AS TotalSold,
                      COALESCE(SUM(si.lineamount), 0)::numeric AS Revenue
                  FROM sales s
                  INNER JOIN saleitems si ON si.saleid = s.id
                  WHERE s.soldat >= @RangeStart AND s.soldat < @RangeEnd
                  GROUP BY si.productgroupname, si.variantname
                  ORDER BY si.productgroupname, si.variantname",
                new { RangeStart = rangeStart, RangeEnd = rangeEndExclusive })).ToList();

            var summary = await connection.QuerySingleAsync<SalesSummaryRow>(
                @"SELECT
                      COALESCE(SUM(si.quantity), 0)::int AS TotalItemsSold,
                      COALESCE(SUM(si.lineamount), 0)::numeric AS TotalRevenue
                  FROM sales s
                  INNER JOIN saleitems si ON si.saleid = s.id
                  WHERE s.soldat >= @RangeStart AND s.soldat < @RangeEnd",
                new { RangeStart = rangeStart, RangeEnd = rangeEndExclusive });

            return new SalesStatisticsResult
            {
                Date = resultDate,
                Rows = rows,
                TotalItemsSold = summary.TotalItemsSold,
                TotalRevenue = summary.TotalRevenue
            };
        }

        public async Task<List<DailySalesSummary>> GetDailySalesSummaryAsync(DateTime from, DateTime to)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();

            var rangeStart = from.Date;
            var rangeEnd = to.Date.AddDays(1);

            var rows = (await connection.QueryAsync<DailySalesSummary>(
                @"SELECT
                      date_trunc('day', s.soldat)::date AS Date,
                      COALESCE(SUM(si.quantity), 0)::int AS TotalItemsSold,
                      COALESCE(SUM(si.lineamount), 0)::numeric AS TotalRevenue
                  FROM sales s
                  INNER JOIN saleitems si ON si.saleid = s.id
                  WHERE s.soldat >= @RangeStart AND s.soldat < @RangeEnd
                  GROUP BY date_trunc('day', s.soldat)
                  ORDER BY date_trunc('day', s.soldat)",
                new { RangeStart = rangeStart, RangeEnd = rangeEnd })).ToList();

            return rows;
        }

        private class StockRow
        {
            public int StockQuantity { get; set; }
            public bool TracksStock { get; set; }
        }

        private class SalesSummaryRow
        {
            public int TotalItemsSold { get; set; }
            public decimal TotalRevenue { get; set; }
        }
    }
}