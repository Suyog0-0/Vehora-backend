using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;

namespace VehoraBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProfileController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// GET api/profile
    /// Returns the currently logged-in staff member's profile.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (staffIdClaim == null) return Unauthorized();
        var staffId = int.Parse(staffIdClaim);

        var staff = await _db.Staff.FindAsync(staffId);
        if (staff == null) return NotFound(new { message = "Profile not found." });

        return Ok(new ProfileResponse(
            staff.Id,
            staff.FullName,
            staff.Email,
            staff.Phone,
            staff.Role,
            staff.IsActive,
            staff.CreatedAt
        ));
    }

    /// <summary>
    /// PUT api/profile
    /// Updates the currently logged-in staff member's profile.
    /// </summary>
    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (staffIdClaim == null) return Unauthorized();
        var staffId = int.Parse(staffIdClaim);

        var staff = await _db.Staff.FindAsync(staffId);
        if (staff == null) return NotFound(new { message = "Profile not found." });

        // Check email not taken by another staff
        if (await _db.Staff.AnyAsync(s => s.Email == request.Email && s.Id != staffId))
            return BadRequest(new { message = "Email is already in use by another account." });

        staff.FullName = request.FullName;
        staff.Phone = request.Phone;
        staff.Email = request.Email;

        // Update password only if provided
        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
                return BadRequest(new { message = "Current password is required to set a new password." });

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, staff.PasswordHash))
                return BadRequest(new { message = "Current password is incorrect." });

            staff.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        }

        await _db.SaveChangesAsync();

        return Ok(new ProfileResponse(
            staff.Id,
            staff.FullName,
            staff.Email,
            staff.Phone,
            staff.Role,
            staff.IsActive,
            staff.CreatedAt
        ));
    }
}
