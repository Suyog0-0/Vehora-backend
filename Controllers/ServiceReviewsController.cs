using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

/// <summary>
/// Controller for managing customer service reviews.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public class ServiceReviewsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ServiceReviewsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets all service reviews for the authenticated customer.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetMyReviews()
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null) 
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            var reviews = await _db.ServiceReviews
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ServiceReviewResponse(
                    r.Id, r.Rating, r.Title, r.ReviewText, r.WouldRecommend,
                    r.ServiceType, r.IsApproved, r.CreatedAt, r.UpdatedAt))
                .ToListAsync();

            return Ok(new ApiResponse<List<ServiceReviewResponse>>(true, "Reviews retrieved successfully", reviews, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving reviews", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets a specific service review by ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetReviewById(int id)
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null) 
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            var review = await _db.ServiceReviews
                .FirstOrDefaultAsync(r => r.Id == id && r.CustomerId == customerId);

            if (review == null)
                return NotFound(new ApiResponse<string>(false, "Review not found", string.Empty, DateTime.UtcNow));

            return Ok(new ApiResponse<ServiceReviewResponse>(true, "Review retrieved successfully",
                new ServiceReviewResponse(
                    review.Id, review.Rating, review.Title, review.ReviewText,
                    review.WouldRecommend, review.ServiceType, review.IsApproved,
                    review.CreatedAt, review.UpdatedAt), DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving review", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Creates a new service review.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateReview([FromBody] CreateServiceReviewRequest request)
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null) 
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            // Validate request data
            if (request == null)
                return BadRequest(new ApiResponse<string>(false, "Request data is required", string.Empty, DateTime.UtcNow));

            if (string.IsNullOrWhiteSpace(request.Title))
                return BadRequest(new ApiResponse<string>(false, "Review title is required", string.Empty, DateTime.UtcNow));

            if (string.IsNullOrWhiteSpace(request.ReviewText))
                return BadRequest(new ApiResponse<string>(false, "Review text is required", string.Empty, DateTime.UtcNow));

            // Validate rating range
            if (request.Rating < 1 || request.Rating > 5)
                return BadRequest(new ApiResponse<string>(false, "Rating must be between 1 and 5", string.Empty, DateTime.UtcNow));

            var review = new ServiceReview
            {
                CustomerId = customerId,
                Rating = request.Rating,
                Title = request.Title,
                ReviewText = request.ReviewText,
                WouldRecommend = request.WouldRecommend,
                ServiceType = request.ServiceType,
                IsApproved = false // Reviews require admin approval before being visible
            };

            _db.ServiceReviews.Add(review);
            await _db.SaveChangesAsync();

            var response = new ServiceReviewResponse(
                review.Id, review.Rating, review.Title, review.ReviewText,
                review.WouldRecommend, review.ServiceType, review.IsApproved,
                review.CreatedAt, review.UpdatedAt);

            return CreatedAtAction(nameof(GetReviewById), new { id = review.Id },
                new ApiResponse<ServiceReviewResponse>(true, "Review created successfully and submitted for approval", response, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while creating review", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Updates an existing service review.
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateReview(int id, [FromBody] UpdateServiceReviewRequest request)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var review = await _db.ServiceReviews
            .FirstOrDefaultAsync(r => r.Id == id && r.CustomerId == customerId);

        if (review == null)
            return NotFound(new ApiResponse<string>(false, "Review not found", string.Empty, DateTime.UtcNow));

        // Validate rating range
        if (request.Rating < 1 || request.Rating > 5)
            return BadRequest(new ApiResponse<string>(false, "Rating must be between 1 and 5", string.Empty, DateTime.UtcNow));

        review.Rating = request.Rating;
        review.Title = request.Title;
        review.ReviewText = request.ReviewText;
        review.WouldRecommend = request.WouldRecommend;
        review.ServiceType = request.ServiceType;
        review.IsApproved = false; // Reset approval status when updated
        review.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var response = new ServiceReviewResponse(
            review.Id, review.Rating, review.Title, review.ReviewText,
            review.WouldRecommend, review.ServiceType, review.IsApproved,
            review.CreatedAt, review.UpdatedAt);

        return Ok(new ApiResponse<ServiceReviewResponse>(true, "Review updated successfully and resubmitted for approval", response, DateTime.UtcNow));
    }

    /// <summary>
    /// Deletes a service review.
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var review = await _db.ServiceReviews
            .FirstOrDefaultAsync(r => r.Id == id && r.CustomerId == customerId);

        if (review == null)
            return NotFound(new ApiResponse<string>(false, "Review not found", string.Empty, DateTime.UtcNow));

        _db.ServiceReviews.Remove(review);
        await _db.SaveChangesAsync();

        return Ok(new ApiResponse<string>(true, "Review deleted successfully", string.Empty, DateTime.UtcNow));
    }
}
