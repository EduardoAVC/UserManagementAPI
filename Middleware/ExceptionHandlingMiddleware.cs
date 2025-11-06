using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace SampleApi.Middleware;

public sealed class ExceptionHandlingMiddleware
{
 private readonly RequestDelegate _next;
 private readonly ILogger<ExceptionHandlingMiddleware> _logger;

 public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
 // Preserve cancellation semantics
 throw;
 }
 catch (Exception ex)
 {
 _logger.LogError(ex, "Unhandled exception caught by middleware");

 if (!context.Response.HasStarted)
 {
 context.Response.Clear();
 context.Response.StatusCode = StatusCodes.Status500InternalServerError;
 context.Response.ContentType = "application/json; charset=utf-8";

 var payload = new { error = "Internal server error." };
 var json = System.Text.Json.JsonSerializer.Serialize(payload);
 await context.Response.WriteAsync(json);
 }
 else
 {
 // If the response has already started, we can't modify it. Just rethrow to let host handle it.
 throw;
 }
 }
 }
}
