using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SampleApi.Middleware;

public sealed class TokenValidationMiddleware
{
 private readonly RequestDelegate _next;
 private readonly ILogger<TokenValidationMiddleware> _logger;

 public TokenValidationMiddleware(RequestDelegate next, ILogger<TokenValidationMiddleware> logger)
 {
 _next = next;
 _logger = logger;
 }

 public async Task InvokeAsync(HttpContext context)
 {
 // Allow the health and openapi endpoints through without token validation
 var path = context.Request.Path.Value ?? string.Empty;
 if (path.StartsWith("/health") || path.StartsWith("/openapi") || path == "/")
 {
 await _next(context);
 return;
 }

 // Read Authorization header
 if (!context.Request.Headers.TryGetValue("Authorization", out var authValues))
 {
 await Unauthorized(context, "Missing Authorization header");
 return;
 }

 var authHeader = authValues.FirstOrDefault();
 if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer "))
 {
 await Unauthorized(context, "Invalid Authorization header");
 return;
 }

 var token = authHeader.Substring("Bearer ".Length).Trim();

 // Get allowed tokens from configuration (comma separated) or fall back to a default single token
 var config = context.RequestServices.GetService(typeof(IConfiguration)) as IConfiguration;
 var allowed = config?.GetValue<string>("AllowedTokens") ?? string.Empty;
 var allowedTokens = allowed.Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries);

 // If no tokens are configured, use a default development token
 if (allowedTokens.Length ==0)
 {
 allowedTokens = new[] { "dev-token" };
 }

 if (!allowedTokens.Contains(token))
 {
 _logger.LogWarning("Unauthorized request to {Path} with token {Token}", context.Request.Path, token);
 await Unauthorized(context, "Invalid token");
 return;
 }

 // Token is valid - continue pipeline
 await _next(context);
 }

 private static Task Unauthorized(HttpContext context, string message)
 {
 context.Response.StatusCode = StatusCodes.Status401Unauthorized;
 context.Response.ContentType = "application/json; charset=utf-8";
 var payload = System.Text.Json.JsonSerializer.Serialize(new { error = "Unauthorized", detail = message });
 return context.Response.WriteAsync(payload);
 }
}
