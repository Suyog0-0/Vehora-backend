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

// Services
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<EmailService>();

// PDF Service
builder.Services.AddScoped<PdfService>();

// Background service
builder.Services.AddHostedService<OverdueReminderService>();

// Authentication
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

// Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Vehora API",
        Version = "v1",
        Description = "Vehicle service center management API"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token"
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

// Seed data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    db.Database.Migrate();

    // Admin
    if (!db.Staff.Any(s => s.Email == "admin@vehora.com"))
    {
        db.Staff.Add(new VehoraBackend.Models.Staff
        {
            StaffId = "ADMIN-000001",
            FullName = "Admin",
            Email = "admin@vehora.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("qwe123"),
            Role = "Admin",
            Phone = "0000000000",
            IsDefault = true,
        });
    }

    // Staff
    if (!db.Staff.Any(s => s.Email == "staff@gmail.com"))
    {
        db.Staff.Add(new VehoraBackend.Models.Staff
        {
            StaffId = "STAFF-000001",
            FullName = "Default Staff",
            Email = "staff@gmail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("qwe123"),
            Role = "Staff",
            Phone = "1111111111",
            IsDefault = true,
        });
    }


    db.SaveChanges();

    // Customer
    if (!db.Customers.Any(c => c.Email == "customer@gmail.com"))
    {
        var adminId = db.Staff.First(s => s.Email == "admin@vehora.com").Id;

        db.Customers.Add(new VehoraBackend.Models.Customer
        {
            CustomerId = "VHR-000001",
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
            IsDefault = true,
        });
    }

    // Vendor
    if (!db.Vendors.Any(v => v.Email == "default@vendor.com"))
    {
        db.Vendors.Add(new VehoraBackend.Models.Vendor
        {
            VendorId = "VND-000001",
            Name = "Default Vendor",
            ContactPerson = "Default Contact",
            Phone = "3333333333",
            Email = "default@vendor.com",
            Address = "Kathmandu, Nepal",
            IsDefault = true,
        });
    }

    // Part
    if (!db.Parts.Any(p => p.Name == "Default Part"))
    {
        db.Parts.Add(new VehoraBackend.Models.Part
        {
            Name = "Default Part",
            Category = "General",
            Price = 1000.00m,
            StockQuantity = 20,
            Description = "System default part. Do not delete.",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        });
    }

    db.SaveChanges();
}

// Static files
app.UseStaticFiles();

app.UseCors("AllowFrontend");

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vehora API");
    c.RoutePrefix = "swagger";
    c.DisplayRequestDuration();
    c.DefaultModelsExpandDepth(-1);
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();