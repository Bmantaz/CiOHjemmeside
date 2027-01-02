using CiOHjemmeside.Data.Models;
using Dapper;

namespace CiOHjemmeside.Data.Services
{
    public class CalendarEventService : ICalendarEventService
    {
        private readonly IDbConnectionFactory _connectionFactory;

        // Brugernavnet hentes med, saa kalenderen kan vise HVEM der fx "kan ikke".
        private const string SelectColumns = @"
            e.id, e.title, e.eventtype, e.starttime, e.endtime, e.isallday, e.notes, e.createdbyuserid,
            u.username AS CreatedByUsername";

        public CalendarEventService(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>
        /// Henter alle events der OVERLAPPER perioden [startTime, endTime] – ogsaa events
        /// der starter foer perioden men slutter i den (fx en oeveweekend hen over et maanedsskifte).
        /// </summary>
        public async Task<IEnumerable<CalendarEvent>> GetEventsForPeriodAsync(DateTime startTime, DateTime endTime)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();
            var sql = $@"
                SELECT {SelectColumns}
                FROM calendarevents e
                LEFT JOIN users u ON u.id = e.createdbyuserid
                WHERE e.starttime < @RangeEnd
                  AND COALESCE(e.endtime, e.starttime) >= @RangeStart
                ORDER BY e.starttime ASC";

            // Hele dage: fra starten af foerste dag til og med sidste dag.
            return await connection.QueryAsync<CalendarEvent>(sql, new
            {
                RangeStart = startTime.Date,
                RangeEnd = endTime.Date.AddDays(1)
            });
        }

        public async Task<CalendarEvent?> GetByIdAsync(int id)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();
            var sql = $@"
                SELECT {SelectColumns}
                FROM calendarevents e
                LEFT JOIN users u ON u.id = e.createdbyuserid
                WHERE e.id = @Id";
            return await connection.QuerySingleOrDefaultAsync<CalendarEvent>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(CalendarEvent calendarEvent)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();
            var sql = @"
                INSERT INTO calendarevents
                    (title, eventtype, starttime, endtime, isallday, notes, createdbyuserid)
                VALUES
                    (@Title, @EventType, @StartTime, @EndTime, @IsAllDay, @Notes, @CreatedByUserId)
                RETURNING id";

            return await connection.QuerySingleAsync<int>(sql, calendarEvent);
        }

        public async Task<bool> UpdateAsync(CalendarEvent calendarEvent)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();

            // Opretteren (createdbyuserid) aendres bevidst ikke ved redigering.
            var sql = @"
                UPDATE calendarevents SET
                    title = @Title,
                    eventtype = @EventType,
                    starttime = @StartTime,
                    endtime = @EndTime,
                    isallday = @IsAllDay,
                    notes = @Notes
                WHERE id = @Id";

            var affectedRows = await connection.ExecuteAsync(sql, calendarEvent);
            return affectedRows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = await _connectionFactory.CreateConnectionAsync();
            var sql = @"DELETE FROM calendarevents WHERE id = @Id";
            var affectedRows = await connection.ExecuteAsync(sql, new { Id = id });
            return affectedRows > 0;
        }
    }
}
