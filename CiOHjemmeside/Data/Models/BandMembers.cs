namespace CiOHjemmeside.Data.Models
{
    /// <summary>
    /// Bandets medlemmer i den raekkefoelge de vises paa forsiden
    /// (samme raekkefoelge som paa bandbilledet, fra venstre).
    /// Slug bruges i URL'en til hvert medlems bio-side: /band/{slug}.
    /// </summary>
    public static class BandMembers
    {
        public sealed record Member(string Slug, string Name, string Role);

        public static readonly IReadOnlyList<Member> All = new[]
        {
            new Member("sebastian-viuf", "Sebastian Viuf", "Guitar"),
            new Member("bjarke-pallisgaard", "Bjarke Pallisgaard", "Vocals"),
            new Member("henrik-morch", "Henrik Mørch", "Drums"),
            new Member("kristofer-ingi", "Kristofer Ingi", "Guitar")
        };

        public static Member? FindBySlug(string? slug) =>
            All.FirstOrDefault(m => string.Equals(m.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }
}
