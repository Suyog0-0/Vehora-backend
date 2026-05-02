using Microsoft.EntityFrameworkCore;
using VehoraBackend.Models;

namespace VehoraBackend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Staff> Staff { get; set; }
    public DbSet<Part> Parts { get; set; }
    public DbSet<Vendor> Vendors { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<PurchaseInvoice> PurchaseInvoices { get; set; }
    public DbSet<PurchaseInvoiceItem> PurchaseInvoiceItems { get; set; }
    public DbSet<SalesInvoice> SalesInvoices { get; set; }
    public DbSet<SalesInvoiceItem> SalesInvoiceItems { get; set; }
    public DbSet<ServiceAppointment> ServiceAppointments { get; set; }
    public DbSet<PartRequest> PartRequests { get; set; }
    public DbSet<ServiceReview> ServiceReviews { get; set; }
    public DbSet<ServiceRecord> ServiceRecords { get; set; }
    public DbSet<PurchaseRecord> PurchaseRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Part>()
            .Property(p => p.Price)
            .HasColumnType("decimal(18,2)");

        // Customer -> RegisteredBy (Staff) — restrict so deleting staff doesn't wipe customers
        modelBuilder.Entity<Customer>()
            .HasOne(c => c.RegisteredBy)
            .WithMany()
            .HasForeignKey(c => c.RegisteredByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // ServiceAppointment -> Customer — cascade so deleting customer removes their appointments
        modelBuilder.Entity<ServiceAppointment>()
            .HasOne(a => a.Customer)
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // PartRequest -> Customer — cascade
        modelBuilder.Entity<PartRequest>()
            .HasOne(pr => pr.Customer)
            .WithMany()
            .HasForeignKey(pr => pr.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // ServiceReview -> Customer — cascade
        modelBuilder.Entity<ServiceReview>()
            .HasOne(r => r.Customer)
            .WithMany()
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // ServiceRecord -> Customer — cascade
        modelBuilder.Entity<ServiceRecord>()
            .HasOne(sr => sr.Customer)
            .WithMany()
            .HasForeignKey(sr => sr.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // ServiceRecord -> ServiceAppointment — set null (appointment may already be deleted)
        modelBuilder.Entity<ServiceRecord>()
            .HasOne(sr => sr.ServiceAppointment)
            .WithMany()
            .HasForeignKey(sr => sr.ServiceAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        // ServiceRecord -> Staff — restrict
        modelBuilder.Entity<ServiceRecord>()
            .HasOne(sr => sr.Staff)
            .WithMany()
            .HasForeignKey(sr => sr.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // PurchaseRecord -> Customer — cascade
        modelBuilder.Entity<PurchaseRecord>()
            .HasOne(pr => pr.Customer)
            .WithMany()
            .HasForeignKey(pr => pr.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // PurchaseRecord -> Part — restrict
        modelBuilder.Entity<PurchaseRecord>()
            .HasOne(pr => pr.Part)
            .WithMany()
            .HasForeignKey(pr => pr.PartId)
            .OnDelete(DeleteBehavior.Restrict);

        // PurchaseRecord -> Staff — restrict
        modelBuilder.Entity<PurchaseRecord>()
            .HasOne(pr => pr.Staff)
            .WithMany()
            .HasForeignKey(pr => pr.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // SalesInvoice -> Customer — cascade
        modelBuilder.Entity<SalesInvoice>()
            .HasOne(s => s.Customer)
            .WithMany()
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // SalesInvoice -> Staff — restrict
        modelBuilder.Entity<SalesInvoice>()
            .HasOne(s => s.CreatedBy)
            .WithMany()
            .HasForeignKey(s => s.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // SalesInvoice decimal precision
        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.SubTotal)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.DiscountAmount)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.TotalAmount)
            .HasColumnType("decimal(18,2)");

        // SalesInvoiceItem -> SalesInvoice — cascade
        modelBuilder.Entity<SalesInvoiceItem>()
            .HasOne(i => i.SalesInvoice)
            .WithMany(s => s.Items)
            .HasForeignKey(i => i.SalesInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // SalesInvoiceItem -> Part — restrict
        modelBuilder.Entity<SalesInvoiceItem>()
            .HasOne(i => i.Part)
            .WithMany()
            .HasForeignKey(i => i.PartId)
            .OnDelete(DeleteBehavior.Restrict);

        // SalesInvoiceItem decimal precision
        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.UnitPrice)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.TotalPrice)
            .HasColumnType("decimal(18,2)");

        // PurchaseInvoice -> Vendor — restrict
        modelBuilder.Entity<PurchaseInvoice>()
            .HasOne(p => p.Vendor)
            .WithMany()
            .HasForeignKey(p => p.VendorId)
            .OnDelete(DeleteBehavior.Restrict);

        // PurchaseInvoice -> Staff — restrict
        modelBuilder.Entity<PurchaseInvoice>()
            .HasOne(p => p.CreatedBy)
            .WithMany()
            .HasForeignKey(p => p.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // Purchase Invoice decimal precision
        modelBuilder.Entity<PurchaseInvoice>()
            .Property(p => p.TotalAmount)
            .HasColumnType("decimal(18, 2)");

        // PurchaseInvoiceItem -> PurchaseInvoice — cascade
        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasOne(i => i.PurchaseInvoice)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PurchaseInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // PurchaseInvoiceItem -> Part — restrict
        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasOne(i => i.Part)
            .WithMany()
            .HasForeignKey(i => i.PartId)
            .OnDelete(DeleteBehavior.Restrict);

        // PurchaseInvoiceItem decimal precision
        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.UnitPrice)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.TotalPrice)
            .HasColumnType("decimal(18,2)");
    }
}