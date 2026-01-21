using EventFlowPro.Api.Models;

namespace EventFlowPro.Api.Data
{
    public class EventFlowDbContext : DbContext
    {
        public EventFlowDbContext(DbContextOptions<EventFlowDbContext> options) : base(options) { }

        public DbSet<Admin> Admins => Set<Admin>();
        public DbSet<EventCategory> Categories => Set<EventCategory>();
        public DbSet<Event> Events => Set<Event>();
        public DbSet<Attendee> Attendees => Set<Attendee>();
        public DbSet<Registration> Registrations => Set<Registration>();
        public DbSet<CheckIn> CheckIns => Set<CheckIn>();
        public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Admin>(e =>
            {
                e.HasIndex(x => x.Email).IsUnique();
            });

            modelBuilder.Entity<Attendee>(e =>
            {
                e.HasIndex(x => x.Email).IsUnique();
            });

            modelBuilder.Entity<EventCategory>(e =>
            {
                e.HasIndex(x => x.Name).IsUnique();
            });

            modelBuilder.Entity<Event>(e =>
            {
                e.HasOne(ev => ev.Category)
                    .WithMany(c => c.Events)
                    .HasForeignKey(ev => ev.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.Title, x.Date }).IsUnique(false);
            });

            modelBuilder.Entity<Registration>(e =>
            {
                e.HasKey(r => new { r.EventId, r.AttendeeId });
                e.HasIndex(x => new { x.EventId, x.AttendeeId }).IsUnique();
                e.HasOne(r => r.Event)
                    .WithMany(ev => ev.Registrations)
                    .HasForeignKey(r => r.EventId)
                    .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(r => r.Attendee)
                    .WithMany(a => a.Registrations)
                    .HasForeignKey(r => r.AttendeeId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<CheckIn>(e =>
            {
                e.HasIndex(x => new { x.EventId, x.AttendeeId }).IsUnique();
                e.HasOne(c => c.Registration)
                    .WithMany(r => r.CheckIns)
                    .HasForeignKey(c => new { c.EventId, c.AttendeeId })
                    .HasPrincipalKey(r => new { r.EventId, r.AttendeeId })
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Seed a single admin record (NO HASH as requested)
            modelBuilder.Entity<Admin>().HasData(new Admin
            {
                Id = 1,
                Name = "System Admin",
                Email = "admin@eventflow.pro",
                Password = "admin123"
            });

            // Seed base categories
            var categories = new[]
            {
                "Conference","Workshop","Seminar","Networking","Training","Social Event","Product Launch"
            };
            int catId = 1;
            var catSeeds = categories.Select(n => new EventCategory { Id = catId++, Name = n });
            modelBuilder.Entity<EventCategory>().HasData(catSeeds);
        }
    }
}