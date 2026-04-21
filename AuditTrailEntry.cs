using System.ComponentModel.DataAnnotations;

namespace UtilKit.AuditTrail;

public class AuditTrailEntry
{
  [Key]
  public long Id { get; set; }

  [Required]
  [MaxLength(100)]
  public string TableName { get; set; } = string.Empty;

  [Required]
  [MaxLength(100)]
  public string PrimaryKey { get; set; } = string.Empty;

  [Required]
  [MaxLength(20)]
  public string Action { get; set; } = string.Empty;

  [MaxLength(100)]
  public string? ColumnName { get; set; }

  public string? OldValue { get; set; }

  public string? NewValue { get; set; }

  public string? ChangedBy { get; set; }

  public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

  [MaxLength(50)]
  public string? IpAddress { get; set; }
}
