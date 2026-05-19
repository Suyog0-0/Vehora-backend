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
[Authorize(Roles = "Admin")]
public class PurchaseInvoicesController : ControllerBase
{
    private readonly AppDbContext _db;

    public PurchaseInvoicesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var invoices = await _db.PurchaseInvoices
            .AsNoTracking()
            .Include(p => p.Vendor)
            .Include(p => p.CreatedBy)
            .Include(p => p.Items)
                .ThenInclude(i => i.Part)
            .OrderByDescending(p => p.InvoiceDate)
            .Select(p => new PurchaseInvoiceResponse(
                p.Id,
                p.VendorId ?? 0,
                p.Vendor != null ? p.Vendor.Name : "[Deleted Vendor]",   // handle null
                p.CreatedBy!.FullName,
                p.InvoiceDate,
                p.TotalAmount,
                p.Notes,
                p.CreatedAt,
                p.Items.Select(i => new PurchaseInvoiceItemResponse(
                    i.Id,
                    i.PartId ?? 0,
                    i.Part != null ? i.Part.Name : "[Deleted Part]",     // handle null
                    i.Part != null ? i.Part.Category : "[Deleted]",      // handle null
                    i.Quantity,
                    i.UnitPrice,
                    i.TotalPrice
                )).ToList()
            ))
            .ToListAsync();

        return Ok(invoices);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var invoice = await _db.PurchaseInvoices
            .AsNoTracking()
            .Include(p => p.Vendor)
            .Include(p => p.CreatedBy)
            .Include(p => p.Items)
                .ThenInclude(i => i.Part)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (invoice == null)
            return NotFound(new { message = "Invoice not found." });

        return Ok(new PurchaseInvoiceResponse(
            invoice.Id,
            invoice.VendorId ?? 0,
            invoice.Vendor != null ? invoice.Vendor.Name : "[Deleted Vendor]",
            invoice.CreatedBy!.FullName,
            invoice.InvoiceDate,
            invoice.TotalAmount,
            invoice.Notes,
            invoice.CreatedAt,
            invoice.Items.Select(i => new PurchaseInvoiceItemResponse(
                i.Id,
                i.PartId ?? 0,
                i.Part != null ? i.Part.Name : "[Deleted Part]",
                i.Part != null ? i.Part.Category : "[Deleted]",
                i.Quantity,
                i.UnitPrice,
                i.TotalPrice
            )).ToList()
        ));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseInvoiceRequest request)
    {
        var staffIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (staffIdClaim == null) return Unauthorized();
        var staffId = int.Parse(staffIdClaim);

        var vendor = await _db.Vendors.FindAsync(request.VendorId);
        if (vendor == null)
            return BadRequest(new { message = "Vendor not found." });

        if (request.Items == null || request.Items.Count == 0)
            return BadRequest(new { message = "Invoice must have at least one item." });

        var invoiceItems = new List<PurchaseInvoiceItem>();
        decimal totalAmount = 0;

        foreach (var itemRequest in request.Items)
        {
            var part = await _db.Parts.FindAsync(itemRequest.PartId);
            if (part == null)
                return BadRequest(new { message = $"Part with ID {itemRequest.PartId} not found." });

            if (itemRequest.Quantity <= 0)
                return BadRequest(new { message = "Quantity must be greater than 0." });

            if (itemRequest.UnitPrice <= 0)
                return BadRequest(new { message = "Unit price must be greater than 0." });

            var lineTotal = itemRequest.Quantity * itemRequest.UnitPrice;
            totalAmount += lineTotal;

            invoiceItems.Add(new PurchaseInvoiceItem
            {
                PartId = itemRequest.PartId,
                Quantity = itemRequest.Quantity,
                UnitPrice = itemRequest.UnitPrice,
                TotalPrice = lineTotal
            });

            part.StockQuantity += itemRequest.Quantity;
        }

        var invoice = new PurchaseInvoice
        {
            VendorId = request.VendorId,
            CreatedByStaffId = staffId,
            InvoiceDate = request.InvoiceDate,
            TotalAmount = totalAmount,
            Notes = request.Notes,
            Items = invoiceItems
        };

        _db.PurchaseInvoices.Add(invoice);
        await _db.SaveChangesAsync();

        await _db.Entry(invoice).Reference(i => i.Vendor).LoadAsync();
        await _db.Entry(invoice).Reference(i => i.CreatedBy).LoadAsync();
        await _db.Entry(invoice).Collection(i => i.Items).Query()
            .Include(i => i.Part).LoadAsync();

        return CreatedAtAction(nameof(GetById), new { id = invoice.Id },
            new PurchaseInvoiceResponse(
                invoice.Id,
                invoice.VendorId ?? 0,
                invoice.Vendor != null ? invoice.Vendor.Name : "[Deleted Vendor]",
                invoice.CreatedBy!.FullName,
                invoice.InvoiceDate,
                invoice.TotalAmount,
                invoice.Notes,
                invoice.CreatedAt,
                invoice.Items.Select(i => new PurchaseInvoiceItemResponse(
                    i.Id,
                    i.PartId ?? 0,
                    i.Part != null ? i.Part.Name : "[Deleted Part]",
                    i.Part != null ? i.Part.Category : "[Deleted]",
                    i.Quantity,
                    i.UnitPrice,
                    i.TotalPrice
                )).ToList()
            ));
    }
}