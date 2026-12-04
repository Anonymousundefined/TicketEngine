using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TicketEngine.Application.Interfaces;
using TicketEngine.Infrastructure.Persistence;
using TicketEngine.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IBookingService, BookingService>();

var app = builder.Build();

// Auto-apply pending EF Core migrations on startup (essential for cloud deployment)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.MapOpenApi();
app.MapScalarApiReference();

app.UseAuthorization();
app.MapControllers();

app.Run();
