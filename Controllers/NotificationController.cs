using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

/// <summary>
/// Controller for managing system notifications.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class NotificationController : ControllerBase
{
    private readonly AppDbContext _db;

    public NotificationController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets low stock notifications for parts with quantity below 10.
    /// </summary>
    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStockNotifications()
    {
        try
        {
            var lowStockParts = await _db.Parts
                .Where(p => p.StockQuantity < 10)
                .OrderBy(p => p.StockQuantity)
                .ThenBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Category,
                    p.StockQuantity,
                    p.Price,
                    LowStockLevel = 10 - p.StockQuantity,
                    Priority = p.StockQuantity <= 2 ? "Critical" : p.StockQuantity <= 5 ? "High" : "Medium"
                })
                .ToListAsync();

            return Ok(new ApiResponse<object>(true, "Low stock notifications retrieved successfully", lowStockParts, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving low stock notifications", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets the count of parts with low stock (below 10).
    /// </summary>
    [HttpGet("low-stock/count")]
    public async Task<IActionResult> GetLowStockCount()
    {
        try
        {
            var lowStockCount = await _db.Parts
                .CountAsync(p => p.StockQuantity < 10);

            return Ok(new ApiResponse<int>(true, "Low stock count retrieved successfully", lowStockCount, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<int>(false, "An error occurred while retrieving low stock count", 0, DateTime.UtcNow));
        }
    }
}
