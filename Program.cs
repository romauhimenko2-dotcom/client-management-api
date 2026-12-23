using FluentValidation;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.EntityFrameworkCore;
using ProductManagement.API.Data;
using ProductManagement.API.ErrorHandling;
using ProductManagement.API.Middleware;
using ProductManagement.API.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAutoMapper(cfg => { }, typeof(Program));
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IClientService, ClientService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod |
                            HttpLoggingFields.RequestPath |
                            HttpLoggingFields.ResponseStatusCode |
                            HttpLoggingFields.Duration;
});

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

builder.Services.AddRequestTimeouts();

var app = builder.Build();

// 1. Окрема гілка для перевірки стану (завжди доступна, навіть у режимі обслуговування)
app.Map("/health", branch =>
    branch.Run(async context =>
        await context.Response.WriteAsJsonAsync(new { status = "ok" })));

// 2. Режим обслуговування (блокує всі інші запити до входу в основну логіку)
app.UseMiddleware<MaintenanceMiddleware>();

// 3. HTTP-логування (стоїть вище UseExceptionHandler, щоб фіксувати реальні коди статусів, як-от 404/500)
app.UseHttpLogging();

// 4. Глобальна обробка винятків (перехоплює помилки з усіх наступних компонентів конвеєра)
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// 5. Тайм-аути запитів (обмежує час виконання дій контролерів після перенаправлення на HTTPS)
app.UseRequestTimeouts();

// 6. Стиснення відповідей (стискає вихідний потік даних перед відправкою клієнту)
app.UseResponseCompression();

// 7. Маршрутизація на контролери (кінцева обробка бізнес-запитів API)
app.MapControllers();

app.Run();
