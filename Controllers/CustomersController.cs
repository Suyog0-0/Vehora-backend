using System.Security.Claims;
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
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var customers = await _db.Customers
            .Include(c => c.RegisteredBy)
            .Select(c => new CustomerResponse(
                c.Id, c.CustomerId, c.FullName, c.Phone, c.Email, c.Address,
                c.VehicleNumber, c.VehicleMake, c.VehicleModel, c.VehicleYear,
                c.RegisteredBy!.FullName, c.CreatedAt, c.IsDefault))
            .ToListAsync();
        return Ok(customers);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var c = await _db.Customers
            .Include(c => c.RegisteredBy)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (c == null) return NotFound(new { message = "Customer not found." });
        return Ok(new CustomerResponse(
            c.Id, c.CustomerId, c.FullName, c.Phone, c.Email, c.Address,
            c.VehicleNumber, c.VehicleMake, c.VehicleModel, c.VehicleYear,
            c.RegisteredBy!.FullName, c.CreatedAt, c.IsDefault));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request)
    {
        var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (staffIdClaim == null) return Unauthorized();
        var staffId = int.Parse(staffIdClaim);

        if (string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Password is required." });

        if (await _db.Customers.AnyAsync(c => c.Email == request.Email))
            return BadRequest(new { message = "A customer with this email already exists." });

        // Generate customer ID — always starts after existing count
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
            RegisteredByStaffId = staffId,
            IsDefault = false,
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        await _db.Entry(customer).Reference(c => c.RegisteredBy).LoadAsync();

        return CreatedAtAction(nameof(GetById), new { id = customer.Id },
            new CustomerResponse(
                customer.Id, customer.CustomerId, customer.FullName, customer.Phone, customer.Email, customer.Address,
                customer.VehicleNumber, customer.VehicleMake, customer.VehicleModel, customer.VehicleYear,
                customer.RegisteredBy!.FullName, customer.CreatedAt, customer.IsDefault));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCustomerRequest request)
    {
        var customer = await _db.Customers
            .Include(c => c.RegisteredBy)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (customer == null) return NotFound(new { message = "Customer not found." });

        // Block editing default customer
        if (customer.IsDefault)
            return BadRequest(new { message = "The default customer account cannot be edited." });

        customer.FullName = request.FullName;
        customer.Phone = request.Phone;
        customer.Email = request.Email;
        customer.Address = request.Address;
        customer.VehicleNumber = request.VehicleNumber;
        customer.VehicleMake = request.VehicleMake;
        customer.VehicleModel = request.VehicleModel;
        customer.VehicleYear = request.VehicleYear;

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
            customer.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

        await _db.SaveChangesAsync();
        return Ok(new CustomerResponse(
            customer.Id, customer.CustomerId, customer.FullName, customer.Phone, customer.Email, customer.Address,
            customer.VehicleNumber, customer.VehicleMake, customer.VehicleModel, customer.VehicleYear,
            customer.RegisteredBy!.FullName, customer.CreatedAt, customer.IsDefault));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null) return NotFound(new { message = "Customer not found." });

        // Block deleting default customer
        if (customer.IsDefault)
            return BadRequest(new { message = "The default customer account cannot be deleted." });

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? name,
        [FromQuery] string? phone,
        [FromQuery] string? vehicleNumber)
    {
        if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(phone) && string.IsNullOrEmpty(vehicleNumber))
            return BadRequest(new { message = "Provide at least one search parameter." });

        var query = _db.Customers.Include(c => c.RegisteredBy).AsQueryable();

        if (!string.IsNullOrEmpty(name))
            query = query.Where(c => c.FullName.ToLower().Contains(name.ToLower()));

        if (!string.IsNullOrEmpty(phone))
            query = query.Where(c => c.Phone.Contains(phone));

        if (!string.IsNullOrEmpty(vehicleNumber))
            query = query.Where(c => c.VehicleNumber.ToLower().Contains(vehicleNumber.ToLower()));

        var result = await query
            .Select(c => new CustomerResponse(
                c.Id, c.CustomerId, c.FullName, c.Phone, c.Email, c.Address,
                c.VehicleNumber, c.VehicleMake, c.VehicleModel, c.VehicleYear,
                c.RegisteredBy!.FullName, c.CreatedAt, c.IsDefault))
            .ToListAsync();

        return Ok(result);
    }
}