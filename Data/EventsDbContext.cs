using BlazorServerCalendar.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorServerCalendar.Data;

public class EventsDbContext : DbContext
{
    public EventsDbContext(DbContextOptions<EventsDbContext> options) : base(options) { }
    public DbSet<CalendarEvent> Events => Set<CalendarEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CalendarEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Color).HasMaxLength(16);
            e.Property(x => x.RRule).HasMaxLength(1024);
        });
        base.OnModelCreating(modelBuilder);
    }
}
