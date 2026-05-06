using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

/// <summary>
/// Controller for admin management of customer service appointments.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminServiceAppointmentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminServiceAppointmentsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets all service appointments for admin management.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAllAppointments()
    {
        try
        {
            var appointments = await _db.ServiceAppointments
                .Include(a => a.Customer)
                .OrderByDescending(a => a.ScheduledDate)
                .Select(a => new
                {
                    a.Id,
                    a.ScheduledDate,
                    a.ServiceType,
                    a.VehicleDetails,
                    a.Status,
                    a.Notes,
                    a.CreatedAt,
                    a.UpdatedAt,
                    CustomerName = a.Customer != null ? a.Customer.FullName : "Unknown",
                    CustomerEmail = a.Customer != null ? a.Customer.Email : "Unknown"
                })
                .ToListAsync();

            return Ok(new ApiResponse<object>(true, "Appointments retrieved successfully", appointments, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving appointments", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Updates status of a service appointment.
    /// </summary>
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateAppointmentStatus(int id, [FromBody] UpdateStatusRequest request)
    {
        try
        {
            var appointment = await _db.ServiceAppointments.FindAsync(id);
            if (appointment == null)
                return NotFound(new ApiResponse<string>(false, "Appointment not found", string.Empty, DateTime.UtcNow));

            // Validate status transition
            var validStatuses = new[] { "Scheduled", "Confirmed", "In Progress", "Completed", "Cancelled" };
            if (!validStatuses.Contains(request.Status))
                return BadRequest(new ApiResponse<string>(false, "Invalid status", string.Empty, DateTime.UtcNow));

            appointment.Status = request.Status;
            appointment.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return Ok(new ApiResponse<string>(true, "Appointment status updated successfully", string.Empty, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while updating appointment status", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets a specific appointment by ID for admin.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAppointmentById(int id)
    {
        try
        {
            var appointment = await _db.ServiceAppointments
                .Include(a => a.Customer)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
                return NotFound(new ApiResponse<string>(false, "Appointment not found", string.Empty, DateTime.UtcNow));

            var response = new
            {
                appointment.Id,
                appointment.ScheduledDate,
                appointment.ServiceType,
                appointment.VehicleDetails,
                appointment.Status,
                appointment.Notes,
                appointment.CreatedAt,
                appointment.UpdatedAt,
                CustomerName = appointment.Customer?.FullName ?? "Unknown",
                CustomerEmail = appointment.Customer?.Email ?? "Unknown"
            };

            return Ok(new ApiResponse<object>(true, "Appointment retrieved successfully", response, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving appointment", string.Empty, DateTime.UtcNow));
        }
    }
}
