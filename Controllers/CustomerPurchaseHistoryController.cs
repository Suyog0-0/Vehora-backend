using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public class CustomerPurchaseHistoryController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomerPurchaseHistoryController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets purchase history for the authenticated customer (based on sales invoices).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPurchaseHistory()
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null)
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            var purchases = await _db.SalesInvoices
                .AsNoTracking()
                .Where(s => s.CustomerId == customerId)
                .Include(s => s.Items).ThenInclude(i => i.Part)
                .OrderByDescending(s => s.InvoiceDate)
                .Select(s => new CustomerPurchaseHistoryResponse(
                    s.Id,
                    s.InvoiceDate,
                    s.TotalAmount,
                    s.IsPaid,
                    s.Items.Select(i => new PurchaseItemResponse(
                        i.Part != null ? i.Part.Name : string.Empty,       // Fix #1
                        i.Part != null ? i.Part.Category : string.Empty,   // Fix #2
                        i.Quantity,
                        i.UnitPrice,
                        i.TotalPrice
                    )).ToList()
                ))
                .ToListAsync();

            return Ok(new ApiResponse<List<CustomerPurchaseHistoryResponse>>(true, "Purchase history retrieved successfully", purchases, DateTime.UtcNow));
        }
        catch (Exception)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving purchase history", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets detailed purchase information by invoice ID.
    /// </summary>
    [HttpGet("{invoiceId}")]
    public async Task<IActionResult> GetPurchaseById(int invoiceId)
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null)
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            var purchase = await _db.SalesInvoices
                .AsNoTracking()
                .Where(s => s.Id == invoiceId && s.CustomerId == customerId)
                .Include(s => s.Customer)
                .Include(s => s.CreatedBy)
                .Include(s => s.Items).ThenInclude(i => i.Part)
                .FirstOrDefaultAsync();

            if (purchase == null)
                return NotFound(new ApiResponse<string>(false, "Purchase not found", string.Empty, DateTime.UtcNow));

            var response = new CustomerPurchaseDetailResponse(
                purchase.Id,
                purchase.Customer?.FullName ?? string.Empty,       // Fix #3
                purchase.Customer?.Phone ?? string.Empty,
                purchase.Customer?.VehicleNumber ?? string.Empty,
                purchase.CreatedBy?.FullName ?? string.Empty,      // Fix #4
                purchase.InvoiceDate,
                purchase.SubTotal,
                purchase.DiscountAmount,
                purchase.TotalAmount,
                purchase.IsPaid,
                purchase.Notes,
                purchase.CreatedAt,
                purchase.Items.Select(i => new PurchaseItemResponse(
                    i.Part != null ? i.Part.Name : string.Empty,       // Fix #5
                    i.Part != null ? i.Part.Category : string.Empty,
                    i.Quantity,
                    i.UnitPrice,
                    i.TotalPrice
                )).ToList()
            );

            return Ok(new ApiResponse<CustomerPurchaseDetailResponse>(true, "Purchase details retrieved successfully", response, DateTime.UtcNow));
        }
        catch (Exception)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving purchase details", string.Empty, DateTime.UtcNow));
        }
    }
}

public record CustomerPurchaseHistoryResponse(
    int InvoiceId,
    DateTime InvoiceDate,
    decimal TotalAmount,
    bool IsPaid,
    List<PurchaseItemResponse> Items
);

public record CustomerPurchaseDetailResponse(
    int InvoiceId,
    string CustomerName,
    string CustomerPhone,
    string VehicleNumber,
    string CreatedBy,
    DateTime InvoiceDate,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TotalAmount,
    bool IsPaid,
    string? Notes,
    DateTime CreatedAt,
    List<PurchaseItemResponse> Items
);

public record PurchaseItemResponse(
    string PartName,
    string Category,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice
);