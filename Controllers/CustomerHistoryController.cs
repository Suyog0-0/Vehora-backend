using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

/// <summary>
/// Controller for retrieving customer service and purchase history.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public class CustomerHistoryController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomerHistoryController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets complete service and purchase history for the authenticated customer.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetMyHistory()
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        // Use AsNoTracking() for read-only performance optimization
        var serviceHistory = await _db.ServiceRecords
            .AsNoTracking()
            .Where(sr => sr.CustomerId == customerId)
            .OrderByDescending(sr => sr.ServiceDate)
            .Select(sr => new CustomerServiceHistoryItem(
                sr.Id, sr.ServiceDate, sr.ServiceType, sr.Status, sr.Cost))
            .ToListAsync();

        // Use AsNoTracking() for read-only performance optimization
        var purchaseHistory = await _db.PurchaseRecords
            .AsNoTracking()
            .Include(pr => pr.Part)
            .Where(pr => pr.CustomerId == customerId)
            .OrderByDescending(pr => pr.PurchaseDate)
            .Select(pr => new CustomerPurchaseHistoryItem(
                pr.Id, pr.Part!.Name, pr.Part.Category, pr.Quantity,
                pr.UnitPrice, pr.TotalPrice, pr.PurchaseDate))
            .ToListAsync();

        var response = new CustomerHistoryResponse(serviceHistory, purchaseHistory);

        return Ok(new ApiResponse<CustomerHistoryResponse>(true, "History retrieved successfully", response, DateTime.UtcNow));
    }

    /// <summary>
    /// Gets only service history for the authenticated customer.
    /// </summary>
    [HttpGet("service")]
    public async Task<IActionResult> GetServiceHistory()
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        // Use AsNoTracking() for read-only performance optimization
        var serviceHistory = await _db.ServiceRecords
            .AsNoTracking()
            .Where(sr => sr.CustomerId == customerId)
            .OrderByDescending(sr => sr.ServiceDate)
            .Select(sr => new CustomerServiceHistoryItem(
                sr.Id, sr.ServiceDate, sr.ServiceType, sr.Status, sr.Cost))
            .ToListAsync();

        return Ok(new ApiResponse<List<CustomerServiceHistoryItem>>(true, "Service history retrieved successfully", serviceHistory, DateTime.UtcNow));
    }

    /// <summary>
    /// Gets only purchase history for the authenticated customer.
    /// </summary>
    [HttpGet("purchase")]
    public async Task<IActionResult> GetPurchaseHistory()
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        // Use AsNoTracking() for read-only performance optimization
        var purchaseHistory = await _db.PurchaseRecords
            .AsNoTracking()
            .Include(pr => pr.Part)
            .Where(pr => pr.CustomerId == customerId)
            .OrderByDescending(pr => pr.PurchaseDate)
            .Select(pr => new CustomerPurchaseHistoryItem(
                pr.Id, pr.Part!.Name, pr.Part.Category, pr.Quantity,
                pr.UnitPrice, pr.TotalPrice, pr.PurchaseDate))
            .ToListAsync();

        return Ok(new ApiResponse<List<CustomerPurchaseHistoryItem>>(true, "Purchase history retrieved successfully", purchaseHistory, DateTime.UtcNow));
    }

    /// <summary>
    /// Gets detailed information about a specific service record.
    /// </summary>
    [HttpGet("service/{id}")]
    public async Task<IActionResult> GetServiceRecordDetails(int id)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var serviceRecord = await _db.ServiceRecords
            .AsNoTracking()
            .Include(sr => sr.Staff)
            .FirstOrDefaultAsync(sr => sr.Id == id && sr.CustomerId == customerId);

        if (serviceRecord == null)
            return NotFound(new ApiResponse<string>(false, "Service record not found", string.Empty, DateTime.UtcNow));

        var details = new
        {
            Id = serviceRecord.Id,
            ServiceDate = serviceRecord.ServiceDate,
            ServiceType = serviceRecord.ServiceType,
            Description = serviceRecord.Description,
            Cost = serviceRecord.Cost,
            Status = serviceRecord.Status,
            StaffName = serviceRecord.Staff?.FullName ?? "N/A",
            CreatedAt = serviceRecord.CreatedAt,
            UpdatedAt = serviceRecord.UpdatedAt
        };

        return Ok(new ApiResponse<object>(true, "Service record details retrieved successfully", details, DateTime.UtcNow));
    }

    /// <summary>
    /// Gets detailed information about a specific purchase record.
    /// </summary>
    [HttpGet("purchase/{id}")]
    public async Task<IActionResult> GetPurchaseRecordDetails(int id)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null) 
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var purchaseRecord = await _db.PurchaseRecords
            .AsNoTracking()
            .Include(pr => pr.Part)
            .Include(pr => pr.Staff)
            .FirstOrDefaultAsync(pr => pr.Id == id && pr.CustomerId == customerId);

        if (purchaseRecord == null)
            return NotFound(new ApiResponse<string>(false, "Purchase record not found", string.Empty, DateTime.UtcNow));

        var details = new
        {
            Id = purchaseRecord.Id,
            PartName = purchaseRecord.Part?.Name ?? "N/A",
            PartCategory = purchaseRecord.Part?.Category ?? "N/A",
            Quantity = purchaseRecord.Quantity,
            UnitPrice = purchaseRecord.UnitPrice,
            TotalPrice = purchaseRecord.TotalPrice,
            PurchaseDate = purchaseRecord.PurchaseDate,
            PaymentMethod = purchaseRecord.PaymentMethod,
            Notes = purchaseRecord.Notes,
            StaffName = purchaseRecord.Staff?.FullName ?? "N/A",
            CreatedAt = purchaseRecord.CreatedAt,
            UpdatedAt = purchaseRecord.UpdatedAt
        };

        return Ok(new ApiResponse<object>(true, "Purchase record details retrieved successfully", details, DateTime.UtcNow));
    }
}
