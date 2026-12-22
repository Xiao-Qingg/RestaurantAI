using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var dbProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? (dbProvider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase)
        ? "Data Source=data/restaurant_ai.db"
        : string.Empty);

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (dbProvider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        options.UseSqlite(connStr);
    else
        options.UseSqlServer(connStr);
});

builder.Services.AddScoped<CurrentUserService>();

builder.Services.AddHttpClient<AiClientService>(client =>
{
    var baseUrl = builder.Configuration["AiService:BaseUrl"] ?? "http://localhost:8000";
    client.BaseAddress = new Uri(baseUrl);
    var timeoutSec = int.TryParse(builder.Configuration["AiService:TimeoutSeconds"], out var t) ? t : 60;
    client.Timeout = TimeSpan.FromSeconds(timeoutSec);
});

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Missing Jwt:Key");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// Seed tài khoản mặc định & dữ liệu mẫu khi khởi chạy
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (dbProvider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        await db.Database.EnsureCreatedAsync();
    await DbInitializer.SeedAsync(db);
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("FrontendPolicy");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (AppDbContext db) =>
{
    var dbConnected = await db.Database.CanConnectAsync();
    var payload = new
    {
        status = dbConnected ? "ok" : "degraded",
        service = "restaurant-ai-api",
        provider = dbProvider,
        database = dbConnected ? "connected" : "disconnected",
        timestampUtc = DateTime.UtcNow
    };
    return dbConnected ? Results.Ok(payload) : Results.Json(payload, statusCode: 503);
}).AllowAnonymous();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
