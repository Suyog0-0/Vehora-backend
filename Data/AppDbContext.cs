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
            .HasIndex(c => c.VehicleNumber)
            .IsUnique();

        modelBuilder.Entity<Customer>()
            .HasOne(c => c.RegisteredBy)
            .WithMany()
            .HasForeignKey(c => c.RegisteredByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ServiceAppointment>()
            .HasOne(a => a.Customer)
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PartRequest>()
            .HasOne(pr => pr.Customer)
            .WithMany()
            .HasForeignKey(pr => pr.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ServiceReview>()
            .HasOne(r => r.Customer)
            .WithMany()
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ServiceRecord>()
            .HasOne(sr => sr.Customer)
            .WithMany()
            .HasForeignKey(sr => sr.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ServiceRecord>()
            .HasOne(sr => sr.ServiceAppointment)
            .WithMany()
            .HasForeignKey(sr => sr.ServiceAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ServiceRecord>()
            .HasOne(sr => sr.Staff)
            .WithMany()
            .HasForeignKey(sr => sr.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseRecord>()
            .HasOne(pr => pr.Customer)
            .WithMany()
            .HasForeignKey(pr => pr.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PurchaseRecord>()
            .HasOne(pr => pr.Part)
            .WithMany()
            .HasForeignKey(pr => pr.PartId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseRecord>()
            .HasOne(pr => pr.Staff)
            .WithMany()
            .HasForeignKey(pr => pr.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesInvoice>()
            .HasOne(s => s.Customer)
            .WithMany()
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SalesInvoice>()
            .HasOne(s => s.CreatedBy)
            .WithMany()
            .HasForeignKey(s => s.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.SubTotal)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.DiscountAmount)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.TotalAmount)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SalesInvoiceItem>()
            .HasOne(i => i.SalesInvoice)
            .WithMany(s => s.Items)
            .HasForeignKey(i => i.SalesInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // CHANGED: was Restrict, now SetNull so parts can be deleted while keeping invoice history
        modelBuilder.Entity<SalesInvoiceItem>()
            .HasOne(i => i.Part)
            .WithMany()
            .HasForeignKey(i => i.PartId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.UnitPrice)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.TotalPrice)
            .HasColumnType("decimal(18,2)");

        // CHANGED: was Restrict, now SetNull so vendors can be deleted while keeping invoice history
        modelBuilder.Entity<PurchaseInvoice>()
            .HasOne(p => p.Vendor)
            .WithMany()
            .HasForeignKey(p => p.VendorId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<PurchaseInvoice>()
            .HasOne(p => p.CreatedBy)
            .WithMany()
            .HasForeignKey(p => p.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(p => p.TotalAmount)
            .HasColumnType("decimal(18, 2)");

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasOne(i => i.PurchaseInvoice)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PurchaseInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // CHANGED: was Restrict, now SetNull so parts can be deleted while keeping purchase history
        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasOne(i => i.Part)
            .WithMany()
            .HasForeignKey(i => i.PartId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.UnitPrice)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.TotalPrice)
            .HasColumnType("decimal(18,2)");
    }
}
