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
public class StaffController : ControllerBase
{
    private readonly AppDbContext _db;

    public StaffController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var staff = await _db.Staff
            .Select(s => new StaffResponse(s.Id, s.StaffId, s.FullName, s.Email, s.Role, s.Phone, s.IsActive, s.CreatedAt))
            .ToListAsync();
        return Ok(staff);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var s = await _db.Staff.FindAsync(id);
        if (s == null) return NotFound(new { message = "Staff not found." });
        return Ok(new StaffResponse(s.Id, s.StaffId, s.FullName, s.Email, s.Role, s.Phone, s.IsActive, s.CreatedAt));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStaffRequest request)
    {
        if (await _db.Staff.AnyAsync(s => s.Email == request.Email))
            return BadRequest(new { message = "Email already in use." });

        // Generate StaffId based on role
        var prefix = request.Role == "Admin" ? "ADMIN" : "STAFF";
        var count = await _db.Staff.CountAsync(s => s.Role == request.Role);
        var staffId = $"{prefix}-{(count + 1):D6}";

        var staff = new Staff
        {
            StaffId = staffId,
            FullName = request.FullName,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.Role,
            Phone = request.Phone,
            IsDefault = false,
        };

        _db.Staff.Add(staff);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = staff.Id },
            new StaffResponse(staff.Id, staff.StaffId, staff.FullName, staff.Email, staff.Role, staff.Phone, staff.IsActive, staff.CreatedAt));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateStaffRequest request)
    {
        var staff = await _db.Staff.FindAsync(id);
        if (staff == null) return NotFound(new { message = "Staff not found." });

        // Block editing default records
        if (staff.IsDefault)
            return BadRequest(new { message = "Default staff accounts cannot be edited." });

        staff.FullName = request.FullName;
        staff.Email = request.Email;
        staff.Role = request.Role;
        staff.Phone = request.Phone;
        staff.IsActive = request.IsActive;

        await _db.SaveChangesAsync();
        return Ok(new StaffResponse(staff.Id, staff.StaffId, staff.FullName, staff.Email, staff.Role, staff.Phone, staff.IsActive, staff.CreatedAt));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var staff = await _db.Staff.FindAsync(id);
        if (staff == null) return NotFound(new { message = "Staff not found." });

        // Block deleting default records
        if (staff.IsDefault)
            return BadRequest(new { message = "Default staff accounts cannot be deleted." });

        _db.Staff.Remove(staff);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}