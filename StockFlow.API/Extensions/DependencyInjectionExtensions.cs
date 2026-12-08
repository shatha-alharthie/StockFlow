using StockFlow.BLL.Security;
using StockFlow.BLL.Services;
using StockFlow.DAL;
using StockFlow.DAL.Repositories;

namespace StockFlow.API.Extensions;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddStockFlowDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("StockFlow");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Configure ConnectionStrings:StockFlow.");
        var saltKey = ConfigurationSecrets.ReadSecret(configuration, "Security:PasswordSaltKey");
        var signingKey = ConfigurationSecrets.ReadSecret(configuration, "Jwt:SigningKey");
        if (signingKey.SequenceEqual(saltKey))
            throw new InvalidOperationException("Signing and password salt keys must differ.");
        services.AddSingleton(new PasswordCodec(saltKey));
        services.AddSingleton(new SqlExecutor(connectionString));
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<InventoryService>();
        services.AddScoped<IReservationsRepository, ReservationsRepository>();
        services.AddScoped<ReservationsService>();
        services.AddScoped<ITransfersRepository, TransfersRepository>();
        services.AddScoped<TransfersService>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<CatalogService>();
        services.AddScoped<IUsersRepository, UsersRepository>();
        services.AddScoped<UsersService>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<AuthService>();
        return services;
    }
}
