using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PantauLead.Application.Common.Interfaces;
using PantauLead.Infrastructure.Ai;
using PantauLead.Infrastructure.Identity;
using PantauLead.Infrastructure.Persistence;
using PantauLead.Infrastructure.Persistence.Interceptors;
using PantauLead.Infrastructure.Persistence.Repositories;
using PantauLead.Infrastructure.Rag;

namespace PantauLead.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
            options.AddInterceptors(new AuditEntityInterceptor());
        });

        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // Identity
        services.AddScoped<IIdentityService, JwtIdentityService>();
        services.AddSingleton<IAdminCredentials, AdminCredentialsService>();

        // AI Services
        services.AddHttpClient<IEmbeddingService, HuggingFaceEmbeddingService>();
        services.AddHttpClient<IDeepSeekService, DeepSeekChatService>();

        // RAG
        services.AddScoped<IChunkingService, ChunkingService>();
        services.AddScoped<IRagQueryService, RagQueryService>();

        return services;
    }
}
