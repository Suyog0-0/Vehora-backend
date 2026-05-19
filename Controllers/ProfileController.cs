using System.Security.Claims;
using System.Text.RegularExpressions;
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
    private readonly IWebHostEnvironment _env;

    public ProfileController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

   
    //  STAFF PROFILE 

    /// GET api/profile
    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (staffIdClaim == null) return Unauthorized();
        var staffId = int.Parse(staffIdClaim);

        var staff = await _db.Staff.FindAsync(staffId);
        if (staff == null) return NotFound(new { message = "Profile not found." });

        return Ok(new ProfileResponse(
            staff.Id, staff.FullName, staff.Email,
            staff.Phone, staff.Role, staff.IsActive, staff.CreatedAt, staff.IsDefault));
    }

    /// PUT api/profile
    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (staffIdClaim == null) return Unauthorized();
        var staffId = int.Parse(staffIdClaim);

        var staff = await _db.Staff.FindAsync(staffId);
        if (staff == null) return NotFound(new { message = "Profile not found." });

        if (staff.IsDefault)
            return BadRequest(new { message = "Default staff profile cannot be edited." });

        if (await _db.Staff.AnyAsync(s => s.Email == request.Email && s.Id != staffId))
            return BadRequest(new { message = "Email is already in use by another account." });

        staff.FullName = request.FullName;
        staff.Phone = request.Phone;
        staff.Email = request.Email;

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
            staff.Id, staff.FullName, staff.Email,
            staff.Phone, staff.Role, staff.IsActive, staff.CreatedAt, staff.IsDefault));
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  CUSTOMER PROFILE
    // ═══════════════════════════════════════════════════════════════════════

    /// GET api/profile/customer
    [HttpGet("customer")]
    public async Task<IActionResult> GetCustomerProfile()
    {
        var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (idClaim == null) return Unauthorized();
        var customerId = int.Parse(idClaim);

        var customer = await _db.Customers
            .Include(c => c.RegisteredBy)
            .FirstOrDefaultAsync(c => c.Id == customerId);

        if (customer == null) return NotFound(new { message = "Profile not found." });

        var tokenEmail = User.FindFirst(ClaimTypes.Email)?.Value;
        if (!string.Equals(tokenEmail, customer.Email, StringComparison.OrdinalIgnoreCase))
            return Unauthorized(new { message = "Your email was changed. Please log in again." });

        return Ok(MapToProfileResponse(customer));
    }

    /// PUT api/profile/customer
    [HttpPut("customer")]
    public async Task<IActionResult> UpdateCustomerProfile([FromBody] UpdateCustomerProfileRequest request)
    {
        var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (idClaim == null) return Unauthorized();
        var customerId = int.Parse(idClaim);

        var customer = await _db.Customers
            .Include(c => c.RegisteredBy)
            .FirstOrDefaultAsync(c => c.Id == customerId);

        if (customer == null) return NotFound(new { message = "Profile not found." });

        if (customer.IsDefault)
            return BadRequest(new { message = "Default customer profile cannot be edited." });

        if (await _db.Customers.AnyAsync(c => c.Email == request.Email && c.Id != customerId))
            return BadRequest(new { message = "Email is already in use by another account." });

        var vehicleNumber = NormalizeVehicleNumber(request.VehicleNumber);
        if (await _db.Customers.AnyAsync(c => c.VehicleNumber == vehicleNumber && c.Id != customerId))
            return BadRequest(new { message = "A customer with this vehicle number already exists." });

        customer.FullName = request.FullName;
        customer.Phone = request.Phone;
        customer.Email = request.Email;
        customer.Address = request.Address;
        customer.VehicleNumber = vehicleNumber;
        customer.VehicleMake = request.VehicleMake;
        customer.VehicleModel = request.VehicleModel;
        customer.VehicleYear = request.VehicleYear;

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
                return BadRequest(new { message = "Current password is required to set a new password." });

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, customer.PasswordHash))
                return BadRequest(new { message = "Current password is incorrect." });

            customer.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        }

        await _db.SaveChangesAsync();

        return Ok(MapToProfileResponse(customer));
    }

    /// PUT api/profile/customer/picture
    /// Accepts a multipart/form-data file named "profilePicture".
    /// Saves it to wwwroot/uploads/profiles/ and stores the URL on the customer record.
    [HttpPut("customer/picture")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadProfilePicture(IFormFile profilePicture)
    {
        var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (idClaim == null) return Unauthorized();
        var customerId = int.Parse(idClaim);

        if (profilePicture == null || profilePicture.Length == 0)
            return BadRequest(new { message = "No file received." });

        // Validate — images only, max 5 MB
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var ext = Path.GetExtension(profilePicture.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext))
            return BadRequest(new { message = "Only JPG, PNG, and WebP images are allowed." });

        if (profilePicture.Length > 5 * 1024 * 1024)
            return BadRequest(new { message = "File size must be under 5 MB." });

        var customer = await _db.Customers.FindAsync(customerId);
        if (customer == null) return NotFound(new { message = "Customer not found." });

        // Build save path: wwwroot/uploads/profiles/
        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "profiles");
        Directory.CreateDirectory(uploadsDir);

        // Delete old picture if it exists
        if (!string.IsNullOrEmpty(customer.ProfilePictureUrl))
        {
            var oldFile = Path.Combine(_env.WebRootPath, customer.ProfilePictureUrl.TrimStart('/'));
            if (System.IO.File.Exists(oldFile))
                System.IO.File.Delete(oldFile);
        }

        // Save with a unique filename so caches are busted
        var fileName = $"cust-{customerId}-{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadsDir, fileName);
        var publicUrl = $"/uploads/profiles/{fileName}";

        await using (var stream = System.IO.File.Create(filePath))
            await profilePicture.CopyToAsync(stream);

        customer.ProfilePictureUrl = publicUrl;
        await _db.SaveChangesAsync();

        return Ok(new { profilePictureUrl = publicUrl });
    }

    // ── Private helper ─
    private static CustomerProfileResponse MapToProfileResponse(Models.Customer c) =>
        new(
            c.Id,
            c.CustomerId,
            c.FullName,
            c.Email,
            c.Phone,
            c.Address,
            c.VehicleNumber,
            c.VehicleMake,
            c.VehicleModel,
            c.VehicleYear,
            c.RegisteredBy?.FullName ?? "Self",
            c.CreatedAt,
            c.ProfilePictureUrl,
            c.IsDefault
        );

    private static string NormalizeVehicleNumber(string vehicleNumber) =>
        Regex.Replace(vehicleNumber.Trim(), @"\s+", " ").ToUpperInvariant();
}
