namespace VehoraBackend.Models;

public class Customer
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string VehicleNumber { get; set; } = string.Empty;
    public string VehicleMake { get; set; } = string.Empty;
    public string VehicleModel { get; set; } = string.Empty;
    public int VehicleYear { get; set; }

    // Profile picture — stores relative URL e.g. /uploads/profiles/cust-42.jpg
    public string? ProfilePictureUrl { get; set; }

    public bool IsDefault { get; set; } = false;
    public int RegisteredByStaffId { get; set; }
    public Staff? RegisteredBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}