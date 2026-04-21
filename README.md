# UtilKit.AuditTrail

Automatic EF Core change tracking via interceptor. Logs every Insert, Update, Delete with OldValue, NewValue, ChangedBy, IP address. Same transaction as your data changes. One line setup.

## Install

```bash
dotnet add package UtilKit.AuditTrail
```

> **Note:** Requires .NET 6 or later (EF Core 6+).

## Quick Start

### 1. Register services

```csharp
// Program.cs
builder.Services.AddUtilKitAuditTrail(options =>
{
    options.UseDefaults();
});
```

### 2. Add interceptor to your DbContext

```csharp
builder.Services.AddDbContext<MyAppDbContext>((serviceProvider, options) =>
{
    options.UseNpgsql(connectionString)
           .AddInterceptors(serviceProvider.GetRequiredService<AuditTrailInterceptor>());
});
```

### 3. Add AuditTrailEntries DbSet to your DbContext

```csharp
public class MyAppDbContext : DbContext
{
    public DbSet<Product> Products { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<AuditTrailEntry> AuditTrailEntries { get; set; } // Add this
}
```

### 4. Add middleware (after authentication)

```csharp
app.UseAuthentication();
app.UseUtilKitAuditTrail(); // Captures UserId and IP
app.UseAuthorization();
```

### 5. Run migration

```bash
dotnet ef migrations add AddAuditTrail
dotnet ef database update
```

That's it. Every `SaveChangesAsync()` now automatically tracks changes.

## What Gets Tracked

When you do:
```csharp
var user = await _context.Users.FindAsync(userId);
user.FullName = "New Name";
user.Email = "new@email.com";
await _context.SaveChangesAsync();
```

The `AuditTrailEntries` table gets:

| TableName | PrimaryKey | Action | ColumnName | OldValue | NewValue | ChangedBy | ChangedAt | IpAddress |
|---|---|---|---|---|---|---|---|---|
| Users | abc-123 | Update | FullName | Old Name | New Name | user-456 | 2026-04-21 | 192.168.1.1 |
| Users | abc-123 | Update | Email | old@email.com | new@email.com | user-456 | 2026-04-21 | 192.168.1.1 |

## Configuration

### UseDefaults()

```csharp
options.UseDefaults();
```

This sets:
- Skips table: `AuditTrailEntries` (don't audit the audit table)
- Skips column: `CreatedAt`
- Marks sensitive: `PasswordHash`, `Password`, `Secret`, `Token`

### Skip Tables

Tables that should NOT be audited:

```csharp
options.SkipTable("RefreshTokens", "Logs", "TempData");
```

Use this for:
- High-volume tables (logs, tokens)
- Temporary/cache tables
- Tables with no business value for auditing

### Skip Columns

Columns that should NOT be audited:

```csharp
options.SkipColumn("LastLoginAt", "FailedLoginAttempts", "LockoutEnd", "CreatedAt");
```

Use this for:
- Auto-updated timestamps
- Counters that change frequently
- Columns with no audit value

### Mark Sensitive Columns

Columns where values should be recorded as `[REDACTED]`:

```csharp
options.MarkSensitive("PasswordHash", "SocialSecurityNumber", "CreditCardNumber");
```

The change IS tracked (you know it changed), but the actual values are hidden:

| ColumnName | OldValue | NewValue |
|---|---|---|
| PasswordHash | [REDACTED] | [REDACTED] |
| FullName | John | Jane |

### Custom User ID Claim

By default, reads `sub` claim from JWT. Change it:

```csharp
options.UserIdClaimType = "user_id";
```

### Full Configuration Example

```csharp
builder.Services.AddUtilKitAuditTrail(options =>
{
    options.UseDefaults();

    // Skip high-volume tables
    options.SkipTable("RefreshTokens", "EmailVerificationTokens", "PasswordResetTokens");

    // Skip auto-updated columns
    options.SkipColumn("LastLoginAt", "FailedLoginAttempts", "LockoutEnd", "UpdatedAt");

    // Redact sensitive data
    options.MarkSensitive("PasswordHash", "ApiKey", "SecretKey");

    // Custom claim type for user ID
    options.UserIdClaimType = "sub";
});
```

## How It Works

```
1. Your code calls SaveChangesAsync()
       ↓
2. Interceptor captures all changes (SavingChangesAsync)
   - Reads EF Core ChangeTracker
   - Skips configured tables and columns
   - Redacts sensitive columns
   - Records: TableName, PrimaryKey, ColumnName, OldValue, NewValue
       ↓
3. EF Core saves your actual data
       ↓
4. Interceptor saves audit records (SavedChangesAsync)
   - Gets auto-generated primary keys (for inserts)
   - Saves all audit records
       ↓
5. Transaction commits (both data + audit together)
```

If anything fails → **entire transaction rolls back** — both your data change AND the audit record. No orphan records.

## AuditTrailEntry Schema

| Column | Type | Description |
|---|---|---|
| Id | long | Auto-increment primary key |
| TableName | string(100) | Name of the table that changed |
| PrimaryKey | string(100) | Primary key of the changed record |
| Action | string(20) | Insert, Update, or Delete |
| ColumnName | string(100) | Name of the column that changed |
| OldValue | string? | Previous value (null for inserts) |
| NewValue | string? | New value (null for deletes) |
| ChangedBy | string? | User ID from JWT (null if anonymous) |
| ChangedAt | DateTime | UTC timestamp of the change |
| IpAddress | string(50) | Client IP address |

## Querying Audit Trail

```csharp
// Get all changes for a specific record
var history = await _context.AuditTrailEntries
    .Where(a => a.TableName == "Users" && a.PrimaryKey == userId.ToString())
    .OrderByDescending(a => a.ChangedAt)
    .ToListAsync();

// Get all changes by a specific user
var userChanges = await _context.AuditTrailEntries
    .Where(a => a.ChangedBy == adminUserId)
    .ToListAsync();

// Get all changes in a date range
var recentChanges = await _context.AuditTrailEntries
    .Where(a => a.ChangedAt >= startDate && a.ChangedAt <= endDate)
    .ToListAsync();

// Get all deletes
var deletes = await _context.AuditTrailEntries
    .Where(a => a.Action == "Delete")
    .ToListAsync();
```

## Important Notes

- **Transaction safety:** Audit records are saved in the same transaction as your data. If save fails, audit is also rolled back.
- **Performance:** Adds minimal overhead — only reads ChangeTracker entries that are already tracked by EF Core.
- **No database dependency:** Works with PostgreSQL, SQL Server, MySQL, SQLite — any EF Core provider.
- **ChangedBy is string:** Supports both Guid and int user IDs.

## Disclaimer

This package is provided **"as is"** without warranty of any kind. The author(s) are not responsible for any damages, data loss, security breaches, or issues arising from the use of this package. It is the consumer's responsibility to:

- Test thoroughly in their environment before production use
- Configure appropriate table and column skip lists
- Mark sensitive columns to prevent logging confidential data
- Implement data retention policies for audit records
- Comply with data protection regulations (GDPR, HIPAA, etc.)

Use at your own risk.

## License

MIT
