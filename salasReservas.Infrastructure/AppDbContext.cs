using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using salasReservas.Domain.Entities;

namespace salasReservas.Infrastructure;

public class AppDbContext : IdentityDbContext<User, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Location).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Capacity).IsRequired();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            
            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.Location);
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Start).IsRequired();
            entity.Property(e => e.End).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            
            entity.HasOne(r => r.User)
                  .WithMany(u => u.Reservations)
                  .HasForeignKey(r => r.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
                  
            entity.HasOne(r => r.Room)
                  .WithMany()
                  .HasForeignKey(r => r.RoomId)
                  .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.RoomId);
            entity.HasIndex(e => e.Start);
            entity.HasIndex(e => e.End);
            
            entity.HasIndex(e => new { e.RoomId, e.Start, e.End });
        });

 
        modelBuilder.Entity<User>().ToTable("Users");
        modelBuilder.Entity<IdentityRole<Guid>>().ToTable("Roles");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
            entity.Property(e => e.UserName).IsRequired().HasMaxLength(256);
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
        });


        modelBuilder.Entity<IdentityRole<Guid>>().HasData(
            new IdentityRole<Guid> 
            { 
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), 
                Name = "Admin", 
                NormalizedName = "ADMIN" 
            },
            new IdentityRole<Guid> 
            { 
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), 
                Name = "User", 
                NormalizedName = "USER" 
            }
        );
    }


    public async Task<bool> HasReservationOverlapAsync(Guid roomId, DateTime start, DateTime end)
    {
        return await Reservations
            .AnyAsync(r => r.RoomId == roomId && 
                          r.Start < end && 
                          r.End > start);
    }


    public async Task<List<Reservation>> GetActiveReservationsAsync(Guid roomId)
    {
        var now = DateTime.UtcNow;
        return await Reservations
            .Include(r => r.User)
            .Where(r => r.RoomId == roomId && r.End > now)
            .OrderBy(r => r.Start)
            .ToListAsync();
    }

 
    public async Task<List<Reservation>> GetUserReservationsAsync(Guid userId)
    {
        return await Reservations
            .Include(r => r.Room)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Start)
            .ToListAsync();
    }

    public async Task<List<Room>> GetActiveRoomsAsync()
    {
        return await Rooms
            .Where(r => r.IsActive)
            .OrderBy(r => r.Name)
            .ToListAsync();
    }
}
