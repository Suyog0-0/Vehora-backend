using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PartsController : ControllerBase
{
    private readonly AppDbContext _db;

    public PartsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var parts = await _db.Parts
            .Select(p => new PartResponse(p.Id, p.Name, p.Category, p.Price, p.StockQuantity, p.Description, p.UpdatedAt))
            .ToListAsync();
        return Ok(parts);
    }

    // NEW — used by CustomerDashboardPage to show "Total Available Parts"
    // GET /api/parts/available-summary
    [HttpGet("available-summary")]
    public async Task<IActionResult> GetAvailableSummary()
    {
        var totalAvailableParts = await _db.Parts
            .Where(p => p.StockQuantity > 0)
            .CountAsync();

        return Ok(new PartsAvailableSummaryResponse(totalAvailableParts));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var p = await _db.Parts.FindAsync(id);
        if (p == null) return NotFound(new { message = "Part not found." });
        return Ok(new PartResponse(p.Id, p.Name, p.Category, p.Price, p.StockQuantity, p.Description, p.UpdatedAt));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreatePartRequest request)
    {
        var part = new Part
        {
            Name = request.Name,
            Category = request.Category,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            Description = request.Description,
        };

        _db.Parts.Add(part);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = part.Id },
            new PartResponse(part.Id, part.Name, part.Category, part.Price, part.StockQuantity, part.Description, part.UpdatedAt));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePartRequest request)
    {
        var part = await _db.Parts.FindAsync(id);
        if (part == null) return NotFound(new { message = "Part not found." });

        part.Name = request.Name;
        part.Category = request.Category;
        part.Price = request.Price;
        part.StockQuantity = request.StockQuantity;
        part.Description = request.Description;
        part.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(new PartResponse(part.Id, part.Name, part.Category, part.Price, part.StockQuantity, part.Description, part.UpdatedAt));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var part = await _db.Parts.FindAsync(id);
        if (part == null) return NotFound(new { message = "Part not found." });

        _db.Parts.Remove(part);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}