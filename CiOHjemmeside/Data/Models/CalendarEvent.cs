using System.ComponentModel.DataAnnotations.Schema;

namespace CiOHjemmeside.Data.Models
{
    [Table("calendarevents")]
    public class CalendarEvent
    {
        public const string TypeGig = "Gig";
        public const string TypePractice = "Practice";
        public const string TypeDiscord = "Discord";
        public const string TypeOther = "Other";
        public const string TypeUnavailable = "Unavailable";

        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;

        // "Gig", "Practice", "Discord", "Other", "Unavailable" ("Kan ikke")
        public string EventType { get; set; } = string.Empty;

        /// <summary>
        /// Start. For heldags-events er klokkeslaettet 00:00 og uden betydning.
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// Slut. Kan ligge paa en senere dato: eventet vises saa paa alle dagene.
        /// For heldags-events er det sidste dag (klokkeslaet uden betydning). Null = kun startdagen.
        /// </summary>
        public DateTime? EndTime { get; set; }

        public bool IsAllDay { get; set; }

        public string? Notes { get; set; }

        public int CreatedByUserId { get; set; }

        /// <summary>Brugernavnet paa den der oprettede eventet (hentes via join).</summary>
        public string? CreatedByUsername { get; set; }

        [NotMapped]
        public User? CreatedByUser { get; set; }

        public bool IsUnavailable => EventType == TypeUnavailable;

        /// <summary>"Kan ikke" er altid en hel dag, ogsaa for aeldre raekker uden isallday.</summary>
        public bool IsWholeDay => IsAllDay || IsUnavailable;

        public DateTime FirstDay => StartTime.Date;

        public DateTime LastDay
        {
            get
            {
                var last = (EndTime ?? StartTime).Date;
                return last < FirstDay ? FirstDay : last;
            }
        }

        public bool IsMultiDay => LastDay > FirstDay;

        public bool OccursOn(DateTime day) => day.Date >= FirstDay && day.Date <= LastDay;
    }
}
