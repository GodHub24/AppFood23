using System.ComponentModel.DataAnnotations;

namespace ServerFood.Models
{
    public sealed class FridgeProduct
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public double Quantity { get; set; } = 1;
        public string Unit { get; set; } = "шт.";
        public string Category { get; set; } = string.Empty;
        public string ExpirationDate { get; set; } = string.Empty;
        public bool IsFromPhotoAnalysis { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
