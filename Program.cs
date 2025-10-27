using BlazorServerCalendar.Data;
using BlazorServerCalendar.Services;
using BlazorServerCalendar.Hubs;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

builder.Services.AddDbContext<EventsDbContext>(options =>
    options.UseSqlite("Data Source=calendar.db"));

builder.Services.AddScoped<CalendarService>();
builder.Services.AddMudServices();

var app = builder.Build();

// Ensure DB
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EventsDbContext>();
    db.Database.EnsureCreated();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapBlazorHub();
app.MapHub<EventsHub>("/hubs/events");

// ICS export
app.MapGet("/ics/export", async (HttpContext ctx, CalendarService svc) =>
{
    var qs = ctx.Request.Query;
    var from = DateTime.TryParse(qs["from"], out var f) ? f : DateTime.Today.AddMonths(-1);
    var to = DateTime.TryParse(qs["to"], out var t) ? t : DateTime.Today.AddMonths(3);
    var ics = await svc.ExportIcsAsync(from, to);
    ctx.Response.ContentType = "text/calendar";
    return Results.Text(ics);
});

app.MapFallbackToPage("/_Host");

app.Run();
