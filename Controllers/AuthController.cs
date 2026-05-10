using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;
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

    // Customer self-registration (public — no auth needed)
    [HttpPost("customer-register")]
    public async Task<IActionResult> CustomerRegister([FromBody] CustomerRegisterRequest request)
    {
        // Check duplicate email
        if (await _db.Customers.AnyAsync(c => c.Email == request.Email))
            return BadRequest(new { message = "An account with this email already exists." });

        // We need a staff ID for RegisteredByStaffId (FK is non-nullable).
        // Find the default/system staff (IsDefault == true) or first admin.
        var systemStaff = await _db.Staff
            .Where(s => s.IsActive)
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync();

        if (systemStaff == null)
            return StatusCode(500, new { message = "System not configured. Please contact admin." });

        // Generate customer ID matching existing format VHR-000001
        var count = await _db.Customers.CountAsync();
        var customerId = $"VHR-{(count + 1):D6}";

        var customer = new Customer
        {
            CustomerId = customerId,
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            VehicleNumber = request.VehicleNumber,
            VehicleMake = request.VehicleMake,
            VehicleModel = request.VehicleModel,
            VehicleYear = request.VehicleYear,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            RegisteredByStaffId = systemStaff.Id,   // system staff as registrar
            IsDefault = false,
            CreatedAt = DateTime.UtcNow,
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Registration successful. Please log in." });
    }
}