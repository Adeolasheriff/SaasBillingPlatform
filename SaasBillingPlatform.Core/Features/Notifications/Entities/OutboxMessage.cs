using SaasBillingPlatform.Core.Common;
using SaasBillingPlatform.Core.Common.Enums;

namespace SaasBillingPlatform.Core.Features.Notifications.Entities;

public class OutboxMessage : BaseEntity
{
    public string Type { get; set; } = string.Empty;        // "Email" | "SMS"
    public string Payload { get; set; } = string.Empty;     // JSON of request
    public string IdempotencyKey { get; set; } = string.Empty;
    public OutboxStatus Status { get; set; } = OutboxStatus.Pending;
    public int RetryCount { get; set; } = 0;
    public int MaxRetries { get; set; } = 3;
    public DateTime? NextRetryAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ProcessedByProvider { get; set; }
}