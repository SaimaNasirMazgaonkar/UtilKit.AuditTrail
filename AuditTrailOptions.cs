namespace UtilKit.AuditTrail;

public class AuditTrailOptions
{
  internal HashSet<string> SkippedTables { get; } = new(StringComparer.OrdinalIgnoreCase);
  internal HashSet<string> SkippedColumns { get; } = new(StringComparer.OrdinalIgnoreCase);
  internal HashSet<string> SensitiveColumns { get; } = new(StringComparer.OrdinalIgnoreCase);

  public string UserIdClaimType { get; set; } = "sub";

  public AuditTrailOptions SkipTable(params string[] tableNames)
  {
    foreach (var name in tableNames)
      SkippedTables.Add(name);
    return this;
  }

  public AuditTrailOptions SkipColumn(params string[] columnNames)
  {
    foreach (var name in columnNames)
      SkippedColumns.Add(name);
    return this;
  }

  public AuditTrailOptions MarkSensitive(params string[] columnNames)
  {
    foreach (var name in columnNames)
      SensitiveColumns.Add(name);
    return this;
  }

  public AuditTrailOptions UseDefaults()
  {
    SkipTable("AuditTrailEntries");
    SkipColumn("CreatedAt");
    MarkSensitive("PasswordHash", "Password", "Secret", "Token");
    return this;
  }
}
