namespace SaasBillingPlatform.Application.Interfaces;
public interface IProviderHealthTracker
{
    Task RecordSuccessAsync(string providerName);
    Task RecordFailureAsync(string providerName);
    Task<double> GetHealthScoreAsync(string providerName);
    Task<bool> IsCircuitOpenAsync(string providerName);
    Task OpenCircuitAsync(string providerName);
    Task CloseCircuitAsync(string providerName);
}