namespace PantauLead.Application.Common.Interfaces;

public record AdminAccount(Guid Id, string Email, string Password, string FullName, string[] Permissions);

public interface IAdminCredentials
{
    AdminAccount? GetAdmin();
}