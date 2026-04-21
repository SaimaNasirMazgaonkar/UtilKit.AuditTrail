using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace UtilKit.AuditTrail;

public static class ServiceCollectionExtensions
{
  public static IServiceCollection AddUtilKitAuditTrail(this IServiceCollection services, Action<AuditTrailOptions>? configure = null)
  {
    var options = new AuditTrailOptions();
    configure?.Invoke(options);

    services.AddSingleton(options);
    services.AddScoped<IAuditContextProvider, AuditContextProvider>();
    services.AddScoped<AuditTrailInterceptor>();

    return services;
  }

  public static IApplicationBuilder UseUtilKitAuditTrail(this IApplicationBuilder app)
  {
    return app.UseMiddleware<AuditTrailMiddleware>();
  }
}
