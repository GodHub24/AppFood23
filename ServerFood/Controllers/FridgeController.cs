using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ServerFood.Data;
using ServerFood.DTOs;
using ServerFood.Helpers;
using ServerFood.Models;

namespace ServerFood.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [EnableRateLimiting("api")]
    public sealed class FridgeController : ControllerBase
    {
        private readonly AppDbContext _dbContext;

        public FridgeController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet("products")]
        public async Task<IActionResult> GetProducts(CancellationToken cancellationToken)
        {
            int userId = GetCurrentUserId();
            if (userId <= 0)
            {
                return Unauthorized(new { message = "Неавторизованный запрос." });
            }

            List<FridgeProduct> rows = await _dbContext.FridgeProducts
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.UpdatedAt)
                .ThenBy(x => x.Name)
                .ToListAsync(cancellationToken);

            return Ok(rows.Select(ToDto).ToList());
        }

        [HttpPost("products")]
        public async Task<IActionResult> AddProduct([FromBody] AddFridgeProductRequest request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            int userId = GetCurrentUserId();
            if (userId <= 0)
            {
                return Unauthorized(new { message = "Неавторизованный запрос." });
            }

            string normalizedName = InputSanitizer.Clean(request.Name, 120);
            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                return BadRequest(new { message = "Укажите название продукта." });
            }

            string normalizedUnit = NormalizeUnit(request.Unit);
            string normalizedCategory = InputSanitizer.Clean(request.Category, 60);
            string normalizedExpiration = InputSanitizer.Clean(request.ExpirationDate, 40);
            double normalizedQuantity = NormalizeQuantity(request.Quantity);
            string nameKey = normalizedName.ToLowerInvariant();
            string unitKey = normalizedUnit.ToLowerInvariant();

            FridgeProduct? existing = await _dbContext.FridgeProducts
                .FirstOrDefaultAsync(
                    x => x.UserId == userId &&
                         x.Name.ToLower() == nameKey &&
                         x.Unit.ToLower() == unitKey,
                    cancellationToken);

            if (existing is not null)
            {
                existing.Quantity = Math.Round(existing.Quantity + normalizedQuantity, 2, MidpointRounding.AwayFromZero);
                existing.Category = string.IsNullOrWhiteSpace(normalizedCategory) ? existing.Category : normalizedCategory;
                existing.ExpirationDate = string.IsNullOrWhiteSpace(normalizedExpiration) ? existing.ExpirationDate : normalizedExpiration;
                existing.UpdatedAt = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync(cancellationToken);
                return Ok(ToDto(existing));
            }

            FridgeProduct product = new()
            {
                Id = Guid.NewGuid().ToString("N"),
                UserId = userId,
                Name = normalizedName,
                Quantity = normalizedQuantity,
                Unit = normalizedUnit,
                Category = normalizedCategory,
                ExpirationDate = normalizedExpiration,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _dbContext.FridgeProducts.Add(product);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Ok(ToDto(product));
        }

        [HttpPatch("products/{id}/quantity")]
        public async Task<IActionResult> UpdateQuantity([FromRoute] string id, [FromBody] UpdateFridgeProductQuantityRequest request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            int userId = GetCurrentUserId();
            if (userId <= 0)
            {
                return Unauthorized(new { message = "Неавторизованный запрос." });
            }

            string normalizedId = InputSanitizer.Clean(id, 64);
            if (string.IsNullOrWhiteSpace(normalizedId))
            {
                return BadRequest(new { message = "Некорректный идентификатор продукта." });
            }

            FridgeProduct? product = await _dbContext.FridgeProducts
                .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == normalizedId, cancellationToken);

            if (product is null)
            {
                return NotFound(new { message = "Продукт не найден." });
            }

            product.Quantity = Math.Max(0, Math.Round(product.Quantity + request.Delta, 2, MidpointRounding.AwayFromZero));
            product.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Ok(ToDto(product));
        }

        [HttpDelete("products/{id}")]
        public async Task<IActionResult> DeleteProduct([FromRoute] string id, CancellationToken cancellationToken)
        {
            int userId = GetCurrentUserId();
            if (userId <= 0)
            {
                return Unauthorized(new { message = "Неавторизованный запрос." });
            }

            string normalizedId = InputSanitizer.Clean(id, 64);
            if (string.IsNullOrWhiteSpace(normalizedId))
            {
                return BadRequest(new { message = "Некорректный идентификатор продукта." });
            }

            FridgeProduct? product = await _dbContext.FridgeProducts
                .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == normalizedId, cancellationToken);

            if (product is null)
            {
                return NotFound(new { message = "Продукт не найден." });
            }

            _dbContext.FridgeProducts.Remove(product);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Ok(new { success = true });
        }

        private static string NormalizeUnit(string? unit)
        {
            string normalized = InputSanitizer.Clean(unit, 20);
            return string.IsNullOrWhiteSpace(normalized) ? "шт." : normalized;
        }

        private static double NormalizeQuantity(double quantity)
        {
            double value = quantity <= 0 ? 1 : quantity;
            return Math.Round(Math.Clamp(value, 0.1, 100000), 2, MidpointRounding.AwayFromZero);
        }

        private static FridgeProductDto ToDto(FridgeProduct product)
        {
            return new FridgeProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Quantity = product.Quantity,
                Unit = product.Unit,
                Category = string.IsNullOrWhiteSpace(product.Category) ? null : product.Category,
                ExpirationDate = string.IsNullOrWhiteSpace(product.ExpirationDate) ? null : product.ExpirationDate,
                IsFromPhotoAnalysis = product.IsFromPhotoAnalysis,
                CreatedAt = product.CreatedAt.ToString("O"),
                UpdatedAt = product.UpdatedAt.ToString("O")
            };
        }

        private int GetCurrentUserId()
        {
            string? raw = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            return int.TryParse(raw, out int userId) ? userId : 0;
        }
    }
}
