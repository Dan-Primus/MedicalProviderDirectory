using System.Text;
using MedicalProviderDirectory.Api.Services;
using MedicalProviderDirectory.Core.Services;
using MedicalProviderDirectory.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.FileProviders.Physical;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// --- Database ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- Authentication (JWT) ---
var jwtSecret = builder.Configuration["Jwt:Secret"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"]!;
var jwtAudience = builder.Configuration["Jwt:Audience"]!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        };

        // Also accept token from cookie
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.TryGetValue("token", out var cookieToken))
                    context.Token = cookieToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// --- Services ---
builder.Services.AddSingleton<CsvParserService>();
builder.Services.AddSingleton<PromptGeneratorService>();
builder.Services.AddSingleton<ImageProcessorService>();

// Register HTTP client factory (required for IHttpClientFactory)
builder.Services.AddHttpClient();

// AI image generation service (uses scoped DbContext)
builder.Services.AddScoped<AiImageService>();

// --- Controllers & Swagger ---
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Medical Provider Directory API",
        Version = "v1",
        Description = "API for managing medical providers, AI image prompts, and provider images."
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// --- Paths (use ContentRootPath so VS/working-directory can't break you) ---
var contentRoot = app.Environment.ContentRootPath;
var adminPath = Path.Combine(contentRoot, "wwwroot", "admin");
var publicPath = Path.Combine(contentRoot, "wwwroot", "public");

// --- Ensure upload directories exist ---
var uploadDir = Path.Combine(contentRoot, builder.Configuration["Upload:Directory"] ?? "uploads");
Directory.CreateDirectory(Path.Combine(uploadDir, "csv"));
Directory.CreateDirectory(Path.Combine(uploadDir, "images", "pending"));
Directory.CreateDirectory(Path.Combine(uploadDir, "images", "approved"));
Directory.CreateDirectory(Path.Combine(uploadDir, "images", "rejected"));

// --- Middleware pipeline ---
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 1) Serve default static files from wwwroot (optional but harmless)
app.UseStaticFiles();

// 2) Serve uploaded images at /images
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Path.Combine(uploadDir, "images")),
    RequestPath = "/images"
});

// 3) IMPORTANT: Branch /admin so it never gets "shadowed" by Public-at-root static files
if (Directory.Exists(adminPath))
{
    app.Map("/admin", adminApp =>
    {
        // Serve /admin/assets/* etc from wwwroot/admin
        adminApp.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(adminPath),
            // RequestPath is NOT set inside a Map("/admin") branch
        });

        // SPA fallback for /admin (but don't hijack real files)
        adminApp.Run(async context =>
        {
            if (Path.HasExtension(context.Request.Path.Value))
            {
                context.Response.StatusCode = 404;
                return;
            }

            var indexPath = Path.Combine(adminPath, "index.html");
            if (File.Exists(indexPath))
            {
                context.Response.ContentType = "text/html";
                await context.Response.SendFileAsync(indexPath);
            }
            else
            {
                context.Response.StatusCode = 404;
                await context.Response.WriteAsync("Admin UI not built. Run 'npm run build' in ClientApp/admin.");
            }
        });
    });
}

// 4) Serve Public SPA at root from wwwroot/public
if (Directory.Exists(publicPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(publicPath),
        RequestPath = ""
    });
}

app.UseAuthentication();
app.UseAuthorization();

// Map API controllers
app.MapControllers();

// Health check
app.MapGet("/api/health", () => Results.Ok(new { status = "ok", timestamp = DateTime.UtcNow }));

// Public SPA fallback: everything else (that isn't a file) -> public/index.html
app.MapFallback(async context =>
{
    if (Path.HasExtension(context.Request.Path.Value))
    {
        context.Response.StatusCode = 404;
        return;
    }

    var indexPath = Path.Combine(publicPath, "index.html");
    if (File.Exists(indexPath))
    {
        context.Response.ContentType = "text/html";
        await context.Response.SendFileAsync(indexPath);
    }
    else
    {
        context.Response.StatusCode = 404;
        await context.Response.WriteAsync("Public UI not built. Run 'npm run build' in ClientApp/public.");
    }
});

// --- Database migration + seeding on startup ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    var adminEmail = builder.Configuration["Admin:Email"] ?? "admin@example.com";
    var adminPassword = builder.Configuration["Admin:Password"] ?? "ChangeMe123!";
    var adminHash = BCrypt.Net.BCrypt.HashPassword(adminPassword);
    await DbSeeder.SeedAsync(db, adminEmail, adminHash);
}

Console.WriteLine($"""

  ┌──────────────────────────────────────────────┐
  │  Medical Provider Directory                   │
  │  Swagger:       https://localhost:5001/swagger│
  │  Admin Panel:   https://localhost:5001/admin  │
  │  Public Site:   https://localhost:5001        │
  │  Environment:   {app.Environment.EnvironmentName,-28}│
  └──────────────────────────────────────────────┘
  """);

app.Run();
