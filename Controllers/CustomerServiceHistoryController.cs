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
[Authorize(Roles = "Customer")]
public class CustomerServiceHistoryController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomerServiceHistoryController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Gets service history for the authenticated customer (approved/confirmed appointments only).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetServiceHistory()
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null)
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            // Only return approved/confirmed appointments (status: "Confirmed", "Completed", "Approved")
            var approvedStatuses = new[] { "Confirmed", "Completed", "Approved" };

            var services = await _db.ServiceAppointments
                .AsNoTracking()
                .Where(a => a.CustomerId == customerId && approvedStatuses.Contains(a.Status))
                .OrderByDescending(a => a.ScheduledDate)
                .Select(a => new CustomerServiceHistoryResponse(
                    a.Id,
                    a.ScheduledDate,
                    a.ServiceType,
                    a.VehicleDetails,
                    a.Status,
                    a.Notes,
                    a.CreatedAt,
                    a.UpdatedAt
                ))
                .ToListAsync();

            return Ok(new ApiResponse<List<CustomerServiceHistoryResponse>>(true, "Service history retrieved successfully", services, DateTime.UtcNow));
        }
        catch (Exception)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving service history", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets detailed service information by appointment ID.
    /// </summary>
    [HttpGet("{appointmentId}")]
    public async Task<IActionResult> GetServiceById(int appointmentId)
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null)
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            var service = await _db.ServiceAppointments
                .AsNoTracking()
                .Where(a => a.Id == appointmentId && a.CustomerId == customerId)
                .Include(a => a.Customer)
                .FirstOrDefaultAsync();

            if (service == null)
                return NotFound(new ApiResponse<string>(false, "Service appointment not found", string.Empty, DateTime.UtcNow));

            // Only allow viewing if appointment is approved
            var approvedStatuses = new[] { "Confirmed", "Completed", "Approved" };
            if (!approvedStatuses.Contains(service.Status))
                return BadRequest(new ApiResponse<string>(false, "Service appointment is not approved for viewing", string.Empty, DateTime.UtcNow));

            var response = new CustomerServiceDetailResponse(
                service.Id,
                service.Customer?.FullName ?? string.Empty,        // Fix #1
                service.Customer?.Phone ?? string.Empty,
                service.Customer?.VehicleNumber ?? string.Empty,
                service.Customer?.VehicleMake ?? string.Empty,
                service.Customer?.VehicleModel ?? string.Empty,
                service.Customer?.VehicleYear ?? 0,                // Fix #2
                service.ScheduledDate,
                service.ServiceType,
                service.VehicleDetails,
                service.Status,
                service.Notes,
                service.CreatedAt,
                service.UpdatedAt
            );

            return Ok(new ApiResponse<CustomerServiceDetailResponse>(true, "Service details retrieved successfully", response, DateTime.UtcNow));
        }
        catch (Exception)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving service details", string.Empty, DateTime.UtcNow));
        }
    }

    /// <summary>
    /// Gets service statistics for the authenticated customer.
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetServiceStats()
    {
        try
        {
            var customerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (customerIdClaim == null)
                return Unauthorized(new ApiResponse<string>(false, "Customer ID not found", string.Empty, DateTime.UtcNow));

            var customerId = int.Parse(customerIdClaim);

            var approvedStatuses = new[] { "Confirmed", "Completed", "Approved" };

            var services = await _db.ServiceAppointments
                .AsNoTracking()
                .Where(a => a.CustomerId == customerId && approvedStatuses.Contains(a.Status))
                .ToListAsync();

            var totalServices = services.Count;
            var completedServices = services.Count(s => s.Status == "Completed");
            var confirmedServices = services.Count(s => s.Status == "Confirmed" || s.Status == "Approved");

            var stats = new CustomerServiceStatsResponse(
                totalServices,
                completedServices,
                confirmedServices,
                totalServices > 0 ? Math.Round((double)completedServices / totalServices * 100, 2) : 0
            );

            return Ok(new ApiResponse<CustomerServiceStatsResponse>(true, "Service statistics retrieved successfully", stats, DateTime.UtcNow));
        }
        catch (Exception)
        {
            return StatusCode(500, new ApiResponse<string>(false, "An error occurred while retrieving service statistics", string.Empty, DateTime.UtcNow));
        }
    }
}

public record CustomerServiceHistoryResponse(
    int Id,
    DateTime ScheduledDate,
    string ServiceType,
    string VehicleDetails,
    string Status,
    string? Notes,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record CustomerServiceDetailResponse(
    int Id,
    string CustomerName,
    string CustomerPhone,
    string VehicleNumber,
    string VehicleMake,
    string VehicleModel,
    int VehicleYear,
    DateTime ScheduledDate,
    string ServiceType,
    string VehicleDetails,
    string Status,
    string? Notes,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record CustomerServiceStatsResponse(
    int TotalServices,
    int CompletedServices,
    int ConfirmedServices,
    double CompletionRate
);