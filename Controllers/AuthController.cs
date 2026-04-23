using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Services;

namespace VehoraBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly JwtService _jwt;

    public AuthController(AppDbContext db, JwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var staff = await _db.Staff
            .FirstOrDefaultAsync(s => s.Email == request.Email && s.IsActive);

        if (staff == null || !BCrypt.Net.BCrypt.Verify(request.Password, staff.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password." });

        var token = _jwt.GenerateToken(staff);
        return Ok(new LoginResponse(token, staff.Role, staff.FullName, staff.Id));
    }
}