using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SampleApi.Models;
using SampleApi.Repositories;

namespace SampleApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class UsersController(IUserRepository repo, ILogger<UsersController> logger) : ControllerBase
{
    // GET: /api/users
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<User>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, CancellationToken ct = default)
    {
        try
        {
            // Enforce bounds
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var total = await repo.GetCountAsync(search, ct);
            var users = await repo.GetAllAsync(page, pageSize, search, ct);

            // Add pagination headers
            Response.Headers["X-Total-Count"] = total.ToString();
            Response.Headers["X-Page"] = page.ToString();
            Response.Headers["X-Page-Size"] = pageSize.ToString();
            Response.Headers["X-Total-Pages"] = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)).ToString();

            return Ok(users);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Preserve cancellation semantics
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in GetAll");
            return StatusCode(500, new ProblemDetails { Title = "An unexpected error occurred.", Status = 500 });
        }
    }

    // GET: /api/users/{id}
    [HttpGet("{id:guid}", Name = "GetUserById")]
    public async Task<ActionResult<User>> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            var user = await repo.GetByIdAsync(id, ct);
            return user is null ? NotFound() : Ok(user);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in GetById for id={UserId}", id);
            return StatusCode(500, new ProblemDetails { Title = "An unexpected error occurred.", Status = 500 });
        }
    }

    // POST: /api/users
    [HttpPost]
    public async Task<ActionResult<User>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        try
        {
            // Basic model validation
            if (request is null) return BadRequest();
            // Trim inputs
            request.FullName = request.FullName?.Trim() ?? string.Empty;
            request.Email = request.Email?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email) || !ModelState.IsValid)
            {
                return ValidationProblem();
            }

            // Normalize email
            var normalizedEmail = request.Email.ToLowerInvariant();

            // Uniqueness check
            var existingByEmail = await repo.GetByEmailAsync(normalizedEmail, ct);
            if (existingByEmail is not null)
            {
                return Conflict(new ProblemDetails { Title = "Email already in use", Detail = "A user with that email already exists." });
            }

            var user = new User
            {
                Id = Guid.NewGuid(),
                FullName = request.FullName,
                Email = normalizedEmail,
                CreatedUtc = DateTimeOffset.UtcNow
            };

            await repo.CreateAsync(user, ct);
            return CreatedAtRoute("GetUserById", new { id = user.Id }, user);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in Create");
            return StatusCode(500, new ProblemDetails { Title = "An unexpected error occurred.", Status = 500 });
        }
    }

    // PUT: /api/users/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        try
        {
            if (request is null) return BadRequest();
            request.FullName = request.FullName?.Trim() ?? string.Empty;
            request.Email = request.Email?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email) || !ModelState.IsValid)
            {
                return ValidationProblem();
            }

            var existing = await repo.GetByIdAsync(id, ct);
            if (existing is null) return NotFound();

            var normalizedEmail = request.Email.ToLowerInvariant();
            // If the email changed, ensure it's not taken by another user
            if (!string.Equals(existing.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
            {
                var byEmail = await repo.GetByEmailAsync(normalizedEmail, ct);
                if (byEmail is not null && byEmail.Id != id)
                {
                    return Conflict(new ProblemDetails { Title = "Email already in use", Detail = "A user with that email already exists." });
                }
            }

            existing.FullName = request.FullName;
            existing.Email = normalizedEmail;
            existing.UpdatedUtc = DateTimeOffset.UtcNow;

            var updated = await repo.UpdateAsync(existing, ct);
            return updated ? NoContent() : NotFound();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in Update for id={UserId}", id);
            return StatusCode(500, new ProblemDetails { Title = "An unexpected error occurred.", Status = 500 });
        }
    }

    // DELETE: /api/users/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try
        {
            var removed = await repo.DeleteAsync(id, ct);
            return removed ? NoContent() : NotFound();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in Delete for id={UserId}", id);
            return StatusCode(500, new ProblemDetails { Title = "An unexpected error occurred.", Status = 500 });
        }
    }
}