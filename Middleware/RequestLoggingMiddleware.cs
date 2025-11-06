using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace SampleApi.Middleware;

public sealed class RequestLoggingMiddleware
{
 private readonly RequestDelegate _next;
 private readonly ILogger<RequestLoggingMiddleware> _logger;

 public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
 {
 _next = next;
 _logger = logger;
 }

 public async Task InvokeAsync(HttpContext context)
 {
 // Capture request details
 var method = context.Request.Method;
 var path = context.Request.Path + context.Request.QueryString;

 // Invoke next middleware
 await _next(context);

 // After the rest of the pipeline has executed, capture the response status
 var statusCode = context.Response.StatusCode;

 _logger.LogInformation("HTTP {Method} {Path} responded {StatusCode}", method, path, statusCode);
 }
}
