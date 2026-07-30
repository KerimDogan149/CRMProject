using Microsoft.EntityFrameworkCore;
using CRMProject.Models;

namespace CRMProject.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<AppUser> AppUsers { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<CustomerNote> CustomerNotes { get; set; }
        public DbSet<Reminder> Reminders { get; set; }
        public DbSet<Termin> Termins { get; set; }
        public DbSet<SalesmanTruck> SalesmanTrucks { get; set; }
        public DbSet<UserSession> UserSessions { get; set; }
        public DbSet<UserActivityLog> UserActivityLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }
    }
}
