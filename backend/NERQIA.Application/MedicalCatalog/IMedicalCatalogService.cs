namespace NERQIA.Application.MedicalCatalog;

public interface IMedicalCatalogService
{
    Task<IReadOnlyCollection<DoctorSummary>> GetDoctorsAsync(
        string? search,
        CancellationToken cancellationToken = default);

    Task<DoctorSummary?> GetDoctorAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<MedicalCatalogResult<DoctorSummary>> CreateDoctorAsync(
        CreateDoctorRequest request,
        CancellationToken cancellationToken = default);

    Task<MedicalCatalogResult<DoctorSummary>> UpdateDoctorAsync(
        Guid id,
        UpdateDoctorRequest request,
        CancellationToken cancellationToken = default);

    Task<MedicalCatalogResult<DoctorSummary>> ChangeDoctorStatusAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<SpecialtySummary>> GetSpecialtiesAsync(
        string? search,
        CancellationToken cancellationToken = default);

    Task<SpecialtySummary?> GetSpecialtyAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<MedicalCatalogResult<SpecialtySummary>> CreateSpecialtyAsync(
        CreateSpecialtyRequest request,
        CancellationToken cancellationToken = default);

    Task<MedicalCatalogResult<SpecialtySummary>> UpdateSpecialtyAsync(
        Guid id,
        UpdateSpecialtyRequest request,
        CancellationToken cancellationToken = default);

    Task<MedicalCatalogResult<SpecialtySummary>> ChangeSpecialtyStatusAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default);
}
