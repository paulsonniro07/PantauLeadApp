namespace PantauLead.Application.Common.Interfaces;

public interface IIdentityService
{
    string GenerateToken(string userId, string email, string fullName, string role, string[] permissions);
}

public record LoginResult(string Token, UserInfo User);

public record UserInfo(Guid Id, string Email, string FullName, string Role, string[] Permissions);