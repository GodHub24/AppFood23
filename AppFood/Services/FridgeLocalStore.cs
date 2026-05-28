using System.Text.Json;
using AppFood.Models;
using Microsoft.Maui.Storage;

namespace AppFood.Services
{
    public static class FridgeLocalStore
    {
        private const string StorageKeyPrefix = "appfood.local.fridge.v2";
        private const string LegacyStorageKey = "appfood.local.fridge.v1";

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

        public static IReadOnlyList<Product> GetProducts()
        {
            try
            {
                string json = Preferences.Default.Get(GetStorageKey(), string.Empty);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return Array.Empty<Product>();
                }

                List<Product>? products = JsonSerializer.Deserialize<List<Product>>(json, JsonOptions);
                return Normalize(products ?? new List<Product>());
            }
            catch
            {
                return Array.Empty<Product>();
            }
        }

        public static void SaveProducts(IEnumerable<Product> products)
        {
            List<Product> normalized = Normalize(products ?? Enumerable.Empty<Product>());
            string json = JsonSerializer.Serialize(normalized, JsonOptions);
            Preferences.Default.Set(GetStorageKey(), json);
        }

        public static Product SaveProduct(Product product)
        {
            List<Product> products = GetProducts().ToList();
            Product normalized = Normalize(product);
            int index = products.FindIndex(x => string.Equals(x.Id, normalized.Id, StringComparison.Ordinal));
            if (index >= 0)
            {
                products[index] = normalized;
            }
            else
            {
                products.Insert(0, normalized);
            }

            SaveProducts(products);
            return normalized;
        }

        public static Product? UpdateQuantity(string productId, double delta)
        {
            List<Product> products = GetProducts().ToList();
            int index = products.FindIndex(x => string.Equals(x.Id, productId, StringComparison.Ordinal));
            if (index < 0)
            {
                return null;
            }

            Product current = products[index];
            current.Quantity = Math.Max(0, Math.Round(current.Quantity + delta, 2, MidpointRounding.AwayFromZero));
            current.UpdatedAt = DateTime.UtcNow.ToString("O");
            products[index] = Normalize(current);
            SaveProducts(products);
            return products[index];
        }

        public static bool DeleteProduct(string productId)
        {
            List<Product> products = GetProducts().ToList();
            int removed = products.RemoveAll(x => string.Equals(x.Id, productId, StringComparison.Ordinal));
            if (removed <= 0)
            {
                return false;
            }

            SaveProducts(products);
            return true;
        }

        private static string GetStorageKey()
        {
            int userId = AppSession.CurrentUserId;
            return userId > 0
                ? $"{StorageKeyPrefix}.{userId}"
                : StorageKeyPrefix + ".anonymous";
        }

        public static void Clear()
        {
            Preferences.Default.Remove(GetStorageKey());
            Preferences.Default.Remove(LegacyStorageKey);
        }

        private static List<Product> Normalize(IEnumerable<Product> products)
        {
            return products
                .Select(Normalize)
                .Where(x => !string.IsNullOrWhiteSpace(x.Name))
                .GroupBy(x => x.Id, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList();
        }

        private static Product Normalize(Product product)
        {
            string now = DateTime.UtcNow.ToString("O");
            return new Product
            {
                Id = string.IsNullOrWhiteSpace(product.Id) ? Guid.NewGuid().ToString("N") : product.Id.Trim(),
                Name = product.Name?.Trim() ?? string.Empty,
                Image = string.IsNullOrWhiteSpace(product.Image) ? null : product.Image.Trim(),
                Quantity = Math.Max(0, Math.Round(product.Quantity, 2, MidpointRounding.AwayFromZero)),
                Unit = string.IsNullOrWhiteSpace(product.Unit) ? "шт." : product.Unit.Trim(),
                Category = string.IsNullOrWhiteSpace(product.Category) ? null : product.Category.Trim(),
                ExpirationDate = string.IsNullOrWhiteSpace(product.ExpirationDate) ? null : product.ExpirationDate.Trim(),
                IsFromPhotoAnalysis = product.IsFromPhotoAnalysis,
                CreatedAt = string.IsNullOrWhiteSpace(product.CreatedAt) ? now : product.CreatedAt,
                UpdatedAt = string.IsNullOrWhiteSpace(product.UpdatedAt) ? now : product.UpdatedAt
            };
        }
    }
}
