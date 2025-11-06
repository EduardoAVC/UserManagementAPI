using SampleApi.Models;

namespace SampleApi.Repositories;

public interface IUserRepository
{
    Task<IReadOnlyList<User>> GetAllAsync(int page, int pageSize, string? search, CancellationToken ct);
    Task<int> GetCountAsync(string? search, CancellationToken ct);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct);
    Task CreateAsync(User user, CancellationToken ct);
    Task<bool> UpdateAsync(User user, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
