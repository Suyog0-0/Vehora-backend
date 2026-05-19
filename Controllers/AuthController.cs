using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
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

    [HttpPost("customer-register")]
    public async Task<IActionResult> CustomerRegister([FromBody] CustomerRegisterRequest request)
    {
        if (await _db.Customers.AnyAsync(c => c.Email == request.Email))
            return BadRequest(new { message = "An account with this email already exists." });

        var vehicleNumber = NormalizeVehicleNumber(request.VehicleNumber);
        if (await _db.Customers.AnyAsync(c => c.VehicleNumber == vehicleNumber))
            return BadRequest(new { message = "A customer with this vehicle number already exists." });

        var systemStaff = await _db.Staff
            .Where(s => s.IsActive)
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync();

        if (systemStaff == null)
            return StatusCode(500, new { message = "System not configured. Please contact admin." });

        // Fix: use max numeric suffix instead of count to avoid duplicates after deletions
        var existingIds = await _db.Customers
            .Select(c => c.CustomerId)
            .ToListAsync();

        var maxNumber = existingIds
            .Select(id => {
                var parts = id.Split('-');
                return parts.Length == 2 && int.TryParse(parts[1], out var n) ? n : 0;
            })
            .DefaultIfEmpty(0)
            .Max();

        var customerId = $"VHR-{(maxNumber + 1):D6}";

        var customer = new Customer
        {
            CustomerId = customerId,
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            VehicleNumber = vehicleNumber,
            VehicleMake = request.VehicleMake,
            VehicleModel = request.VehicleModel,
            VehicleYear = request.VehicleYear,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            RegisteredByStaffId = systemStaff.Id,
            IsDefault = false,
            CreatedAt = DateTime.UtcNow,
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Registration successful. Please log in." });
    }

    private static string NormalizeVehicleNumber(string vehicleNumber) =>
        Regex.Replace(vehicleNumber.Trim(), @"\s+", " ").ToUpperInvariant();
}
