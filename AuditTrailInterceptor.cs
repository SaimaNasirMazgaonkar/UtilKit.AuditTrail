using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace UtilKit.AuditTrail;

public class AuditTrailInterceptor : SaveChangesInterceptor
{
  private readonly AuditTrailOptions _options;
  private readonly IAuditContextProvider _auditContext;
  private List<AuditChange> _pendingChanges = new();

  public AuditTrailInterceptor(AuditTrailOptions options, IAuditContextProvider auditContext)
  {
    _options = options;
    _auditContext = auditContext;
  }

  public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
      DbContextEventData eventData,
      InterceptionResult<int> result,
      CancellationToken cancellationToken = default)
  {
    if (eventData.Context != null)
      _pendingChanges = CaptureChanges(eventData.Context);

    return base.SavingChangesAsync(eventData, result, cancellationToken);
  }

  public override async ValueTask<int> SavedChangesAsync(
      SaveChangesCompletedEventData eventData,
      int result,
      CancellationToken cancellationToken = default)
  {
    if (eventData.Context != null && _pendingChanges.Count > 0)
      await SaveAuditRecords(eventData.Context, cancellationToken);

    return await base.SavedChangesAsync(eventData, result, cancellationToken);
  }

  private List<AuditChange> CaptureChanges(DbContext context)
  {
    context.ChangeTracker.DetectChanges();
    var changes = new List<AuditChange>();

    foreach (var entry in context.ChangeTracker.Entries())
    {
      var entityType = entry.Entity.GetType();
      var tableName = entry.Metadata.GetTableName() ?? entityType.Name;

      // Skip audit trail table itself and configured tables
      if (entityType == typeof(AuditTrailEntry))
        continue;

      if (_options.SkippedTables.Contains(entityType.Name) || _options.SkippedTables.Contains(tableName))
        continue;

      if (entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
        continue;

      var auditChange = new AuditChange
      {
        Entry = entry,
        TableName = tableName
      };

      foreach (var property in entry.Properties)
      {
        var propertyName = property.Metadata.Name;

        if (property.Metadata.IsPrimaryKey())
        {
          auditChange.PrimaryKey = property.CurrentValue?.ToString() ?? "";
          continue;
        }

        if (_options.SkippedColumns.Contains(propertyName))
          continue;

        var isSensitive = _options.SensitiveColumns.Contains(propertyName);

        switch (entry.State)
        {
          case EntityState.Added:
            auditChange.Records.Add(new AuditTrailEntry
            {
              TableName = tableName,
              Action = "Insert",
              ColumnName = propertyName,
              NewValue = isSensitive ? "[REDACTED]" : property.CurrentValue?.ToString(),
              ChangedBy = _auditContext.UserId,
              IpAddress = _auditContext.IpAddress
            });
            break;

          case EntityState.Deleted:
            auditChange.Records.Add(new AuditTrailEntry
            {
              TableName = tableName,
              Action = "Delete",
              ColumnName = propertyName,
              OldValue = isSensitive ? "[REDACTED]" : property.OriginalValue?.ToString(),
              ChangedBy = _auditContext.UserId,
              IpAddress = _auditContext.IpAddress
            });
            break;

          case EntityState.Modified:
            if (property.IsModified && property.OriginalValue?.ToString() != property.CurrentValue?.ToString())
            {
              auditChange.Records.Add(new AuditTrailEntry
              {
                TableName = tableName,
                Action = "Update",
                ColumnName = propertyName,
                OldValue = isSensitive ? "[REDACTED]" : property.OriginalValue?.ToString(),
                NewValue = isSensitive ? "[REDACTED]" : property.CurrentValue?.ToString(),
                ChangedBy = _auditContext.UserId,
                IpAddress = _auditContext.IpAddress
              });
            }
            break;
        }
      }

      if (auditChange.Records.Count > 0)
        changes.Add(auditChange);
    }

    return changes;
  }

  private async Task SaveAuditRecords(DbContext context, CancellationToken cancellationToken)
  {
    foreach (var change in _pendingChanges)
    {
      // For inserts, primary key is available only after save
      if (string.IsNullOrEmpty(change.PrimaryKey))
      {
        var pk = change.Entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
        change.PrimaryKey = pk?.CurrentValue?.ToString() ?? "";
      }

      foreach (var record in change.Records)
      {
        record.PrimaryKey = change.PrimaryKey;
      }

      context.Set<AuditTrailEntry>().AddRange(change.Records);
    }

    _pendingChanges.Clear();
    await context.SaveChangesAsync(cancellationToken);
  }
}
