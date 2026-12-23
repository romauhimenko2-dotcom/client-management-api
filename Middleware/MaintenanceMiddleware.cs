using Microsoft.AspNetCore.Mvc;

namespace ProductManagement.API.Middleware;

public class MaintenanceMiddleware(RequestDelegate next, IConfiguration config)
{
    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetailsService)
    {
        if (config.GetValue<bool>("Maintenance:Enabled"))
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.Headers.RetryAfter = "60";

            await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "Service Unavailable",
                    Detail = "The service is currently under maintenance. Please try again later."
                }
            });

            return; // Коротке замикання: далі запит не йде
        }

        await next(context);
    }
}
