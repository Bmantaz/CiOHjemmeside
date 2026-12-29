namespace CiOHjemmeside.Data.Models
{
    /// <summary>
    /// Bandets medlemmer i den raekkefoelge de vises paa forsiden
    /// (samme raekkefoelge som paa bandbilledet, fra venstre).
    /// Slug bruges i URL'en til hvert medlems bio-side: /band/{slug}.
    ///
    /// Bio-tekster: et felt der er null vises som en tydelig pladsholder paa siden,
    /// saa man kan se hvad der mangler. Udfyld blot feltet for at erstatte den.
    /// </summary>
    public static class BandMembers
    {
        public sealed record GearItem(string Category, string Item);

        public sealed record MemberBio(
            string[]? WhoIs = null,
            string[]? Inspiration = null,
            string[]? Development = null,
            GearItem[]? Gear = null);

        public sealed record Member(string Slug, string Name, string Role, string PhotoUrl, MemberBio Bio)
        {
            public string FirstName => Name.Split(' ')[0];
        }

        public static readonly IReadOnlyList<Member> All = new[]
        {
            new Member("sebastian-viuf", "Sebastian Viuf", "Guitar", "/images/members/sebastian-viuf.jpg", new MemberBio(
                WhoIs: new[]
                {
                    "Sebastian has spent years refining his craft and developing a distinct musical identity."
                },
                Inspiration: new[]
                {
                    "Sebastian draws inspiration from a diverse range of sonic landscapes, including Vildhjarta, Unseen Faith, Humanity's Last Breath and Silent Planet."
                },
                Development: new[]
                {
                    "Blending crushing, hard-hitting riffs with dark, melancholic atmospheres, he brings together elements from multiple sources to Cursed Into Oblivion's soundscape."
                },
                Gear: new[]
                {
                    new GearItem("Guitars", "Ibanez"),
                    new GearItem("Amp", "Quad Cortex"),
                    new GearItem("Wireless system", "NUX"),
                    new GearItem("In-ear", "LD Systems")
                })),

            new Member("bjarke-pallisgaard", "Bjarke Pallisgaard", "Vocals", "/images/members/bjarke-pallisgaard.jpg", new MemberBio(
                WhoIs: new[]
                {
                    "Born and raised in Thy, Bjarke is educated at the Royal Academy of Music, Aarhus."
                },
                Inspiration: new[]
                {
                    "Bjarke draws his inspiration from Humanity's Last Breath, Whitechapel, Gojira and Slaughter to Prevail."
                },
                Development: new[]
                {
                    "Bjarke brings an intense and uncompromising vocal presence to Cursed Into Oblivion's sound. Combining raw vocal power with chaotic lyrical expression, his delivery moves between aggression, intensity and dark emotional depth.",
                    "His approach to vocals adds another layer of heaviness and character to the band's already crushing sound, making his voice an integral part of Cursed Into Oblivion's identity."
                },
                Gear: new[]
                {
                    new GearItem("Microphones", "sE Electronics"),
                    new GearItem("In-ear & wireless", "Sennheiser")
                })),

            new Member("henrik-morch", "Henrik Mørch", "Drums", "/images/members/henrik-morch.jpg", new MemberBio(
                WhoIs: new[]
                {
                    "Henrik is a co-founder of Cursed Into Oblivion and has been the band's drummer since its formation in 2019."
                },
                Inspiration: new[]
                {
                    "With musical influences ranging from Architects, President and Silent Planet to Allt and Humanity's Last Breath, Henrik draws inspiration from the modern metalcore and deathcore scene. His musical approach combines the intensity and heaviness of modern metal with a strong focus on rhythm, precision and dynamics."
                },
                Development: new[]
                {
                    "As one of the founding members, Henrik has been part of shaping the band's identity and sound from the very beginning."
                },
                Gear: new[]
                {
                    new GearItem("Drums", "TAMA"),
                    new GearItem("Cymbals", "Paiste & Meinl"),
                    new GearItem("Pedals", "Trick"),
                    new GearItem("Drumsticks", "ProMark")
                })),

            new Member("kristofer-ingi", "Kristófer Ingi", "Guitar", "/images/members/kristofer-ingi.jpg", new MemberBio(
                WhoIs: new[]
                {
                    "Originally from Iceland, Kristófer is a co-founder of Cursed Into Oblivion and has been the band's guitarist since its formation in 2019."
                },
                Inspiration: new[]
                {
                    "Kristófer is inspired by bands like Architects, Humanity's Last Breath, Mirar and Allt."
                },
                Development: new[]
                {
                    "With a deep-rooted passion for music, Kristófer has made guitar playing more than just a creative outlet. His dedication to the instrument has also led him to pursue a career as a guitar teacher, sharing his knowledge and passion for music with aspiring musicians."
                },
                Gear: new[]
                {
                    new GearItem("Guitars", "Legator"),
                    new GearItem("Amp", "Quad Cortex"),
                    new GearItem("Wireless system", "NUX"),
                    new GearItem("In-ear", "LD Systems")
                }))
        };

        public static Member? FindBySlug(string? slug) =>
            All.FirstOrDefault(m => string.Equals(m.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }
}
