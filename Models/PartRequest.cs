using System.ComponentModel.DataAnnotations;

namespace VehoraBackend.Models;

/// <summary>
/// Represents a customer's request for a part that is currently unavailable in inventory.
/// </summary>
public class PartRequest
{
    public int Id { get; set; }

    /// <summary>
    /// The customer who made the part request.
    /// </summary>
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    /// <summary>
    /// Name of the requested part.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string PartName { get; set; } = string.Empty;

    /// <summary>
    /// Category of the requested part.
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Manufacturer or brand of the requested part.
    /// </summary>
    [StringLength(100)]
    public string? Manufacturer { get; set; }

    /// <summary>
    /// Part number or SKU if known by the customer.
    /// </summary>
    [StringLength(50)]
    public string? PartNumber { get; set; }

    /// <summary>
    /// Vehicle make and model compatibility.
    /// </summary>
    [Required]
    [StringLength(200)]
    public string VehicleCompatibility { get; set; } = string.Empty;

    /// <summary>
    /// Quantity requested by the customer.
    /// </summary>
    [Range(1, 100)]
    public int QuantityRequested { get; set; }

    /// <summary>
    /// Maximum price the customer is willing to pay.
    /// </summary>
    [DataType(DataType.Currency)]
    public decimal? MaxPrice { get; set; }

    /// <summary>
    /// Additional details about the request.
    /// </summary>
    [StringLength(1000)]
    public string? Description { get; set; }

    /// <summary>
    /// Current status of the request (Pending, Approved, Rejected, Ordered).
    /// </summary>
    [StringLength(20)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// When the request was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the request was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
