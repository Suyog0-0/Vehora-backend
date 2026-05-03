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
        try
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
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving appointments", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets a specific service appointment by ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAppointmentById(int id)
    {
        try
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
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving appointment", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Creates a new service appointment.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateServiceAppointmentRequest request)
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null) 
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            // Validate request data
            if (request == null)
                return BadRequest(new ApiResponse<string>(false, "Request data is required", string.Empty, DateTime.UtcNow));

            if (string.IsNullOrWhiteSpace(request.ServiceType))
                return BadRequest(new ApiResponse<string>(false, "Service type is required", string.Empty, DateTime.UtcNow));

            if (string.IsNullOrWhiteSpace(request.VehicleDetails))
                return BadRequest(new ApiResponse<string>(false, "Vehicle details are required", string.Empty, DateTime.UtcNow));

            // Validate that the scheduled date is in the future
            if (request.ScheduledDate <= DateTime.UtcNow)
                return BadRequest(new ApiResponse<string>(false, "Scheduled date must be in the future", string.Empty, DateTime.UtcNow));

            var appointment = new ServiceAppointment
            {
                CustomerId = customerId,
                ScheduledDate = request.ScheduledDate,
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
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while creating appointment", string.Empty, DateTime.UtcNow));
        }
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

        appointment.ScheduledDate = request.ScheduledDate;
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
    /// Cancels a service appointment.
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
