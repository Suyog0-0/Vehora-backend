using System.ComponentModel.DataAnnotations;

namespace VehoraBackend.Models;

/// <summary>
/// Represents a customer's review of the vehicle service center.
/// </summary>
public class ServiceReview
{
    public int Id { get; set; }

    /// <summary>
    /// The customer who wrote the review.
    /// </summary>
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    /// <summary>
    /// Rating given by the customer (1-5 stars).
    /// </summary>
    [Required]
    [Range(1, 5)]
    public int Rating { get; set; }

    /// <summary>
    /// Title of the review.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Detailed review content.
    /// </summary>
    [Required]
    [StringLength(2000)]
    public string ReviewText { get; set; } = string.Empty;

    /// <summary>
    /// Whether the customer would recommend the service center.
    /// </summary>
    public bool WouldRecommend { get; set; }

    /// <summary>
    /// Specific service type being reviewed (if applicable).
    /// </summary>
    [StringLength(100)]
    public string? ServiceType { get; set; }

    /// <summary>
    /// Whether the review is approved and visible to other customers.
    /// </summary>
    public bool IsApproved { get; set; } = false;

    /// <summary>
    /// When the review was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the review was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
