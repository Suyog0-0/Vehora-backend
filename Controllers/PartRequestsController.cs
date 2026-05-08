using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

/// <summary>
/// Controller for managing customer part requests.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public class PartRequestsController : ControllerBase
{
    private readonly AppDbContext _db;

    public PartRequestsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets all part requests for the authenticated customer.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetMyPartRequests()
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null) 
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            var partRequests = await _db.PartRequests
                .Where(pr => pr.CustomerId == customerId)
                .OrderByDescending(pr => pr.CreatedAt)
                .Select(pr => new PartRequestResponse(
                    pr.Id, pr.PartName, pr.Category, pr.Manufacturer, pr.PartNumber,
                    pr.VehicleCompatibility, pr.QuantityRequested, pr.MaxPrice, pr.Description,
                    pr.Status, pr.CreatedAt, pr.UpdatedAt))
                .ToListAsync();

            return Ok(new ApiResponse<List<PartRequestResponse>>(true, "Part requests retrieved successfully", partRequests, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving part requests", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets a specific part request by ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetPartRequestById(int id)
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null) 
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            var partRequest = await _db.PartRequests
                .FirstOrDefaultAsync(pr => pr.Id == id && pr.CustomerId == customerId);

            if (partRequest == null)
                return NotFound(new ApiResponse<string>(false, "Part request not found", string.Empty, DateTime.UtcNow));

            return Ok(new ApiResponse<PartRequestResponse>(true, "Part request retrieved successfully",
                new PartRequestResponse(
                    partRequest.Id, partRequest.PartName, partRequest.Category, partRequest.Manufacturer,
                    partRequest.PartNumber, partRequest.VehicleCompatibility, partRequest.QuantityRequested,
                    partRequest.MaxPrice, partRequest.Description, partRequest.Status,
                    partRequest.CreatedAt, partRequest.UpdatedAt), DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving part request", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Creates a new part request.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreatePartRequest([FromBody] CreatePartRequestRequest request)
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

            if (string.IsNullOrWhiteSpace(request.PartName))
                return BadRequest(new ApiResponse<string>(false, "Part name is required", string.Empty, DateTime.UtcNow));

            if (string.IsNullOrWhiteSpace(request.Category))
                return BadRequest(new ApiResponse<string>(false, "Category is required", string.Empty, DateTime.UtcNow));

            if (string.IsNullOrWhiteSpace(request.VehicleCompatibility))
                return BadRequest(new ApiResponse<string>(false, "Vehicle compatibility is required", string.Empty, DateTime.UtcNow));

            // Validate quantity
            if (request.QuantityRequested <= 0)
                return BadRequest(new ApiResponse<string>(false, "Quantity requested must be greater than 0", string.Empty, DateTime.UtcNow));

            // Validate max price if provided
            if (request.MaxPrice.HasValue && request.MaxPrice.Value <= 0)
                return BadRequest(new ApiResponse<string>(false, "Maximum price must be greater than 0", string.Empty, DateTime.UtcNow));

            var partRequest = new PartRequest
            {
                CustomerId = customerId,
                PartName = request.PartName,
                Category = request.Category,
                Manufacturer = request.Manufacturer,
                PartNumber = request.PartNumber,
                VehicleCompatibility = request.VehicleCompatibility,
                QuantityRequested = request.QuantityRequested,
                MaxPrice = request.MaxPrice,
                Description = request.Description,
                Status = "Pending"
            };

            _db.PartRequests.Add(partRequest);
            await _db.SaveChangesAsync();

            var response = new PartRequestResponse(
                partRequest.Id, partRequest.PartName, partRequest.Category, partRequest.Manufacturer,
                partRequest.PartNumber, partRequest.VehicleCompatibility, partRequest.QuantityRequested,
                partRequest.MaxPrice, partRequest.Description, partRequest.Status,
                partRequest.CreatedAt, partRequest.UpdatedAt);

            return CreatedAtAction(nameof(GetPartRequestById), new { id = partRequest.Id },
                new ApiResponse<PartRequestResponse>(true, "Part request created successfully", response, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while creating part request", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Updates an existing part request.
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdatePartRequest(int id, [FromBody] UpdatePartRequestRequest request)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var partRequest = await _db.PartRequests
            .FirstOrDefaultAsync(pr => pr.Id == id && pr.CustomerId == customerId);

        if (partRequest == null)
            return NotFound(new ApiResponse<string>(false, "Part request not found", string.Empty, DateTime.UtcNow));

        // Only allow updates if request is still pending
        if (partRequest.Status != "Pending")
            return BadRequest(new ApiResponse<string>(false, "Cannot update part request that is not in Pending status", string.Empty, DateTime.UtcNow));

        // Validate quantity
        if (request.QuantityRequested <= 0)
            return BadRequest(new ApiResponse<string>(false, "Quantity requested must be greater than 0", string.Empty, DateTime.UtcNow));

        // Validate max price if provided
        if (request.MaxPrice.HasValue && request.MaxPrice.Value <= 0)
            return BadRequest(new ApiResponse<string>(false, "Maximum price must be greater than 0", string.Empty, DateTime.UtcNow));

        partRequest.PartName = request.PartName;
        partRequest.Category = request.Category;
        partRequest.Manufacturer = request.Manufacturer;
        partRequest.PartNumber = request.PartNumber;
        partRequest.VehicleCompatibility = request.VehicleCompatibility;
        partRequest.QuantityRequested = request.QuantityRequested;
        partRequest.MaxPrice = request.MaxPrice;
        partRequest.Description = request.Description;
        partRequest.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var response = new PartRequestResponse(
            partRequest.Id, partRequest.PartName, partRequest.Category, partRequest.Manufacturer,
            partRequest.PartNumber, partRequest.VehicleCompatibility, partRequest.QuantityRequested,
            partRequest.MaxPrice, partRequest.Description, partRequest.Status,
            partRequest.CreatedAt, partRequest.UpdatedAt);

        return Ok(new ApiResponse<PartRequestResponse>(true, "Part request updated successfully", response, DateTime.UtcNow));
    }

    /// <summary>
    /// Cancels a part request.
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> CancelPartRequest(int id)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var partRequest = await _db.PartRequests
            .FirstOrDefaultAsync(pr => pr.Id == id && pr.CustomerId == customerId);

        if (partRequest == null)
            return NotFound(new ApiResponse<string>(false, "Part request not found", string.Empty, DateTime.UtcNow));

        // Only allow cancellation if request is still pending
        if (partRequest.Status != "Pending")
            return BadRequest(new ApiResponse<string>(false, "Cannot cancel part request that is not in Pending status", string.Empty, DateTime.UtcNow));

        partRequest.Status = "Cancelled";
        partRequest.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new ApiResponse<string>(true, "Part request cancelled successfully", string.Empty, DateTime.UtcNow));
    }
}
