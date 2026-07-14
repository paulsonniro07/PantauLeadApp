using Microsoft.Extensions.Configuration;
using PantauLead.Application.Common.Interfaces;

namespace PantauLead.Infrastructure.Identity;

public class AdminCredentialsService : IAdminCredentials
{
    private readonly AdminAccount? _admin;

    public AdminCredentialsService(IConfiguration configuration)
    {
        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        var firstName = configuration["BootstrapAdmin:FirstName"] ?? "Admin";
        var lastName = configuration["BootstrapAdmin:LastName"] ?? "User";

        if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(password))
        {
            _admin = new AdminAccount(
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                email,
                password,
                $"{firstName} {lastName}",
                new[] { "dashboard.view", "sources.manage", "campaigns.manage", "leads.view", "reports.view" });
        }
    }

    public AdminAccount? GetAdmin() => _admin;
}