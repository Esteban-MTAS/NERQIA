namespace NERQIA.Application.Insurance;

public interface IInsuranceService
{
    Task<IReadOnlyCollection<ArsProviderSummary>> GetProvidersAsync(bool includeInactive, CancellationToken cancellationToken = default);

    Task<InsuranceResult<ArsProviderSummary>> CreateProviderAsync(SaveArsProviderRequest request, CancellationToken cancellationToken = default);

    Task<InsuranceResult<ArsProviderSummary>> UpdateProviderAsync(Guid providerId, SaveArsProviderRequest request, CancellationToken cancellationToken = default);

    Task<InsuranceResult<ArsProviderSummary>> SetProviderActiveAsync(Guid providerId, bool isActive, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ArsPlanSummary>> GetPlansAsync(bool includeInactive, CancellationToken cancellationToken = default);

    Task<InsuranceResult<ArsPlanSummary>> CreatePlanAsync(SaveArsPlanRequest request, CancellationToken cancellationToken = default);

    Task<InsuranceResult<ArsPlanSummary>> UpdatePlanAsync(Guid planId, SaveArsPlanRequest request, CancellationToken cancellationToken = default);

    Task<InsuranceResult<ArsPlanSummary>> SetPlanActiveAsync(Guid planId, bool isActive, CancellationToken cancellationToken = default);

    Task<PatientInsuranceSummary?> GetPatientInsuranceAsync(string patientUserId, CancellationToken cancellationToken = default);

    Task<InsuranceResult<PatientInsuranceSummary>> SavePatientInsuranceAsync(string patientUserId, SavePatientInsuranceRequest request, CancellationToken cancellationToken = default);
}
