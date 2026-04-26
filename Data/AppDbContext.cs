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
    }
}