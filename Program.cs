using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using VehoraBackend.Data;
using VehoraBackend.Services;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// JWT
builder.Services.AddScoped<JwtService>();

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
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

builder.Services.AddAuthorization();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
// Swagger with JWT support
builder.Services.AddSwaggerGen(c =>
{
c.SwaggerDoc("v1", new OpenApiInfo
{
    Title = "Vehora API",
    Version = "v1",
    Description = "Vehicle service center management API"
});

// JWT Bearer auth scheme for the Authorize button
c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
{
    Name = "Authorization",
    Type = SecuritySchemeType.Http,
    Scheme = "Bearer",
    BearerFormat = "JWT",
    In = ParameterLocation.Header,
    Description = "Enter your JWT token. Example: eyJhbGci..."
});

c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Program.cs (seeding section only — replace the existing seed block)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // Seed default Admin
    if (!db.Staff.Any(s => s.Email == "admin@vehora.com"))
    {
        db.Staff.Add(new VehoraBackend.Models.Staff
        {
            FullName = "Admin",
            Email = "admin@vehora.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("qwe123"),
            Role = "Admin",
            Phone = "0000000000",
        });
    }

    // Seed default Staff
    if (!db.Staff.Any(s => s.Email == "staff@gmail.com"))
    {
        db.Staff.Add(new VehoraBackend.Models.Staff
        {
            FullName = "Default Staff",
            Email = "staff@gmail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("qwe123"),
            Role = "Staff",
            Phone = "1111111111",
        });
    }

    db.SaveChanges();

    // Seed default Customer (needs a RegisteredByStaffId — use admin)
    if (!db.Customers.Any(c => c.Email == "customer@gmail.com"))
    {
        var adminId = db.Staff.First(s => s.Email == "admin@vehora.com").Id;
        db.Customers.Add(new VehoraBackend.Models.Customer
        {
            FullName = "Default Customer",
            Email = "customer@gmail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("qwe123"),
            Phone = "2222222222",
            Address = "Kathmandu",
            VehicleNumber = "BA 1 CHA 0001",
            VehicleMake = "Toyota",
            VehicleModel = "Hilux",
            VehicleYear = 2020,
            RegisteredByStaffId = adminId,
        });
        db.SaveChanges();
    }
}

app.UseCors("AllowFrontend");  
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vehora API v1");
    c.RoutePrefix = "swagger";           // access at /swagger
    c.DisplayRequestDuration();          // shows response time
    c.DefaultModelsExpandDepth(-1);      // collapse schemas by default
});

app.MapControllers();
app.Run();