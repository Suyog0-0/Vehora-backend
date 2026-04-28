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

        if (staff != null && BCrypt.Net.BCrypt.Verify(request.Password, staff.PasswordHash))
        {
            var token = _jwt.GenerateToken(staff);
            return Ok(new LoginResponse(token, staff.Role, staff.FullName, staff.Id));
        }

        // Try customer login if staff login fails
        var customer = await _db.Customers
            .FirstOrDefaultAsync(c => c.Email == request.Email);

        if (customer != null)
        {
            // For customers, we'll use a simple password verification using email as password for now
            // In production, customers should have proper passwords
            if (request.Password == customer.Email) // Temporary: using email as password
            {
                var token = _jwt.GenerateCustomerToken(customer);
                return Ok(new LoginResponse(token, "Customer", customer.FullName, customer.Id));
            }
        }

        return Unauthorized(new { message = "Invalid email or password." });
    }
}