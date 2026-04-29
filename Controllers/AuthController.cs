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

    // Staff login (Admin / Staff roles)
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

    // Customer login
    [HttpPost("customer-login")]
    public async Task<IActionResult> CustomerLogin([FromBody] LoginRequest request)
    {
        var customer = await _db.Customers
            .FirstOrDefaultAsync(c => c.Email == request.Email);

        if (customer == null || !BCrypt.Net.BCrypt.Verify(request.Password, customer.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password." });

        var token = _jwt.GenerateToken(customer);
        return Ok(new LoginResponse(token, "Customer", customer.FullName, customer.Id));
    }
}