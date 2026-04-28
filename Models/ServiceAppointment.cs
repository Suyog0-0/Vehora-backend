using System.ComponentModel.DataAnnotations;

namespace VehoraBackend.Models;

/// <summary>
/// Represents a service appointment booked by a customer for vehicle maintenance.
/// </summary>
public class ServiceAppointment
{
    public int Id { get; set; }

    /// <summary>
    /// The customer who booked the appointment.
    /// </summary>
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    private DateTime _scheduledDate;
    /// <summary>
    /// The scheduled date and time for the service appointment.
    /// </summary>
    [Required]
    public DateTime ScheduledDate
    {
        get => _scheduledDate;
        set => _scheduledDate = value.Kind == DateTimeKind.Unspecified
                                ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
                                : value.ToUniversalTime();
    }

    /// <summary>
    /// The type of service requested (e.g., "Oil Change", "Brake Inspection", "General Maintenance").
    /// </summary>
    [Required]
    [StringLength(100)]
    public string ServiceType { get; set; } = string.Empty;

    /// <summary>
    /// Additional details about the vehicle and service requirements.
    /// </summary>
    [Required]
    [StringLength(500)]
    public string VehicleDetails { get; set; } = string.Empty;

    /// <summary>
    /// Current status of the appointment (Scheduled, Completed, Cancelled).
    /// </summary>
    [StringLength(20)]
    public string Status { get; set; } = "Scheduled";

    /// <summary>
    /// Any additional notes or special requirements.
    /// </summary>
    [StringLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// When the appointment was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the appointment was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}