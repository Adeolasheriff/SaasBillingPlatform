using System.Text.Json;
using SaasBillingPlatform.Application.Interfaces;
using SaasBillingPlatform.Core.Features.Auth.Entities;
using SaasBillingPlatform.Infrastructure.Persistence;

namespace SaasBillingPlatform.Infrastructure.Features.Auth;

public class AuditService : IAuditService
{
    private readonly AppDbContext _context;

    public AuditService(AppDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(Guid? userId, string action, string entityName,
        object? oldValues = null, object? newValues = null)
    {
        var log = new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues),
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}