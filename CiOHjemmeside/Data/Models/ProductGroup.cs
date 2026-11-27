using System.ComponentModel.DataAnnotations.Schema;

namespace CiOHjemmeside.Data.Models
{
    [Table("productgroups")]
    public class ProductGroup
    {
        public int Id { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }

        /// <summary>
        /// false = ingen lagerstyring (fx klistermaerker): kan altid saelges,
        /// og lageret traekkes ikke ned ved salg.
        /// </summary>
        public bool TracksStock { get; set; } = true;

        // Navigationsegenskab: En gruppe har mange varianter
        [NotMapped]
        public List<ProductVariant> Variants { get; set; } = new();
    }
}