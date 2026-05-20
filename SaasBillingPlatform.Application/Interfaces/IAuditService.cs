namespace SaasBillingPlatform.Application.Interfaces;

public interface IAuditService
{
    Task LogAsync(Guid? userId, string action, string entityName,
                  object? oldValues = null, object? newValues = null);
}