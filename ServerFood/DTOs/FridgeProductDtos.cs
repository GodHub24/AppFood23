using System.ComponentModel.DataAnnotations;

namespace ServerFood.DTOs
{
    public sealed class AddFridgeProductRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        public double Quantity { get; set; } = 1;
        public string Unit { get; set; } = "шт.";
        public string? Category { get; set; }
        public string? ExpirationDate { get; set; }
    }

    public sealed class UpdateFridgeProductQuantityRequest
    {
        public double Delta { get; set; }
    }

    public sealed class FridgeProductDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public double Quantity { get; set; }
        public string Unit { get; set; } = "шт.";
        public string? Category { get; set; }
        public string? ExpirationDate { get; set; }
        public bool IsFromPhotoAnalysis { get; set; }
        public string CreatedAt { get; set; } = string.Empty;
        public string UpdatedAt { get; set; } = string.Empty;
    }
}
