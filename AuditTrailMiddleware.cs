using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace UtilKit.AuditTrail;

public class AuditTrailMiddleware
{
  private readonly RequestDelegate _next;
  private readonly string _userIdClaimType;

  public AuditTrailMiddleware(RequestDelegate next, AuditTrailOptions options)
  {
    _next = next;
    _userIdClaimType = options.UserIdClaimType;
  }

  public async Task InvokeAsync(HttpContext context, IAuditContextProvider auditContext)
  {
    if (context.User.Identity?.IsAuthenticated == true)
    {
      auditContext.UserId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? context.User.FindFirst(_userIdClaimType)?.Value;
    }

    auditContext.IpAddress = context.Connection.RemoteIpAddress?.ToString();

    await _next(context);
  }
}
