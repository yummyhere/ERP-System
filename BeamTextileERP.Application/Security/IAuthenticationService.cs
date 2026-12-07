using BeamTextileERP.Domain.Security;

namespace BeamTextileERP.Application.Security;

public interface IAuthenticationService
{
    Task<User?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default);
}
