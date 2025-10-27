using BlazorServerCalendar.Data;
using BlazorServerCalendar.Models;
using BlazorServerCalendar.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

// Ical.Net
using CalEvent = Ical.Net.CalendarComponents.CalendarEvent;
using Ical.Net;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;

namespace BlazorServerCalendar.Services;

public class CalendarService
{
    private readonly EventsDbContext _db;
    private readonly IHubContext<EventsHub> _hub;
    public CalendarService(EventsDbContext db, IHubContext<EventsHub> hub)
    {
        _db = db; _hub = hub;
    }

    public async Task<List<CalendarEvent>> GetInRangeAsync(DateTime from, DateTime to)
    {
        var src = await _db.Events
            .Where(e => e.End > from && (e.RRule != null || e.Start < to))
            .ToListAsync();

        var expanded = new List<CalendarEvent>();

        foreach (var e in src)
        {
            if (string.IsNullOrWhiteSpace(e.RRule))
            {
                expanded.Add(e);
                continue;
            }

            var ce = new CalEvent
            {
                Summary = e.Title,
                DtStart = new CalDateTime(e.Start),
                DtEnd = new CalDateTime(e.End)
            };
            ce.RecurrenceRules = new List<RecurrencePattern> { new RecurrencePattern(e.RRule!) };

            var occs = ce.GetOccurrences(from, to);
            foreach (var occ in occs)
            {
                expanded.Add(new CalendarEvent
                {
                    Id = e.Id, // reference source id
                    Title = e.Title,
                    Start = occ.Period.StartTime.AsSystemLocal,
                    End = occ.Period.EndTime.AsSystemLocal,
                    Description = e.Description,
                    Location = e.Location,
                    Color = e.Color,
                    AllDay = e.AllDay,
                    RRule = e.RRule
                });
            }
        }

        // Include non-recurring already added
        return expanded.OrderBy(x => x.Start).ToList();
    }

    public async Task<CalendarEvent?> GetAsync(int id) => await _db.Events.FindAsync(id);

    public async Task<CalendarEvent> AddAsync(CalendarEvent e)
    {
        _db.Events.Add(e);
        await _db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("EventChanged", "add", e.Id);
        return e;
    }

    public async Task UpdateAsync(CalendarEvent e)
    {
        _db.Events.Update(e);
        await _db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("EventChanged", "update", e.Id);
    }

    public async Task DeleteAsync(int id)
    {
        var e = await _db.Events.FindAsync(id);
        if (e is not null)
        {
            _db.Events.Remove(e);
            await _db.SaveChangesAsync();
            await _hub.Clients.All.SendAsync("EventChanged", "delete", id);
        }
    }

    public async Task<string> ExportIcsAsync(DateTime from, DateTime to)
    {
        var all = await _db.Events.Where(e => e.End > from && e.Start < to || e.RRule != null).ToListAsync();
        var cal = new Ical.Net.Calendar();
        foreach (var e in all)
        {
            var ce = new CalEvent
            {
                Summary = e.Title,
                DtStart = new CalDateTime(e.Start),
                DtEnd = new CalDateTime(e.End),
                Description = e.Description,
                Location = e.Location,
                Uid = $"evt-{e.Id}@blazorcal"
            };
            if (!string.IsNullOrWhiteSpace(e.RRule))
                ce.RecurrenceRules = new List<RecurrencePattern> { new RecurrencePattern(e.RRule!) };
            cal.Events.Add(ce);
        }
        var serializer = new CalendarSerializer(cal);
        return serializer.SerializeToString();
    }

    public async Task<int> ImportIcsAsync(string icsText)
    {
        var cal = Ical.Net.Calendar.Load(icsText);
        int count = 0;
        foreach (var ev in cal.Events)
        {
            var e = new CalendarEvent
            {
                Title = ev.Summary ?? "Untitled",
                Start = ev.DtStart.AsSystemLocal,
                End = ev.DtEnd?.AsSystemLocal ?? ev.DtStart.AsSystemLocal.AddHours(1),
                Description = ev.Description,
                Location = ev.Location,
                Color = "#4F46E5",
                RRule = ev.RecurrenceRules?.FirstOrDefault()?.ToString()
            };
            _db.Events.Add(e);
            count++;
        }
        await _db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("EventChanged", "import", 0);
        return count;
    }
}
