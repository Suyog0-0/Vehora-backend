namespace VehoraBackend.Models;

public class SalesInvoice
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int CreatedByStaffId { get; set; }
    public Staff? CreatedBy { get; set; }
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; } 
    public decimal TotalAmount { get; set; }
    public bool IsPaid { get; set; } = true;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool EmailSent { get; set; } = false;
    public DateTime? EmailSentAt { get; set; }
    public string? EmailSentTo { get; set; }

    public List<SalesInvoiceItem> Items { get; set; } = new();
}
