using System.Net;
using System.Text.Json;

namespace PMO.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        
        var response = new ErrorResponse
        {
            TraceId = context.TraceIdentifier,
            Timestamp = DateTime.UtcNow
        };

        switch (exception)
        {
            case ValidationException validationEx:
                response.Status = (int)HttpStatusCode.BadRequest;
                response.Title = "Validation error";
                response.Errors = validationEx.Errors;
                break;
            
            case NotFoundException notFoundEx:
                response.Status = (int)HttpStatusCode.NotFound;
                response.Title = "Resource not found";
                response.Detail = notFoundEx.Message;
                break;
            
            case UnauthorizedException:
                response.Status = (int)HttpStatusCode.Unauthorized;
                response.Title = "Unauthorized";
                response.Detail = "You are not authorized to perform this action";
                break;
            
            case ConflictException conflictEx:
                response.Status = (int)HttpStatusCode.Conflict;
                response.Title = "Conflict";
                response.Detail = conflictEx.Message;
                break;
            
            default:
                response.Status = (int)HttpStatusCode.InternalServerError;
                response.Title = "An error occurred";
                response.Detail = _environment.IsDevelopment() 
                    ? exception.ToString() 
                    : "An error occurred while processing your request";
                break;
        }

        context.Response.StatusCode = response.Status;

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, jsonOptions));
    }
}

public class ErrorResponse
{
    public int Status { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string TraceId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}

// Custom exceptions
public class ValidationException : Exception
{
    public Dictionary<string, string[]> Errors { get; }
    
    public ValidationException(Dictionary<string, string[]> errors) : base("Validation failed")
    {
        Errors = errors;
    }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

public class UnauthorizedException : Exception
{
    public UnauthorizedException() : base("Unauthorized") { }
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}