using APSRTC.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace APSRTC.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Duty> DutyDetails => Set<Duty>();
    public DbSet<Leave> Leaves => Set<Leave>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<PreviousDuty> PreviousDuties => Set<PreviousDuty>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // users
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Email).HasColumnName("email");
            e.Property(x => x.ContactNumber).HasColumnName("contact_number");
            e.Property(x => x.Category).HasColumnName("category");
            e.Property(x => x.District).HasColumnName("district");
            e.Property(x => x.Depo).HasColumnName("depo");
            e.Property(x => x.Password).HasColumnName("password");
            e.Property(x => x.CreatedDate).HasColumnName("created_date");
        });

        // duty_details
        modelBuilder.Entity<Duty>(e =>
        {
            e.ToTable("duty_details");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.District).HasColumnName("district");
            e.Property(x => x.Depo).HasColumnName("depo");
            e.Property(x => x.Village).HasColumnName("village");
            e.Property(x => x.BusType).HasColumnName("bus_type");
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.Property(x => x.StartTime).HasColumnName("start_time");
            e.Property(x => x.EndTime).HasColumnName("end_time");
        });

        // leaves
        modelBuilder.Entity<Leave>(e =>
        {
            e.ToTable("leaves");
            e.Property(x => x.LeaveId).HasColumnName("leave_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Email).HasColumnName("email");
            e.Property(x => x.Reason).HasColumnName("reason");
            e.Property(x => x.FromDate).HasColumnName("from_date");
            e.Property(x => x.ToDate).HasColumnName("to_date");
            e.Property(x => x.Status).HasColumnName("status");

            // Match JPA default via @PrePersist in Leave entity
            e.Property(x => x.Status).HasDefaultValue("PENDING");
        });

        // login_histories
        modelBuilder.Entity<LoginHistory>(e =>
        {
            e.ToTable("login_histories");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Timestamp).HasColumnName("timestamp");
            e.Property(x => x.DataId).HasColumnName("data_id");

            e.HasOne(x => x.Data)
             .WithMany()
             .HasForeignKey(x => x.DataId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // previous_duties
        modelBuilder.Entity<PreviousDuty>(e =>
        {
            e.ToTable("previous_duties");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.District).HasColumnName("district");
            e.Property(x => x.Depo).HasColumnName("depo");
            e.Property(x => x.Village).HasColumnName("village");
            e.Property(x => x.BusType).HasColumnName("bus_type");
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.Property(x => x.StartTime).HasColumnName("start_time");
            e.Property(x => x.EndTime).HasColumnName("end_time");
        });

        base.OnModelCreating(modelBuilder);
    }
}

