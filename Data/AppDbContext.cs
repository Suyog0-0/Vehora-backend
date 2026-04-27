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

        modelBuilder.Entity<Customer>()
            .HasOne(c => c.RegisteredBy)
            .WithMany()
            .HasForeignKey(c => c.RegisteredByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // PurchaseInvoice -> Vendor
        modelBuilder.Entity<PurchaseInvoice>()
            .HasOne(p => p.Vendor)
            .WithMany()
            .HasForeignKey(p => p.VendorId)
            .OnDelete(DeleteBehavior.Restrict);

        // PurchaseInvoice -> Staff
        modelBuilder.Entity<PurchaseInvoice>()
            .HasOne(p => p.CreatedBy)
            .WithMany()
            .HasForeignKey(p => p.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // Purchase Invoice decimal precision
        modelBuilder.Entity<PurchaseInvoice>()
            .Property(p => p.TotalAmount)
            .HasColumnType("decimal(18, 2)");

        // PurchaseInvoiceItem -> PurchaseInvoice
        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasOne(i => i.PurchaseInvoice)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PurchaseInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // PurchaseInvoiceItem -> Part
        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasOne(i => i.Part)
            .WithMany()
            .HasForeignKey(i => i.PartId)
            .OnDelete(DeleteBehavior.Restrict);

        // PurchaseInvoiceItem decimal precision
        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.UnitPrice)
            .HasColumnType("decima(18,2)");

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.TotalPrice)
            .HasColumnType("decimal(18,2)");

        // Sales Invoice -> Customer
        modelBuilder.Entity<SalesInvoice>()
            .HasOne(s => s.Customer)
            .WithMany()
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // SalesInvoice -> Staff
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

        // SalesInvoiceItem -> SalesInvoice
        modelBuilder.Entity<SalesInvoiceItem>()
            .HasOne(i => i.SalesInvoice)
            .WithMany(s => s.Items)
            .HasForeignKey(i => i.SalesInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // SalesInvoiceItem -> Part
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

    }
}