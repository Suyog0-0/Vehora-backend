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
public class VendorsController : ControllerBase
{
    private readonly AppDbContext _db;

    public VendorsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var vendors = await _db.Vendors
            .Select(v => new VendorResponse(v.Id, v.VendorId, v.Name, v.ContactPerson, v.Phone, v.Email, v.Address, v.CreatedAt, v.IsDefault))
            .ToListAsync();
        return Ok(vendors);
    }

    // NEW — used by CustomerDashboardPage to display vendor names
    // GET /api/vendors/names  — accessible by any logged-in user (Customer, Staff, Admin)
    [HttpGet("names")]
    [Authorize]   // override class-level Admin restriction — any role can call this
    public async Task<IActionResult> GetVendorNames()
    {
        var vendors = await _db.Vendors
            .OrderBy(v => v.Name)
            .Select(v => new VendorNameItem(v.Name))
            .ToListAsync();

        return Ok(new VendorNamesResponse(vendors));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var v = await _db.Vendors.FindAsync(id);
        if (v == null) return NotFound(new { message = "Vendor not found." });
        return Ok(new VendorResponse(v.Id, v.VendorId, v.Name, v.ContactPerson, v.Phone, v.Email, v.Address, v.CreatedAt, v.IsDefault));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateVendorRequest request)
    {
        var count = await _db.Vendors.CountAsync();
        var vendorId = $"VND-{(count + 1):D6}";

        var vendor = new Vendor
        {
            VendorId = vendorId,
            Name = request.Name,
            ContactPerson = request.ContactPerson,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            IsDefault = false,
        };

        _db.Vendors.Add(vendor);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = vendor.Id },
            new VendorResponse(vendor.Id, vendor.VendorId, vendor.Name, vendor.ContactPerson, vendor.Phone, vendor.Email, vendor.Address, vendor.CreatedAt, vendor.IsDefault));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateVendorRequest request)
    {
        var vendor = await _db.Vendors.FindAsync(id);
        if (vendor == null) return NotFound(new { message = "Vendor not found." });

        if (vendor.IsDefault)
            return BadRequest(new { message = "Default vendor cannot be edited." });

        vendor.Name = request.Name;
        vendor.ContactPerson = request.ContactPerson;
        vendor.Phone = request.Phone;
        vendor.Email = request.Email;
        vendor.Address = request.Address;

        await _db.SaveChangesAsync();
        return Ok(new VendorResponse(vendor.Id, vendor.VendorId, vendor.Name, vendor.ContactPerson, vendor.Phone, vendor.Email, vendor.Address, vendor.CreatedAt, vendor.IsDefault));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var vendor = await _db.Vendors.FindAsync(id);
        if (vendor == null) return NotFound(new { message = "Vendor not found." });

        if (vendor.IsDefault)
            return BadRequest(new { message = "Default vendor cannot be deleted." });

        _db.Vendors.Remove(vendor);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}