using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;

namespace VehoraBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db)
    {
        _db = db;
    }

    // F1: Financial Reports (Admin only)

    [HttpGet("financial/daily")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetDailyReport([FromQuery] DateOnly? date)
    {
        var target = date ?? DateOnly.FromDateTime(DateTime.UtcNow);

        // Use date range instead of DateOnly.FromDateTime — avoids EF Core translation issue with PostgreSQL
        var startDate = new DateTime(target.Year, target.Month, target.Day, 0, 0, 0, DateTimeKind.Utc);
        var endDate = startDate.AddDays(1).AddTicks(-1);

        var revenue = await _db.SalesInvoices
            .Where(s => s.InvoiceDate >= startDate && s.InvoiceDate <= endDate)
            .SumAsync(s => (decimal?)s.TotalAmount) ?? 0;

        var expenses = await _db.PurchaseInvoices
            .Where(p => p.InvoiceDate >= startDate && p.InvoiceDate <= endDate)
            .SumAsync(p => (decimal?)p.TotalAmount) ?? 0;

        var salesCount = await _db.SalesInvoices
            .CountAsync(s => s.InvoiceDate >= startDate && s.InvoiceDate <= endDate);

        var purchaseCount = await _db.PurchaseInvoices
            .CountAsync(p => p.InvoiceDate >= startDate && p.InvoiceDate <= endDate);

        return Ok(new FinancialReportResponse(
            Period: target.ToString("yyyy-MM-dd"),
            TotalRevenue: revenue,
            TotalExpenses: expenses,
            NetProfit: revenue - expenses,
            TotalSalesInvoices: salesCount,
            TotalPurchaseInvoices: purchaseCount
        ));
    }

    [HttpGet("financial/monthly")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetMonthlyReport([FromQuery] int? year, [FromQuery] int? month)
    {
        int targetYear = year ?? DateTime.UtcNow.Year;
        int targetMonth = month ?? DateTime.UtcNow.Month;

        // Use date range instead of .Year/.Month — avoids int overflow in PostgreSQL
        var startDate = new DateTime(targetYear, targetMonth, 1, 0, 0, 0, DateTimeKind.Utc);
        var endDate = startDate.AddMonths(1).AddTicks(-1);

        var revenue = await _db.SalesInvoices
            .Where(s => s.InvoiceDate >= startDate && s.InvoiceDate <= endDate)
            .SumAsync(s => (decimal?)s.TotalAmount) ?? 0;

        var expenses = await _db.PurchaseInvoices
            .Where(p => p.InvoiceDate >= startDate && p.InvoiceDate <= endDate)
            .SumAsync(p => (decimal?)p.TotalAmount) ?? 0;

        var salesCount = await _db.SalesInvoices
            .CountAsync(s => s.InvoiceDate >= startDate && s.InvoiceDate <= endDate);

        var purchaseCount = await _db.PurchaseInvoices
            .CountAsync(p => p.InvoiceDate >= startDate && p.InvoiceDate <= endDate);

        return Ok(new FinancialReportResponse(
            Period: $"{targetYear}-{targetMonth:D2}",
            TotalRevenue: revenue,
            TotalExpenses: expenses,
            NetProfit: revenue - expenses,
            TotalSalesInvoices: salesCount,
            TotalPurchaseInvoices: purchaseCount
        ));
    }

    [HttpGet("financial/yearly")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetYearlyReport([FromQuery] int? year)
    {
        int targetYear = year ?? DateTime.UtcNow.Year;

        // Use date range instead of .Year — avoids int overflow in PostgreSQL
        var startDate = new DateTime(targetYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var endDate = new DateTime(targetYear, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);

        var revenue = await _db.SalesInvoices
            .Where(s => s.InvoiceDate >= startDate && s.InvoiceDate <= endDate)
            .SumAsync(s => (decimal?)s.TotalAmount) ?? 0;

        var expenses = await _db.PurchaseInvoices
            .Where(p => p.InvoiceDate >= startDate && p.InvoiceDate <= endDate)
            .SumAsync(p => (decimal?)p.TotalAmount) ?? 0;

        var salesCount = await _db.SalesInvoices
            .CountAsync(s => s.InvoiceDate >= startDate && s.InvoiceDate <= endDate);

        var purchaseCount = await _db.PurchaseInvoices
            .CountAsync(p => p.InvoiceDate >= startDate && p.InvoiceDate <= endDate);

        return Ok(new FinancialReportResponse(
            Period: targetYear.ToString(),
            TotalRevenue: revenue,
            TotalExpenses: expenses,
            NetProfit: revenue - expenses,
            TotalSalesInvoices: salesCount,
            TotalPurchaseInvoices: purchaseCount
        ));
    }

    // F9: Customer Reports (Staff and Admin)

    [HttpGet("customers/top-spenders")]
    public async Task<IActionResult> GetTopSpenders([FromQuery] int top = 10)
    {
        if (top <= 0 || top > 100)
            return BadRequest(new { message = "top must be between 1 and 100." });

        var invoices = await _db.SalesInvoices
            .Include(s => s.Customer)
            .ToListAsync();

        var result = invoices
            .GroupBy(s => s.CustomerId)
            .Select(g => new TopSpenderResponse(
                g.First().Customer!.Id,
                g.First().Customer!.FullName,
                g.First().Customer!.Phone,
                g.First().Customer!.Email,
                g.Sum(s => s.TotalAmount),
                g.Count()
            ))
            .OrderByDescending(r => r.TotalSpent)
            .Take(top)
            .ToList();

        return Ok(result);
    }

    [HttpGet("customers/regulars")]
    public async Task<IActionResult> GetRegularCustomers()
    {
        const int minPurchases = 3;

        var invoices = await _db.SalesInvoices
            .Include(s => s.Customer)
            .ToListAsync();

        var result = invoices
            .GroupBy(s => s.CustomerId)
            .Where(g => g.Count() >= minPurchases)
            .Select(g => new RegularCustomerResponse(
                g.First().Customer!.Id,
                g.First().Customer!.FullName,
                g.First().Customer!.Phone,
                g.First().Customer!.Email,
                g.Count(),
                g.Max(s => s.InvoiceDate)
            ))
            .OrderByDescending(r => r.PurchaseCount)
            .ToList();

        return Ok(result);
    }

    [HttpGet("customers/overdue-credits")]
    public async Task<IActionResult> GetOverdueCredits()
    {
        var oneMonthAgo = DateTime.UtcNow.AddMonths(-1);

        var invoices = await _db.SalesInvoices
            .Include(s => s.Customer)
            .Where(s => !s.IsPaid && s.InvoiceDate <= oneMonthAgo)
            .ToListAsync();

        var result = invoices
            .GroupBy(s => s.CustomerId)
            .Select(g => new OverdueCreditResponse(
                g.First().Customer!.Id,
                g.First().Customer!.FullName,
                g.First().Customer!.Phone,
                g.First().Customer!.Email,
                g.Sum(s => s.TotalAmount),
                (int)(DateTime.UtcNow - g.Min(s => s.InvoiceDate)).TotalDays
            ))
            .OrderByDescending(r => r.OutstandingAmount)
            .ToList();

        return Ok(result);
    }
}