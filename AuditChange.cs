using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace UtilKit.AuditTrail;

internal class AuditChange
{
  public EntityEntry Entry { get; set; } = null!;
  public string TableName { get; set; } = string.Empty;
  public string PrimaryKey { get; set; } = string.Empty;
  public List<AuditTrailEntry> Records { get; set; } = new();
}
