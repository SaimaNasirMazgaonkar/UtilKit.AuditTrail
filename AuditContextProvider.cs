namespace UtilKit.AuditTrail;

public interface IAuditContextProvider
{
  string? UserId { get; set; }
  string? IpAddress { get; set; }
}

public class AuditContextProvider : IAuditContextProvider
{
  public string? UserId { get; set; }
  public string? IpAddress { get; set; }
}
