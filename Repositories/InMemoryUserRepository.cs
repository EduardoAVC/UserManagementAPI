using System.Collections.Concurrent;
using SampleApi.Models;

namespace SampleApi.Repositories;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<Guid, User> _store = new();

    public InMemoryUserRepository()
    {
        // Seed a couple users for convenience
        var u1 = new User { Id = Guid.NewGuid(), FullName = "Ada Lovelace", Email = "ada@example.com", CreatedUtc = DateTimeOffset.UtcNow };
        var u2 = new User { Id = Guid.NewGuid(), FullName = "Alan Turing",  Email = "alan@example.com", CreatedUtc = DateTimeOffset.UtcNow };
        _store.TryAdd(u1.Id, u1);
        _store.TryAdd(u2.Id, u2);
    }

    public Task<IReadOnlyList<User>> GetAllAsync(int page, int pageSize, string? search, CancellationToken ct)
    {
        // Defensive bounds
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize,1,100);

        IEnumerable<User> query = _store.Values;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(u => u.FullName.Contains(s, StringComparison.OrdinalIgnoreCase) || u.Email.Contains(s, StringComparison.OrdinalIgnoreCase));
        }

        // Order once, then paginate
        var paged = query.OrderBy(u => u.FullName)
            .Skip((page -1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult<IReadOnlyList<User>>(paged);
    }

    public Task<int> GetCountAsync(string? search, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(search)) return Task.FromResult(_store.Count);
        var s = search.Trim();
        var count = _store.Values.Count(u => u.FullName.Contains(s, StringComparison.OrdinalIgnoreCase) || u.Email.Contains(s, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(count);
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct)
        => Task.FromResult(_store.TryGetValue(id, out var user) ? user : null);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct)
    {
        // Simple case-insensitive search
        var match = _store.Values.FirstOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(match);
    }

    public Task CreateAsync(User user, CancellationToken ct)
    {
        _store[user.Id] = user;
        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(User user, CancellationToken ct)
    {
        if (_store.TryGetValue(user.Id, out var current))
        {
            return Task.FromResult(_store.TryUpdate(user.Id, user, current));
        }

        return Task.FromResult(false);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct)
        => Task.FromResult(_store.TryRemove(id, out _));
}
