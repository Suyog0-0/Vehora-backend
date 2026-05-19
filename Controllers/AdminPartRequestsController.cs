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
        catch (Exception)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving part requests", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Updates the status of a part request.
    /// When status becomes "Available", the part is automatically added to inventory.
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

            var previousStatus = partRequest.Status;
            partRequest.Status = request.Status;
            partRequest.UpdatedAt = DateTime.UtcNow;

            // When a custom part is marked as Available (Ordered → Available),
            // automatically add it to the Parts inventory so it can be used.
            if (request.Status == "Available" && previousStatus == "Ordered")
            {
                // Check if a part with the same name and category already exists
                var existingPart = await _db.Parts
                    .FirstOrDefaultAsync(p =>
                        p.Name.ToLower() == partRequest.PartName.ToLower() &&
                        p.Category.ToLower() == partRequest.Category.ToLower());

                if (existingPart != null)
                {
                    // Part already in inventory — increase stock by requested quantity
                    existingPart.StockQuantity += partRequest.QuantityRequested;
                    existingPart.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    // Create a new inventory entry for this custom part
                    var newPart = new Part
                    {
                        Name = partRequest.PartName,
                        Category = partRequest.Category,
                        // Use MaxPrice as the price if provided, otherwise default to 0 (admin can update later)
                        Price = partRequest.MaxPrice.HasValue ? partRequest.MaxPrice.Value : 0,
                        StockQuantity = partRequest.QuantityRequested,
                        Description = string.IsNullOrWhiteSpace(partRequest.Description)
                            ? $"Custom part added via customer request. Vehicle: {partRequest.VehicleCompatibility}."
                            : partRequest.Description,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow,
                    };
                    _db.Parts.Add(newPart);
                }
            }

            await _db.SaveChangesAsync();

            var message = request.Status == "Available" && previousStatus == "Ordered"
                ? "Part request marked as available and added to inventory successfully"
                : "Part request status updated successfully";

            return Ok(new ApiResponse<string>(true, message, string.Empty, DateTime.UtcNow));
        }
        catch (Exception)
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
        catch (Exception)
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