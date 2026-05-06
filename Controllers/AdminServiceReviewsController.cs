using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

/// <summary>
/// Controller for admin management of customer service reviews.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminServiceReviewsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminServiceReviewsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets all service reviews for admin management.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAllReviews()
    {
        try
        {
            var reviews = await _db.ServiceReviews
                .Include(r => r.Customer)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new
                {
                    r.Id,
                    r.Title,
                    r.ReviewText,
                    r.Rating,
                    r.ServiceType,
                    r.WouldRecommend,
                    r.IsApproved,
                    r.CreatedAt,
                    r.UpdatedAt,
                    CustomerName = r.Customer != null ? r.Customer.FullName : "Unknown",
                    CustomerEmail = r.Customer != null ? r.Customer.Email : "Unknown"
                })
                .ToListAsync();

            return Ok(new ApiResponse<object>(true, "Reviews retrieved successfully", reviews, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving reviews", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Updates approval status of a service review.
    /// </summary>
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateReviewStatus(int id, [FromBody] UpdateReviewStatusRequest request)
    {
        try
        {
            var review = await _db.ServiceReviews.FindAsync(id);
            if (review == null)
                return NotFound(new ApiResponse<string>(false, "Review not found", string.Empty, DateTime.UtcNow));

            review.IsApproved = request.IsApproved;
            review.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return Ok(new ApiResponse<string>(true, "Review status updated successfully", string.Empty, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while updating review status", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets a specific review by ID for admin.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetReviewById(int id)
    {
        try
        {
            var review = await _db.ServiceReviews
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (review == null)
                return NotFound(new ApiResponse<string>(false, "Review not found", string.Empty, DateTime.UtcNow));

            var response = new
            {
                review.Id,
                review.Title,
                review.ReviewText,
                review.Rating,
                review.ServiceType,
                review.WouldRecommend,
                review.IsApproved,
                review.CreatedAt,
                review.UpdatedAt,
                CustomerName = review.Customer?.FullName ?? "Unknown",
                CustomerEmail = review.Customer?.Email ?? "Unknown"
            };

            return Ok(new ApiResponse<object>(true, "Review retrieved successfully", response, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving review", string.Empty, DateTime.UtcNow));
        }
    }
}

/// <summary>
/// Request model for updating review approval status.
/// </summary>
public class UpdateReviewStatusRequest
{
    public bool IsApproved { get; set; }
}
