using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NERQIA.Application.Insurance;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Infrastructure.Insurance;

public sealed class InsuranceService(
    NerqiaDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider) : IInsuranceService
{
    public async Task<IReadOnlyCollection<ArsProviderSummary>> GetProvidersAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default) =>
        await dbContext.ArsProviders
            .AsNoTracking()
            .Where(provider => includeInactive || provider.IsActive)
            .OrderBy(provider => provider.Name)
            .Select(provider => new ArsProviderSummary(
                provider.Id,
                provider.Name,
                provider.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<InsuranceResult<ArsProviderSummary>> CreateProviderAsync(
        SaveArsProviderRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(request.Name);
        if (await dbContext.ArsProviders.AnyAsync(
            provider => provider.NormalizedName == normalized,
            cancellationToken))
        {
            return InsuranceResult<ArsProviderSummary>.Failure("duplicate");
        }

        var provider = new ArsProvider
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            NormalizedName = normalized,
            IsActive = true,
        };
        dbContext.ArsProviders.Add(provider);
        await dbContext.SaveChangesAsync(cancellationToken);
        return InsuranceResult<ArsProviderSummary>.Success(ToSummary(provider));
    }

    public async Task<InsuranceResult<ArsProviderSummary>> UpdateProviderAsync(
        Guid providerId,
        SaveArsProviderRequest request,
        CancellationToken cancellationToken = default)
    {
        var provider = await dbContext.ArsProviders.SingleOrDefaultAsync(
            item => item.Id == providerId,
            cancellationToken);
        if (provider is null)
        {
            return InsuranceResult<ArsProviderSummary>.Failure("not_found");
        }

        var normalized = Normalize(request.Name);
        if (await dbContext.ArsProviders.AnyAsync(
            item => item.Id != providerId && item.NormalizedName == normalized,
            cancellationToken))
        {
            return InsuranceResult<ArsProviderSummary>.Failure("duplicate");
        }

        provider.Name = request.Name.Trim();
        provider.NormalizedName = normalized;
        await dbContext.SaveChangesAsync(cancellationToken);
        return InsuranceResult<ArsProviderSummary>.Success(ToSummary(provider));
    }

    public async Task<InsuranceResult<ArsProviderSummary>> SetProviderActiveAsync(
        Guid providerId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var provider = await dbContext.ArsProviders.SingleOrDefaultAsync(
            item => item.Id == providerId,
            cancellationToken);
        if (provider is null)
        {
            return InsuranceResult<ArsProviderSummary>.Failure("not_found");
        }

        provider.IsActive = isActive;
        if (!isActive)
        {
            var plans = await dbContext.ArsPlans
                .Where(plan => plan.ArsProviderId == providerId)
                .ToListAsync(cancellationToken);
            foreach (var plan in plans)
            {
                plan.IsActive = false;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return InsuranceResult<ArsProviderSummary>.Success(ToSummary(provider));
    }

    public async Task<IReadOnlyCollection<ArsPlanSummary>> GetPlansAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ArsPlans
            .AsNoTracking()
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(plan =>
                plan.IsActive &&
                plan.ArsProvider.IsActive);
        }

        return await query
            .OrderBy(plan => plan.ArsProvider.Name)
            .ThenBy(plan => plan.Name)
            .Select(plan => new ArsPlanSummary(
                plan.Id,
                plan.ArsProviderId,
                plan.ArsProvider.Name,
                plan.Name,
                plan.CoveragePercentage,
                plan.Copay,
                plan.RequiresAuthorization,
                plan.IsActive,
                plan.CoverageSummary,
                plan.SourceUrl,
                plan.VerifiedAt))
            .ToListAsync(cancellationToken);
    }
    public async Task<InsuranceResult<ArsPlanSummary>> CreatePlanAsync(
        SaveArsPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var provider = await dbContext.ArsProviders.SingleOrDefaultAsync(
            item => item.Id == request.ArsProviderId && item.IsActive,
            cancellationToken);
        if (provider is null)
        {
            return InsuranceResult<ArsPlanSummary>.Failure("provider_not_found");
        }

        var normalized = Normalize(request.Name);
        if (await dbContext.ArsPlans.AnyAsync(
            plan => plan.ArsProviderId == request.ArsProviderId && plan.NormalizedName == normalized,
            cancellationToken))
        {
            return InsuranceResult<ArsPlanSummary>.Failure("duplicate");
        }

        var plan = new ArsPlan
        {
            Id = Guid.NewGuid(),
            ArsProviderId = request.ArsProviderId,
            Name = request.Name.Trim(),
            NormalizedName = normalized,
            CoveragePercentage = request.CoveragePercentage,
            Copay = request.Copay,
            RequiresAuthorization = request.RequiresAuthorization,
            IsActive = true
        };
        dbContext.ArsPlans.Add(plan);
        await dbContext.SaveChangesAsync(cancellationToken);
        return InsuranceResult<ArsPlanSummary>.Success(new ArsPlanSummary(
            plan.Id,
            provider.Id,
            provider.Name,
            plan.Name,
            plan.CoveragePercentage,
            plan.Copay,
            plan.RequiresAuthorization,
            plan.IsActive,
            plan.CoverageSummary,
            plan.SourceUrl,
            plan.VerifiedAt));
    }

    public async Task<InsuranceResult<ArsPlanSummary>> UpdatePlanAsync(
        Guid planId,
        SaveArsPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var plan = await dbContext.ArsPlans.SingleOrDefaultAsync(
            item => item.Id == planId,
            cancellationToken);
        var provider = await dbContext.ArsProviders.SingleOrDefaultAsync(
            item => item.Id == request.ArsProviderId && item.IsActive,
            cancellationToken);
        if (plan is null)
        {
            return InsuranceResult<ArsPlanSummary>.Failure("not_found");
        }
        if (provider is null)
        {
            return InsuranceResult<ArsPlanSummary>.Failure("provider_not_found");
        }

        var normalized = Normalize(request.Name);
        if (await dbContext.ArsPlans.AnyAsync(
            item => item.Id != planId
                && item.ArsProviderId == request.ArsProviderId
                && item.NormalizedName == normalized,
            cancellationToken))
        {
            return InsuranceResult<ArsPlanSummary>.Failure("duplicate");
        }

        plan.ArsProviderId = request.ArsProviderId;
        plan.Name = request.Name.Trim();
        plan.NormalizedName = normalized;
        plan.CoveragePercentage = request.CoveragePercentage;
        plan.Copay = request.Copay;
        plan.RequiresAuthorization = request.RequiresAuthorization;
        await dbContext.SaveChangesAsync(cancellationToken);
        return InsuranceResult<ArsPlanSummary>.Success(new ArsPlanSummary(
            plan.Id,
            provider.Id,
            provider.Name,
            plan.Name,
            plan.CoveragePercentage,
            plan.Copay,
            plan.RequiresAuthorization,
            plan.IsActive,
            plan.CoverageSummary,
            plan.SourceUrl,
            plan.VerifiedAt));
    }

    public async Task<InsuranceResult<ArsPlanSummary>> SetPlanActiveAsync(
        Guid planId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var plan = await dbContext.ArsPlans
            .Include(item => item.ArsProvider)
            .SingleOrDefaultAsync(item => item.Id == planId, cancellationToken);
        if (plan is null)
        {
            return InsuranceResult<ArsPlanSummary>.Failure("not_found");
        }
        if (isActive && !plan.ArsProvider.IsActive)
        {
            return InsuranceResult<ArsPlanSummary>.Failure("provider_inactive");
        }

        plan.IsActive = isActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        return InsuranceResult<ArsPlanSummary>.Success(new ArsPlanSummary(
            plan.Id,
            plan.ArsProviderId,
            plan.ArsProvider.Name,
            plan.Name,
            plan.CoveragePercentage,
            plan.Copay,
            plan.RequiresAuthorization,
            plan.IsActive,
            plan.CoverageSummary,
            plan.SourceUrl,
            plan.VerifiedAt));
    }

    public async Task<PatientInsuranceSummary?> GetPatientInsuranceAsync(
        string patientUserId,
        CancellationToken cancellationToken = default)
    {
        var stored = await PatientInsuranceRows(patientUserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (stored is null)
        {
            return null;
        }

        var coverages = await dbContext.ArsPlanCoverages
            .AsNoTracking()
            .Where(coverage => coverage.ArsPlanId == stored.ArsPlanId)
            .OrderBy(coverage => coverage.Category)
            .ThenBy(coverage => coverage.ServiceName)
            .Select(coverage => new ArsPlanCoverageSummary(
                coverage.Id,
                coverage.Category,
                coverage.ServiceName,
                coverage.CoverageText,
                coverage.CoveragePercentage,
                coverage.LimitAmount,
                coverage.LimitUnit,
                coverage.RequiresAuthorization,
                coverage.SourceUrl,
                coverage.VerifiedAt,
                coverage.SourceTag))
            .ToListAsync(cancellationToken);

        return stored.ToSummary(coverages);
    }

    public async Task<InsuranceResult<PatientInsuranceSummary>> SavePatientInsuranceAsync(
        string patientUserId,
        SavePatientInsuranceRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await userManager.FindByIdAsync(patientUserId);
        if (patient is null || !await userManager.IsInRoleAsync(patient, SystemRoles.Paciente))
        {
            return InsuranceResult<PatientInsuranceSummary>.Failure("patient_not_found");
        }

        var plan = await dbContext.ArsPlans
            .Include(item => item.ArsProvider)
            .SingleOrDefaultAsync(
                item => item.Id == request.ArsPlanId && item.IsActive && item.ArsProvider.IsActive,
                cancellationToken);
        if (plan is null)
        {
            return InsuranceResult<PatientInsuranceSummary>.Failure("plan_not_found");
        }

        if (!Enum.TryParse<InsuranceMembershipStatus>(request.MembershipStatus, true, out var membership)
            || !Enum.TryParse<InsuranceAuthorizationStatus>(request.AuthorizationStatus, true, out var authorization))
        {
            return InsuranceResult<PatientInsuranceSummary>.Failure("invalid_status");
        }

        var duplicateAffiliate = await dbContext.PatientInsurances.AnyAsync(
            item => item.PatientUserId != patientUserId
                && item.ArsPlanId == request.ArsPlanId
                && item.AffiliateNumber == request.AffiliateNumber.Trim(),
            cancellationToken);
        if (duplicateAffiliate)
        {
            return InsuranceResult<PatientInsuranceSummary>.Failure("duplicate_affiliate");
        }

        var now = timeProvider.GetUtcNow();
        var insurance = await dbContext.PatientInsurances.SingleOrDefaultAsync(
            item => item.PatientUserId == patientUserId,
            cancellationToken);
        if (insurance is null)
        {
            insurance = new PatientInsurance
            {
                Id = Guid.NewGuid(),
                PatientUserId = patientUserId,
                CreatedAt = now,
                ArsPlanId = request.ArsPlanId,
                AffiliateNumber = request.AffiliateNumber.Trim()
            };
            dbContext.PatientInsurances.Add(insurance);
        }

        insurance.ArsPlanId = request.ArsPlanId;
        insurance.AffiliateNumber = request.AffiliateNumber.Trim();
        insurance.MembershipStatus = membership;
        insurance.AuthorizationStatus = authorization;
        insurance.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);

        return InsuranceResult<PatientInsuranceSummary>.Success(
            (await GetPatientInsuranceAsync(patientUserId, cancellationToken))!);
    }

    private IQueryable<PlanRow> PlanRows() =>
        from plan in dbContext.ArsPlans.AsNoTracking()
        select new PlanRow(
            plan.Id,
            plan.ArsProviderId,
            plan.ArsProvider.Name,
            plan.Name,
            plan.CoveragePercentage,
            plan.Copay,
            plan.RequiresAuthorization,
            plan.IsActive,
            plan.ArsProvider.IsActive,
            plan.CoverageSummary,
            plan.SourceUrl,
            plan.VerifiedAt);

    private IQueryable<PatientInsuranceRow> PatientInsuranceRows(string? patientUserId = null)
    {
        var insurances = dbContext.PatientInsurances.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(patientUserId))
        {
            insurances = insurances.Where(insurance => insurance.PatientUserId == patientUserId);
        }

        return
        from insurance in insurances
        join patient in dbContext.Users.AsNoTracking()
            on insurance.PatientUserId equals patient.Id
        select new PatientInsuranceRow(
            insurance.Id,
            insurance.PatientUserId,
            patient.FirstName + " " + patient.LastName,
            insurance.ArsPlanId,
            insurance.ArsPlan.ArsProvider.Name,
            insurance.ArsPlan.Name,
            insurance.AffiliateNumber,
            insurance.MembershipStatus,
            insurance.ArsPlan.CoveragePercentage,
            insurance.ArsPlan.Copay,
            insurance.AuthorizationStatus,
            insurance.ArsPlan.CoverageSummary,
            insurance.ArsPlan.SourceUrl,
            insurance.ArsPlan.VerifiedAt);
    }

    private static ArsProviderSummary ToSummary(ArsProvider provider) =>
        new(provider.Id, provider.Name, provider.IsActive);

    private static string Normalize(string value) => value.Trim().ToUpperInvariant();

    private sealed record PlanRow(
        Guid Id,
        Guid ArsProviderId,
        string ArsProviderName,
        string Name,
        decimal CoveragePercentage,
        decimal Copay,
        bool RequiresAuthorization,
        bool IsActive,
        bool ProviderIsActive,
        string? CoverageSummary,
        string? SourceUrl,
        DateOnly? VerifiedAt)
    {
        public ArsPlanSummary ToSummary() => new(
            Id,
            ArsProviderId,
            ArsProviderName,
            Name,
            CoveragePercentage,
            Copay,
            RequiresAuthorization,
            IsActive,
            CoverageSummary,
            SourceUrl,
            VerifiedAt);
    }

    private sealed record PatientInsuranceRow(
        Guid Id,
        string PatientUserId,
        string PatientName,
        Guid ArsPlanId,
        string ArsName,
        string PlanName,
        string AffiliateNumber,
        InsuranceMembershipStatus MembershipStatus,
        decimal CoveragePercentage,
        decimal Copay,
        InsuranceAuthorizationStatus AuthorizationStatus,
        string? CoverageSummary,
        string? SourceUrl,
        DateOnly? VerifiedAt)
    {
        public PatientInsuranceSummary ToSummary(
            IReadOnlyCollection<ArsPlanCoverageSummary> coverages) => new(
            Id,
            PatientUserId,
            PatientName,
            ArsName,
            PlanName,
            AffiliateNumber,
            MembershipStatus.ToString(),
            CoveragePercentage,
            Copay,
            AuthorizationStatus.ToString(),
            CoverageSummary,
            SourceUrl,
            VerifiedAt,
            coverages);
    }
}
