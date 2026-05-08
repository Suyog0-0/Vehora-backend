using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;
using VehoraBackend.Services;

namespace VehoraBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] 
public class SalesInvoicesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly EmailService _email;
    private readonly PdfService _pdf;

    public SalesInvoicesController(AppDbContext db, EmailService email, PdfService pdf)
    {
        _db = db;
        _email = email;
        _pdf = pdf;
    }

    private static SalesInvoiceResponse ToResponse(SalesInvoice invoice) =>
        new(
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
            invoice.EmailSent,
            invoice.EmailSentAt,
            invoice.EmailSentTo,
            invoice.Items.Select(i => new SalesInvoiceItemResponse(
                i.Id,
                i.PartId,
                i.Part!.Name,
                i.Part!.Category,
                i.Quantity,
                i.UnitPrice,
                i.TotalPrice
            )).ToList()
        );

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var invoices = await _db.SalesInvoices
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.CreatedBy)
            .Include(s => s.Items).ThenInclude(i => i.Part)
            .OrderByDescending(s => s.InvoiceDate)
            .ToListAsync();

        return Ok(invoices.Select(ToResponse));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var invoice = await _db.SalesInvoices
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.CreatedBy)
            .Include(s => s.Items).ThenInclude(i => i.Part)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (invoice == null)
            return NotFound(new { message = "Invoice not found." });

        return Ok(ToResponse(invoice));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSalesInvoiceRequest request)
    {
        var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (staffIdClaim == null) return Unauthorized();
        var staffId = int.Parse(staffIdClaim);

        // Validate customer
        var customer = await _db.Customers.FindAsync(request.CustomerId);
        if (customer == null)
            return BadRequest(new { message = "Customer not found." });

        // Validate items
        if (request.Items == null || request.Items.Count == 0)
            return BadRequest(new { message = "Invoice must have at least one item." });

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

            if (part.StockQuantity < itemRequest.Quantity)
                return BadRequest(new { message = $"Insufficient stock for '{part.Name}'. Available: {part.StockQuantity}." });

            var lineTotal = itemRequest.Quantity * itemRequest.UnitPrice;
            subTotal += lineTotal;

            invoiceItems.Add(new SalesInvoiceItem
            {
                PartId = itemRequest.PartId,
                Quantity = itemRequest.Quantity,
                UnitPrice = itemRequest.UnitPrice,
                TotalPrice = lineTotal,
            });

            part.StockQuantity -= itemRequest.Quantity;
        }

        decimal discountAmount = subTotal > 5000 ? Math.Round(subTotal * 0.10m, 2) : 0;
        decimal totalAmount = subTotal - discountAmount;

        var invoice = new SalesInvoice
        {
            CustomerId = request.CustomerId,
            CreatedByStaffId = staffId,
            InvoiceDate = request.InvoiceDate,
            SubTotal = subTotal,
            DiscountAmount = discountAmount,
            TotalAmount = totalAmount,
            IsPaid = request.IsPaid,
            Notes = request.Notes,
            Items = invoiceItems,
        };

        _db.SalesInvoices.Add(invoice);
        await _db.SaveChangesAsync();

        // Reload navigation properties for response + email
        await _db.Entry(invoice).Reference(i => i.Customer).LoadAsync();
        await _db.Entry(invoice).Reference(i => i.CreatedBy).LoadAsync();
        await _db.Entry(invoice).Collection(i => i.Items).Query().Include(i => i.Part).LoadAsync();

        var response = ToResponse(invoice);

        // Feature 11: auto-send email (fire-and-forget style — don't fail the request if email fails)
        if (!string.IsNullOrWhiteSpace(customer.Email))
        {
            _ = TrySendEmailAndMarkAsync(invoice.Id, response, customer.Email);
        }

        return CreatedAtAction(nameof(GetById), new { id = invoice.Id }, response);
    }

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

    [HttpPost("{id}/send-email")]
    public async Task<IActionResult> SendEmail(int id, [FromBody] SendInvoiceEmailRequest request)
    {
        var invoice = await _db.SalesInvoices
            .Include(s => s.Customer)
            .Include(s => s.CreatedBy)
            .Include(s => s.Items).ThenInclude(i => i.Part)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (invoice == null)
            return NotFound(new { message = "Invoice not found." });

        // Resolve destination email — use override if supplied, else customer's email
        var toEmail = !string.IsNullOrWhiteSpace(request?.ToEmail)
            ? request.ToEmail
            : invoice.Customer?.Email;

        if (string.IsNullOrWhiteSpace(toEmail))
            return BadRequest(new { message = "No email address available. Please provide a destination email." });

        try
        {
            var pdfBytes = _pdf.GenerateInvoicePdf(ToResponse(invoice));
            await _email.SendInvoiceEmailAsync(ToResponse(invoice), toEmail, pdfBytes);

            // Update sent status
            invoice.EmailSent = true;
            invoice.EmailSentAt = DateTime.UtcNow;
            invoice.EmailSentTo = toEmail;
            await _db.SaveChangesAsync();

            return Ok(new SendInvoiceEmailResponse(
                invoice.Id,
                toEmail,
                invoice.EmailSentAt!.Value,
                $"Invoice #{invoice.Id} successfully sent to {toEmail}."
            ));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Failed to send email: {ex.Message}" });
        }
    }

    private async Task TrySendEmailAndMarkAsync(int invoiceId, SalesInvoiceResponse response, string toEmail)
    {
        try
        {
            var pdfBytes = _pdf.GenerateInvoicePdf(response);
            await _email.SendInvoiceEmailAsync(response, toEmail, pdfBytes);

            var invoice = await _db.SalesInvoices.FindAsync(invoiceId);
            if (invoice != null)
            {
                invoice.EmailSent = true;
                invoice.EmailSentAt = DateTime.UtcNow;
                invoice.EmailSentTo = toEmail;
                await _db.SaveChangesAsync();
            }
        }
        catch
        {
            // fire-and-forget: silently swallow errors
        }
    }
}