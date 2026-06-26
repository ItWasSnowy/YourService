using Microsoft.EntityFrameworkCore;
using YourService.Models;

namespace YourService.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Master> Masters { get; set; }
        public DbSet<RepairOrder> RepairOrders { get; set; }
        public DbSet<WorkEntry> WorkEntries { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .Property(u => u.Role)
                .HasConversion<int>();

            modelBuilder.Entity<RepairOrder>()
                .Property(r => r.Status)
                .HasConversion<int>();

            modelBuilder.Entity<User>()
                .HasOne(u => u.Client)
                .WithOne(c => c.User)
                .HasForeignKey<Client>(c => c.UserId);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Master)
                .WithOne(m => m.User)
                .HasForeignKey<Master>(m => m.UserId);

            modelBuilder.Entity<Client>()
                .HasMany(c => c.RepairOrders)
                .WithOne(r => r.Client)
                .HasForeignKey(r => r.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Master>()
                .HasMany(m => m.RepairOrders)
                .WithOne(r => r.Master)
                .HasForeignKey(r => r.MasterId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<RepairOrder>()
                .HasMany(r => r.WorkEntries)
                .WithOne(w => w.RepairOrder)
                .HasForeignKey(w => w.RepairOrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

