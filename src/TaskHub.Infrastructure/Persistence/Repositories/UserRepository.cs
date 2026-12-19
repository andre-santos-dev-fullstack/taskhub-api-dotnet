using Microsoft.EntityFrameworkCore;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Domain.Users;

namespace TaskHub.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(TaskHubDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

    public void Add(User user) => dbContext.Users.Add(user);
}
