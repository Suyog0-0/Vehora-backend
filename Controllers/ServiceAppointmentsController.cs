using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Controllers;

/// <summary>
/// Controller for managing customer service appointments.
/// Provides endpoints for creating, retrieving, updating, and cancelling appointments.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Customer")]
public class ServiceAppointmentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ServiceAppointmentsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets all service appointments for the authenticated customer.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetMyAppointments()
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null)
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var appointments = await _db.ServiceAppointments
            .Where(a => a.CustomerId == customerId)
            .OrderByDescending(a => a.ScheduledDate)
            .Select(a => new ServiceAppointmentResponse(
                a.Id, a.ScheduledDate, a.ServiceType, a.VehicleDetails,
                a.Status, a.Notes, a.CreatedAt, a.UpdatedAt))
            .ToListAsync();

        return Ok(new ApiResponse<List<ServiceAppointmentResponse>>(true, "Appointments retrieved successfully", appointments, DateTime.UtcNow));
    }

    /// <summary>
    /// Gets a specific service appointment by ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAppointmentById(int id)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null)
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var appointment = await _db.ServiceAppointments
            .FirstOrDefaultAsync(a => a.Id == id && a.CustomerId == customerId);

        if (appointment == null)
            return NotFound(new ApiResponse<string>(false, "Appointment not found", string.Empty, DateTime.UtcNow));

        return Ok(new ApiResponse<ServiceAppointmentResponse>(true, "Appointment retrieved successfully",
            new ServiceAppointmentResponse(
                appointment.Id, appointment.ScheduledDate, appointment.ServiceType,
                appointment.VehicleDetails, appointment.Status, appointment.Notes,
                appointment.CreatedAt, appointment.UpdatedAt), DateTime.UtcNow));
    }

    /// <summary>
    /// Creates a new service appointment.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateServiceAppointmentRequest request)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null)
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        // Validate that the scheduled date is in the future
        if (request.ScheduledDate <= DateTime.UtcNow)
            return BadRequest(new ApiResponse<string>(false, "Scheduled date must be in the future", string.Empty, DateTime.UtcNow));

        // Ensure ScheduledDate is explicitly set to UTC to avoid Npgsql.PostgresException
        var utcScheduledDate = DateTime.SpecifyKind(request.ScheduledDate, DateTimeKind.Utc);

        var appointment = new ServiceAppointment
        {
            CustomerId = customerId,
            ScheduledDate = utcScheduledDate,
            ServiceType = request.ServiceType,
            VehicleDetails = request.VehicleDetails,
            Notes = request.Notes,
            Status = "Scheduled"
        };

        _db.ServiceAppointments.Add(appointment);
        await _db.SaveChangesAsync();

        var response = new ServiceAppointmentResponse(
            appointment.Id, appointment.ScheduledDate, appointment.ServiceType,
            appointment.VehicleDetails, appointment.Status, appointment.Notes,
            appointment.CreatedAt, appointment.UpdatedAt);

        return CreatedAtAction(nameof(GetAppointmentById), new { id = appointment.Id },
            new ApiResponse<ServiceAppointmentResponse>(true, "Appointment created successfully", response, DateTime.UtcNow));
    }

    /// <summary>
    /// Updates an existing service appointment.
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAppointment(int id, [FromBody] UpdateServiceAppointmentRequest request)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null)
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var appointment = await _db.ServiceAppointments
            .FirstOrDefaultAsync(a => a.Id == id && a.CustomerId == customerId);

        if (appointment == null)
            return NotFound(new ApiResponse<string>(false, "Appointment not found", string.Empty, DateTime.UtcNow));

        // Only allow updates if appointment is still scheduled
        if (appointment.Status != "Scheduled")
            return BadRequest(new ApiResponse<string>(false, "Cannot update appointment that is not in Scheduled status", string.Empty, DateTime.UtcNow));

        // Validate that the scheduled date is in the future
        if (request.ScheduledDate <= DateTime.UtcNow)
            return BadRequest(new ApiResponse<string>(false, "Scheduled date must be in the future", string.Empty, DateTime.UtcNow));

        // Ensure update date is also handled as UTC for database compatibility
        appointment.ScheduledDate = DateTime.SpecifyKind(request.ScheduledDate, DateTimeKind.Utc);
        appointment.ServiceType = request.ServiceType;
        appointment.VehicleDetails = request.VehicleDetails;
        appointment.Notes = request.Notes;
        appointment.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var response = new ServiceAppointmentResponse(
            appointment.Id, appointment.ScheduledDate, appointment.ServiceType,
            appointment.VehicleDetails, appointment.Status, appointment.Notes,
            appointment.CreatedAt, appointment.UpdatedAt);

        return Ok(new ApiResponse<ServiceAppointmentResponse>(true, "Appointment updated successfully", response, DateTime.UtcNow));
    }

    /// <summary>
    /// Cancels a service appointment by changing its status.
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (customerIdClaim == null)
            return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

        var customerId = int.Parse(customerIdClaim);

        var appointment = await _db.ServiceAppointments
            .FirstOrDefaultAsync(a => a.Id == id && a.CustomerId == customerId);

        if (appointment == null)
            return NotFound(new ApiResponse<string>(false, "Appointment not found", string.Empty, DateTime.UtcNow));

        // Only allow cancellation if appointment is still scheduled
        if (appointment.Status != "Scheduled")
            return BadRequest(new ApiResponse<string>(false, "Cannot cancel appointment that is not in Scheduled status", string.Empty, DateTime.UtcNow));

        appointment.Status = "Cancelled";
        appointment.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new ApiResponse<string>(true, "Appointment cancelled successfully", string.Empty, DateTime.UtcNow));
    }
}