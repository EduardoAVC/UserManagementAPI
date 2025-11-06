using SampleApi.Repositories;
using SampleApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddControllers();
builder.Services.AddOpenApi();                  // OpenAPI document (JSON)
builder.Services.AddProblemDetails();           // RFC 7807 error responses
builder.Services.AddHealthChecks();             // Basic health endpoint
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>(); // In-memory user store

const string DevCorsPolicy = "DevCorsPolicy";
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCorsPolicy, policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

// Pipeline
// Error-handling middleware should be first so it can catch exceptions from subsequent middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Authentication middleware should run early (after error handling) to block unauthorized requests
app.UseMiddleware<TokenValidationMiddleware>(); // Validate tokens

// Logging middleware should run after authentication so it records authenticated request attempts and responses
app.UseMiddleware<RequestLoggingMiddleware>(); // Log incoming requests and responses

// Redirect to HTTPS (placed after logging to preserve the required ordering)
app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                           // /openapi/v1.json
    app.UseCors(DevCorsPolicy);                 // Wide-open CORS for local dev
}

app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Lightweight root probe
app.MapGet("/", (IHostEnvironment env) =>
    Results.Ok(new { status = "running", environment = env.EnvironmentName }));

app.Run();
