using System.ComponentModel.DataAnnotations;

namespace VehoraBackend.Models;

/// <summary>
/// Represents a purchase record for parts bought by a customer.
/// </summary>
public class PurchaseRecord
{
    public int Id { get; set; }

    /// <summary>
    /// The customer who made the purchase.
    /// </summary>
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    /// <summary>
    /// The part that was purchased.
    /// </summary>
    public int PartId { get; set; }
    public Part? Part { get; set; }

    /// <summary>
    /// Quantity of parts purchased.
    /// </summary>
    [Required]
    [Range(1, 1000)]
    public int Quantity { get; set; }

    /// <summary>
    /// Unit price at the time of purchase.
    /// </summary>
    [Required]
    [DataType(DataType.Currency)]
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Total price for the purchase (Quantity * UnitPrice).
    /// </summary>
    [DataType(DataType.Currency)]
    public decimal TotalPrice { get; set; }

    /// <summary>
    /// Date when the purchase was made.
    /// </summary>
    [Required]
    public DateTime PurchaseDate { get; set; }

    /// <summary>
    /// Staff member who processed the sale.
    /// </summary>
    public int? StaffId { get; set; }
    public Staff? Staff { get; set; }

    /// <summary>
    /// Payment method used.
    /// </summary>
    [StringLength(50)]
    public string? PaymentMethod { get; set; }

    /// <summary>
    /// Any additional notes about the purchase.
    /// </summary>
    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// When the record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the record was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
