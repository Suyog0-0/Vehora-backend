namespace VehoraBackend.Models;

public class PurchaseInvoice
{
    public int Id { get; set; }
    public int? VendorId { get; set; }   // nullable so deleted vendors don't break history
    public Vendor? Vendor { get; set; }
    public int CreatedByStaffId { get; set; }
    public Staff? CreatedBy { get; set; }
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<PurchaseInvoiceItem> Items { get; set; } = new();
}