namespace BlazorServerCalendar.Models;

public class CalendarEvent
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public string? Color { get; set; } = "#4F46E5";
    public bool AllDay { get; set; } = false;
    // Recurrence rule (RFC 5545)
    public string? RRule { get; set; }
}
