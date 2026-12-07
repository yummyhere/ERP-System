using BeamTextileERP.Application.Security;
using BeamTextileERP.Domain.Security;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Infrastructure.Security;

public sealed class AuthenticationService : IAuthenticationService
{
    private readonly BeamDbContext _db;

    public AuthenticationService(BeamDbContext db) => _db = db;

    public async Task<User?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var user = await _db.Users
            .Include(x => x.Role)
            .SingleOrDefaultAsync(x => x.Username == username.Trim(), cancellationToken);

        if (user is null || !user.IsActive)
        {
            return null;
        }

        return BCrypt.Net.BCrypt.EnhancedVerify(password, user.PasswordHash) ? user : null;
    }
}
