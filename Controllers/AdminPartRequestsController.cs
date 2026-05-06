using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

/// <summary>
/// Controller for admin management of customer part requests.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminPartRequestsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminPartRequestsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets all part requests for admin management.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAllPartRequests()
    {
        try
        {
            var partRequests = await _db.PartRequests
                .Include(pr => pr.Customer)
                .OrderByDescending(pr => pr.CreatedAt)
                .Select(pr => new
                {
                    pr.Id,
                    pr.PartName,
                    pr.Category,
                    pr.Manufacturer,
                    pr.PartNumber,
                    pr.VehicleCompatibility,
                    pr.QuantityRequested,
                    pr.MaxPrice,
                    pr.Description,
                    pr.Status,
                    pr.CreatedAt,
                    pr.UpdatedAt,
                    CustomerName = pr.Customer != null ? pr.Customer.FullName : "Unknown",
                    CustomerEmail = pr.Customer != null ? pr.Customer.Email : "Unknown"
                })
                .ToListAsync();

            return Ok(new ApiResponse<object>(true, "Part requests retrieved successfully", partRequests, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving part requests", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Updates the status of a part request.
    /// </summary>
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdatePartRequestStatus(int id, [FromBody] UpdateStatusRequest request)
    {
        try
        {
            var partRequest = await _db.PartRequests.FindAsync(id);
            if (partRequest == null)
                return NotFound(new ApiResponse<string>(false, "Part request not found", string.Empty, DateTime.UtcNow));

            // Validate status transition
            var validStatuses = new[] { "Pending", "Approved", "Ordered", "Available", "Cancelled" };
            if (!validStatuses.Contains(request.Status))
                return BadRequest(new ApiResponse<string>(false, "Invalid status", string.Empty, DateTime.UtcNow));

            partRequest.Status = request.Status;
            partRequest.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return Ok(new ApiResponse<string>(true, "Part request status updated successfully", string.Empty, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while updating part request status", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets a specific part request by ID for admin.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetPartRequestById(int id)
    {
        try
        {
            var partRequest = await _db.PartRequests
                .Include(pr => pr.Customer)
                .FirstOrDefaultAsync(pr => pr.Id == id);

            if (partRequest == null)
                return NotFound(new ApiResponse<string>(false, "Part request not found", string.Empty, DateTime.UtcNow));

            var response = new
            {
                partRequest.Id,
                partRequest.PartName,
                partRequest.Category,
                partRequest.Manufacturer,
                partRequest.PartNumber,
                partRequest.VehicleCompatibility,
                partRequest.QuantityRequested,
                partRequest.MaxPrice,
                partRequest.Description,
                partRequest.Status,
                partRequest.CreatedAt,
                partRequest.UpdatedAt,
                CustomerName = partRequest.Customer?.FullName ?? "Unknown",
                CustomerEmail = partRequest.Customer?.Email ?? "Unknown"
            };

            return Ok(new ApiResponse<object>(true, "Part request retrieved successfully", response, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving part request", string.Empty, DateTime.UtcNow));
        }
    }
}

/// <summary>
/// Request model for updating status.
/// </summary>
public class UpdateStatusRequest
{
    public string Status { get; set; } = string.Empty;
}
