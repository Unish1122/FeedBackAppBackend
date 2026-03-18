using System.Net;
using System.Text.Json;
using FeedBackApp.DTOs;
using Microsoft.AspNetCore.Connections;

namespace FeedBackApp.Middleware
{
    /// <summary>
    /// Last-resort safety net for any exception that slips past controller try/catch blocks.
    /// All known business logic exceptions (NotFoundException, BadRequestException, etc.)
    /// are now handled directly in each controller — this middleware catches only truly
    /// unexpected exceptions (infrastructure failures, bugs, etc.).
    /// </summary>
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // Client disconnected — not an error
                _logger.LogDebug("Request cancelled by client: {Path}", context.Request.Path);
            }
            catch (ConnectionResetException)
            {
                // Connection reset by peer — not an error
                _logger.LogDebug("Connection reset by client: {Path}", context.Request.Path);
            }
            catch (Exception ex) when (IsHostAbortedException(ex))
            {
                // Graceful host shutdown — do NOT rethrow
                _logger.LogDebug("Host shutting down, request aborted: {Path}", context.Request.Path);
            }
            catch (Exception ex)
            {
                // Truly unexpected — log as critical and return 500
                _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
                await WriteErrorResponseAsync(context, ex);
            }
        }

        private static bool IsHostAbortedException(Exception ex)
        {
            var type = ex.GetType();
            return type.FullName == "Microsoft.AspNetCore.Hosting.HostAbortedException"
                || (ex.InnerException != null && IsHostAbortedException(ex.InnerException));
        }

        private static async Task WriteErrorResponseAsync(HttpContext context, Exception exception)
        {
            if (context.Response.HasStarted)
                return;

            context.Response.StatusCode  = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";

            var errorResponse = new ApiErrorResponse
            {
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Message    = "An unexpected error occurred.",
                Details    = "Please contact support if the problem persists.",
                Timestamp  = DateTime.UtcNow
            };

            var json = JsonSerializer.Serialize(errorResponse,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

            try
            {
                await context.Response.WriteAsync(json);
            }
            catch (Exception writeEx)
            {
                var logger = context.RequestServices.GetService<ILogger<GlobalExceptionMiddleware>>();
                logger?.LogDebug(writeEx, "Failed to write error response (client likely disconnected)");
            }
        }
    }
}
