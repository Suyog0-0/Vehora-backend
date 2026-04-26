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
[Authorize] // Both Admin and Staff can access
public class SalesInvoicesController : ControllerBase
{
    private readonly AppDbContext _db;

    public SalesInvoicesController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// GET api/salesinvoices
    /// Returns all sales invoices with their line items.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var invoices = await _db.SalesInvoices
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.CreatedBy)
            .Include(s => s.Items)
                .ThenInclude(i => i.Part)
            .OrderByDescending(s => s.InvoiceDate)
            .Select(s => new SalesInvoiceResponse(
                s.Id,
                s.CustomerId,
                s.Customer!.FullName,
                s.Customer.Phone,
                s.Customer.VehicleNumber,
                s.CreatedBy!.FullName,
                s.InvoiceDate,
                s.SubTotal,
                s.DiscountAmount,
                s.TotalAmount,
                s.IsPaid,
                s.Notes,
                s.CreatedAt,
                s.Items.Select(i => new SalesInvoiceItemResponse(
                    i.Id,
                    i.PartId,
                    i.Part!.Name,
                    i.Part.Category,
                    i.Quantity,
                    i.UnitPrice,
                    i.TotalPrice
                )).ToList()
            ))
            .ToListAsync();

        return Ok(invoices);
    }

    /// <summary>
    /// GET api/salesinvoices/{id}
    /// Returns a single sales invoice by ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var invoice = await _db.SalesInvoices
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.CreatedBy)
            .Include(s => s.Items)
                .ThenInclude(i => i.Part)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (invoice == null)
            return NotFound(new { message = "Invoice not found." });

        return Ok(new SalesInvoiceResponse(
            invoice.Id,
            invoice.CustomerId,
            invoice.Customer!.FullName,
            invoice.Customer.Phone,
            invoice.Customer.VehicleNumber,
            invoice.CreatedBy!.FullName,
            invoice.InvoiceDate,
            invoice.SubTotal,
            invoice.DiscountAmount,
            invoice.TotalAmount,
            invoice.IsPaid,
            invoice.Notes,
            invoice.CreatedAt,
            invoice.Items.Select(i => new SalesInvoiceItemResponse(
                i.Id,
                i.PartId,
                i.Part!.Name,
                i.Part!.Category,
                i.Quantity,
                i.UnitPrice,
                i.TotalPrice
            )).ToList()
        ));
    }

    /// <summary>
    /// POST api/salesinvoices
    /// Creates a sales invoice, deducts stock, and applies 10% loyalty discount if subtotal > 5000.
    /// Feature 7: Sell parts and create invoices.
    /// Feature 16: 10% discount if total spend > Rs. 5000 in a single purchase.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSalesInvoiceRequest request)
    {
        var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (staffIdClaim == null) return Unauthorized();
        var staffId = int.Parse(staffIdClaim);

        // Validate customer exists
        var customer = await _db.Customers.FindAsync(request.CustomerId);
        if (customer == null)
            return BadRequest(new { message = "Customer not found." });

        // Validate at least one item
        if (request.Items == null || request.Items.Count == 0)
            return BadRequest(new { message = "Invoice must have at least one item." });

        // Build items and calculate subtotal
        var invoiceItems = new List<SalesInvoiceItem>();
        decimal subTotal = 0;

        foreach (var itemRequest in request.Items)
        {
            var part = await _db.Parts.FindAsync(itemRequest.PartId);
            if (part == null)
                return BadRequest(new { message = $"Part with ID {itemRequest.PartId} not found." });

            if (itemRequest.Quantity <= 0)
                return BadRequest(new { message = "Quantity must be greater than 0." });

            if (itemRequest.UnitPrice <= 0)
                return BadRequest(new { message = "Unit price must be greater than 0." });

            // Check sufficient stock
            if (part.StockQuantity < itemRequest.Quantity)
                return BadRequest(new { message = $"Insufficient stock for '{part.Name}'. Available: {part.StockQuantity}." });

            var lineTotal = itemRequest.Quantity * itemRequest.UnitPrice;
            subTotal += lineTotal;

            invoiceItems.Add(new SalesInvoiceItem
            {
                PartId = itemRequest.PartId,
                Quantity = itemRequest.Quantity,
                UnitPrice = itemRequest.UnitPrice,
                TotalPrice = lineTotal
            });

            // Deduct stock
            part.StockQuantity -= itemRequest.Quantity;
        }

        // Feature 16: Apply 10% loyalty discount if subtotal exceeds Rs. 5000
        decimal discountAmount = subTotal > 5000 ? Math.Round(subTotal * 0.10m, 2) : 0;
        decimal totalAmount = subTotal - discountAmount;

        var invoice = new SalesInvoice
        {
            CustomerId = request.CustomerId,
            CreatedByStaffId = staffId,
            InvoiceDate = DateTime.UtcNow,
            SubTotal = subTotal,
            DiscountAmount = discountAmount,
            TotalAmount = totalAmount,
            IsPaid = request.IsPaid,
            Notes = request.Notes,
            Items = invoiceItems
        };

        _db.SalesInvoices.Add(invoice);
        await _db.SaveChangesAsync();

        // Reload with relations for response
        await _db.Entry(invoice).Reference(i => i.Customer).LoadAsync();
        await _db.Entry(invoice).Reference(i => i.CreatedBy).LoadAsync();
        await _db.Entry(invoice).Collection(i => i.Items).Query()
            .Include(i => i.Part).LoadAsync();

        return CreatedAtAction(nameof(GetById), new { id = invoice.Id },
            new SalesInvoiceResponse(
                invoice.Id,
                invoice.CustomerId,
                invoice.Customer!.FullName,
                invoice.Customer.Phone,
                invoice.Customer.VehicleNumber,
                invoice.CreatedBy!.FullName,
                invoice.InvoiceDate,
                invoice.SubTotal,
                invoice.DiscountAmount,
                invoice.TotalAmount,
                invoice.IsPaid,
                invoice.Notes,
                invoice.CreatedAt,
                invoice.Items.Select(i => new SalesInvoiceItemResponse(
                    i.Id,
                    i.PartId,
                    i.Part!.Name,
                    i.Part!.Category,
                    i.Quantity,
                    i.UnitPrice,
                    i.TotalPrice
                )).ToList()
            ));
    }

    /// <summary>
    /// PATCH api/salesinvoices/{id}/mark-paid
    /// Marks an invoice as paid.
    /// </summary>
    [HttpPatch("{id}/mark-paid")]
    public async Task<IActionResult> MarkPaid(int id)
    {
        var invoice = await _db.SalesInvoices.FindAsync(id);
        if (invoice == null)
            return NotFound(new { message = "Invoice not found." });

        invoice.IsPaid = true;
        await _db.SaveChangesAsync();

        return Ok(new { message = "Invoice marked as paid." });
    }
}