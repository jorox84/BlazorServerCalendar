using BlazorServerCalendar.Models;
using Microsoft.AspNetCore.Components;

namespace BlazorServerCalendar.Components;

public class CalendarBaseView : ComponentBase
{
    [Parameter] public DateTime Date { get; set; }
    [Parameter] public List<CalendarEvent> Events { get; set; } = new();
    [Parameter] public EventCallback<CalendarEvent> OnEdit { get; set; }

    protected DateTime StartOfWeek => Date.AddDays(-(((int)Date.DayOfWeek + 6) % 7)).Date;
}
