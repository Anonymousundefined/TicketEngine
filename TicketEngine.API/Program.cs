using TicketEngine.API.Hubs;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using TicketEngine.Application.Interfaces;
using TicketEngine.Infrastructure.Persistence;
using TicketEngine.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

// Enable CORS so React frontend (localhost & Vercel/Render) can call the API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.SetIsOriginAllowed(_ => true).AllowCredentials()
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("X-Idempotent-Replay"));
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<SeatPresenceService>();
builder.Services.AddSingleton<OutboxQueue>();
builder.Services.AddHostedService<OutboxWorkerService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IPdfTicketGenerator, PdfTicketGenerator>();
builder.Services.AddHttpClient<IEmailSender, BrevoEmailSender>();
builder.Services.AddHttpClient<IRazorpayPaymentService, RazorpayPaymentService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Configure JWT Bearer Authentication with clean unmapped claims ("sub", "role")
var jwtSecret = builder.Configuration["Jwt:SecretKey"] ?? "TicketEngine_SuperSecret_ProductionKey_2026_ChangeMe!";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "TicketEngine",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "TicketEngineUsers",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            RoleClaimType = "role",
            NameClaimType = "sub"
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
    await authService.EnsureAdminSeededAsync();
}

app.MapOpenApi();
app.MapScalarApiReference();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "TicketEngine API v1");
    options.RoutePrefix = "swagger";
});

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapHub<SeatHub>("/hubs/seats");
app.MapControllers();

app.Run();
