using Microsoft.EntityFrameworkCore;
using ProductManagement.API.Data;
using ProductManagement.API.Services;
using FluentValidation;
using Scalar.AspNetCore;
using ProductManagement.API.ErrorHandling;
using Microsoft.AspNetCore.HttpLogging;

builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod |
                            HttpLoggingFields.RequestPath |
                            HttpLoggingFields.ResponseStatusCode |
                            HttpLoggingFields.Duration;
});

var builder = WebApplication.CreateBuilder(args);
app.Map("/health", branch =>
    branch.Run(async context =>
        await context.Response.WriteAsJsonAsync(new { status = "ok" })));
        app.UseMiddleware<MaintenanceMiddleware>();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
app.UseHttpLogging();
// Register AppDbContext with the connection string from appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddAutoMapper(cfg => { }, typeof(Program));

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});
var app = builder.Build();
app.UseResponseCompression();
//app.UseHttpLogging();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/ping")
    {
        await context.Response.WriteAsync("pong");
        return;
    }

    await next();
});

app.Use(async (context, next) =>
{
    if (context.Request.Headers["X-Fail"] == "true")
        throw new InvalidOperationException("Boom from middleware");

    await next();
});

app.UseExceptionHandler();

app.UseHttpsRedirection();
app.UseAuthorization();

app.Run(async context =>
    await context.Response.WriteAsync("run!"));

app.MapControllers();
app.Run();
