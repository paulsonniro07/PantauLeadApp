using MediatR;
using PantauLead.Application.Common.Interfaces;

namespace PantauLead.Application.Features.Auth.Commands;

public record LoginCommand(string Email, string Password) : IRequest<LoginResult>;

public class LoginHandler : IRequestHandler<LoginCommand, LoginResult>
{
    private readonly IIdentityService _identityService;
    private readonly IAdminCredentials _adminCredentials;

    public LoginHandler(IIdentityService identityService, IAdminCredentials adminCredentials)
    {
        _identityService = identityService;
        _adminCredentials = adminCredentials;
    }

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken ct)
    {
        var admin = _adminCredentials.GetAdmin();
        if (admin == null)
            throw new UnauthorizedAccessException("No admin account configured");

        if (!string.Equals(request.Email, admin.Email, StringComparison.OrdinalIgnoreCase)
            || request.Password != admin.Password)
            throw new UnauthorizedAccessException("Invalid email or password");

        var token = _identityService.GenerateToken(
            admin.Id.ToString(),
            admin.Email,
            admin.FullName,
            "Admin",
            admin.Permissions);

        return await Task.FromResult(new LoginResult(
            token,
            new UserInfo(admin.Id, admin.Email, admin.FullName, "Admin", admin.Permissions)));
    }
}