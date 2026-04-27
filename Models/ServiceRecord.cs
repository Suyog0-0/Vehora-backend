using System.ComponentModel.DataAnnotations;

namespace VehoraBackend.Models;

/// <summary>
/// Represents a completed service record for a customer.
/// </summary>
public class ServiceRecord
{
    public int Id { get; set; }

    /// <summary>
    /// The customer who received the service.
    /// </summary>
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    /// <summary>
    /// The service appointment this record is based on.
    /// </summary>
    public int? ServiceAppointmentId { get; set; }
    public ServiceAppointment? ServiceAppointment { get; set; }

    /// <summary>
    /// Date when the service was completed.
    /// </summary>
    [Required]
    public DateTime ServiceDate { get; set; }

    /// <summary>
    /// Type of service performed.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string ServiceType { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description of the service performed.
    /// </summary>
    [StringLength(2000)]
    public string? Description { get; set; }

    /// <summary>
    /// Total cost of the service.
    /// </summary>
    [DataType(DataType.Currency)]
    public decimal Cost { get; set; }

    /// <summary>
    /// Status of the service record.
    /// </summary>
    [StringLength(20)]
    public string Status { get; set; } = "Completed";

    /// <summary>
    /// Staff member who performed the service.
    /// </summary>
    public int? StaffId { get; set; }
    public Staff? Staff { get; set; }

    /// <summary>
    /// When the record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the record was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
