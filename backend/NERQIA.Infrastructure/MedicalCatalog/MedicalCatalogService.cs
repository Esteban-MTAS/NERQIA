using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NERQIA.Application.MedicalCatalog;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Infrastructure.MedicalCatalog;

public sealed class MedicalCatalogService(
    NerqiaDbContext dbContext,
    UserManager<ApplicationUser> userManager) : IMedicalCatalogService
{
    public async Task<IReadOnlyCollection<DoctorSummary>> GetDoctorsAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query =
            from doctor in dbContext.Doctors.AsNoTracking()
            join user in dbContext.Users.AsNoTracking() on doctor.UserId equals user.Id
            select new { doctor, user };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(item =>
                item.user.FirstName.ToLower().Contains(term)
                || item.user.LastName.ToLower().Contains(term)
                || (item.user.Email != null && item.user.Email.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(item => item.user.FirstName)
            .ThenBy(item => item.user.LastName)
            .Select(item => new DoctorSummary(
                item.doctor.Id,
                item.user.FirstName,
                item.user.LastName,
                item.user.Email!,
                item.user.PhoneNumber,
                item.doctor.IsActive,
                item.doctor.DoctorSpecialties
                    .OrderBy(link => link.Specialty.Name)
                    .Select(link => new DoctorSpecialtySummary(
                        link.Specialty.Id,
                        link.Specialty.Name,
                        link.Specialty.IsActive))
                    .ToArray()))
            .ToListAsync(cancellationToken);
    }

    public async Task<DoctorSummary?> GetDoctorAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        await QueryDoctor(id).SingleOrDefaultAsync(cancellationToken);

    public async Task<MedicalCatalogResult<DoctorSummary>> CreateDoctorAsync(
        CreateDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("duplicate_email");
        }

        var specialtyIds = request.SpecialtyIds.ToHashSet();
        if (!await AllSpecialtiesAreAssignableAsync(
                specialtyIds,
                new HashSet<Guid>(),
                cancellationToken))
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("inactive_or_unknown_specialty");
        }

        await using var transaction = await BeginTransactionIfRelationalAsync(cancellationToken);
        var user = new ApplicationUser
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            LockoutEnabled = true
        };

        var creation = await userManager.CreateAsync(user, request.Password);
        if (!creation.Succeeded)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure(MapIdentityError(creation.Errors));
        }

        var roleAssignment = await userManager.AddToRoleAsync(user, SystemRoles.Medico);
        if (!roleAssignment.Succeeded)
        {
            await RollbackCreatedUserAsync(user, transaction, cancellationToken);
            return MedicalCatalogResult<DoctorSummary>.Failure("creation_failed");
        }

        var doctor = new Doctor
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            IsActive = true,
            DoctorSpecialties = specialtyIds
                .Select(specialtyId => new DoctorSpecialty { SpecialtyId = specialtyId })
                .ToList()
        };
        dbContext.Doctors.Add(doctor);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            await RollbackCreatedUserAsync(user, transaction, cancellationToken);
            throw;
        }

        return MedicalCatalogResult<DoctorSummary>.Success(
            (await GetDoctorAsync(doctor.Id, cancellationToken))!);
    }

    public async Task<MedicalCatalogResult<DoctorSummary>> UpdateDoctorAsync(
        Guid id,
        UpdateDoctorRequest request,
        CancellationToken cancellationToken = default)
    {
        var doctor = await dbContext.Doctors
            .Include(item => item.DoctorSpecialties)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (doctor is null)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("not_found");
        }

        var user = await userManager.FindByIdAsync(doctor.UserId);
        if (user is null)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("not_found");
        }

        var email = request.Email.Trim();
        var existingEmailUser = await userManager.FindByEmailAsync(email);
        if (existingEmailUser is not null && existingEmailUser.Id != user.Id)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("duplicate_email");
        }

        var requestedIds = request.SpecialtyIds.ToHashSet();
        var existingIds = doctor.DoctorSpecialties.Select(link => link.SpecialtyId).ToHashSet();
        if (!await AllSpecialtiesAreAssignableAsync(
                requestedIds,
                existingIds,
                cancellationToken))
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("inactive_or_unknown_specialty");
        }

        await using var transaction = await BeginTransactionIfRelationalAsync(cancellationToken);
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Email = email;
        user.UserName = email;
        user.PhoneNumber = request.PhoneNumber.Trim();

        var identityUpdate = await userManager.UpdateAsync(user);
        if (!identityUpdate.Succeeded)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure(MapIdentityError(identityUpdate.Errors));
        }

        var removedLinks = doctor.DoctorSpecialties
            .Where(link => !requestedIds.Contains(link.SpecialtyId))
            .ToList();
        dbContext.DoctorSpecialties.RemoveRange(removedLinks);
        foreach (var specialtyId in requestedIds.Except(existingIds))
        {
            doctor.DoctorSpecialties.Add(new DoctorSpecialty
            {
                DoctorId = doctor.Id,
                SpecialtyId = specialtyId
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return MedicalCatalogResult<DoctorSummary>.Success(
            (await GetDoctorAsync(id, cancellationToken))!);
    }

    public async Task<MedicalCatalogResult<DoctorSummary>> ChangeDoctorStatusAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var doctor = await dbContext.Doctors.SingleOrDefaultAsync(
            item => item.Id == id,
            cancellationToken);
        if (doctor is null)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("not_found");
        }

        var user = await userManager.FindByIdAsync(doctor.UserId);
        if (user is null)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("not_found");
        }

        await using var transaction = await BeginTransactionIfRelationalAsync(cancellationToken);
        doctor.IsActive = isActive;
        user.LockoutEnd = isActive ? null : DateTimeOffset.MaxValue;
        user.AccessFailedCount = 0;

        if (!isActive)
        {
            var sessionTokens = await dbContext.UserTokens
                .Where(token => token.UserId == user.Id && token.LoginProvider == "NERQIA")
                .ToListAsync(cancellationToken);
            dbContext.UserTokens.RemoveRange(sessionTokens);
        }

        var identityUpdate = await userManager.UpdateAsync(user);
        if (!identityUpdate.Succeeded)
        {
            return MedicalCatalogResult<DoctorSummary>.Failure("update_failed");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return MedicalCatalogResult<DoctorSummary>.Success(
            (await GetDoctorAsync(id, cancellationToken))!);
    }

    public async Task<IReadOnlyCollection<SpecialtySummary>> GetSpecialtiesAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Specialties.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(specialty => specialty.Name.ToLower().Contains(term));
        }

        return await query
            .OrderBy(specialty => specialty.Name)
            .Select(specialty => new SpecialtySummary(
                specialty.Id,
                specialty.Name,
                specialty.IsActive,
                specialty.DoctorSpecialties.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<SpecialtySummary?> GetSpecialtyAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        await dbContext.Specialties
            .AsNoTracking()
            .Where(specialty => specialty.Id == id)
            .Select(specialty => new SpecialtySummary(
                specialty.Id,
                specialty.Name,
                specialty.IsActive,
                specialty.DoctorSpecialties.Count))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<MedicalCatalogResult<SpecialtySummary>> CreateSpecialtyAsync(
        CreateSpecialtyRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var normalizedName = NormalizeSpecialtyName(name);
        if (await dbContext.Specialties.AnyAsync(
                specialty => specialty.NormalizedName == normalizedName,
                cancellationToken))
        {
            return MedicalCatalogResult<SpecialtySummary>.Failure("duplicate_specialty");
        }

        var specialty = new Specialty
        {
            Id = Guid.NewGuid(),
            Name = name,
            NormalizedName = normalizedName,
            IsActive = true
        };
        dbContext.Specialties.Add(specialty);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return MedicalCatalogResult<SpecialtySummary>.Failure("duplicate_specialty");
        }

        return MedicalCatalogResult<SpecialtySummary>.Success(
            (await GetSpecialtyAsync(specialty.Id, cancellationToken))!);
    }

    public async Task<MedicalCatalogResult<SpecialtySummary>> UpdateSpecialtyAsync(
        Guid id,
        UpdateSpecialtyRequest request,
        CancellationToken cancellationToken = default)
    {
        var specialty = await dbContext.Specialties.SingleOrDefaultAsync(
            item => item.Id == id,
            cancellationToken);
        if (specialty is null)
        {
            return MedicalCatalogResult<SpecialtySummary>.Failure("not_found");
        }

        var name = request.Name.Trim();
        var normalizedName = NormalizeSpecialtyName(name);
        if (await dbContext.Specialties.AnyAsync(
                item => item.Id != id && item.NormalizedName == normalizedName,
                cancellationToken))
        {
            return MedicalCatalogResult<SpecialtySummary>.Failure("duplicate_specialty");
        }

        specialty.Name = name;
        specialty.NormalizedName = normalizedName;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return MedicalCatalogResult<SpecialtySummary>.Failure("duplicate_specialty");
        }

        return MedicalCatalogResult<SpecialtySummary>.Success(
            (await GetSpecialtyAsync(id, cancellationToken))!);
    }

    public async Task<MedicalCatalogResult<SpecialtySummary>> ChangeSpecialtyStatusAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var specialty = await dbContext.Specialties.SingleOrDefaultAsync(
            item => item.Id == id,
            cancellationToken);
        if (specialty is null)
        {
            return MedicalCatalogResult<SpecialtySummary>.Failure("not_found");
        }

        specialty.IsActive = isActive;
        await dbContext.SaveChangesAsync(cancellationToken);

        return MedicalCatalogResult<SpecialtySummary>.Success(
            (await GetSpecialtyAsync(id, cancellationToken))!);
    }

    private IQueryable<DoctorSummary> QueryDoctor(Guid id) =>
        from doctor in dbContext.Doctors.AsNoTracking()
        join user in dbContext.Users.AsNoTracking() on doctor.UserId equals user.Id
        where doctor.Id == id
        select new DoctorSummary(
            doctor.Id,
            user.FirstName,
            user.LastName,
            user.Email!,
            user.PhoneNumber,
            doctor.IsActive,
            doctor.DoctorSpecialties
                .OrderBy(link => link.Specialty.Name)
                .Select(link => new DoctorSpecialtySummary(
                    link.Specialty.Id,
                    link.Specialty.Name,
                    link.Specialty.IsActive))
                .ToArray());

    private async Task<bool> AllSpecialtiesAreAssignableAsync(
        IReadOnlySet<Guid> requestedIds,
        IReadOnlySet<Guid> existingIds,
        CancellationToken cancellationToken)
    {
        if (requestedIds.Count == 0)
        {
            return true;
        }

        var specialties = await dbContext.Specialties
            .Where(specialty => requestedIds.Contains(specialty.Id))
            .Select(specialty => new { specialty.Id, specialty.IsActive })
            .ToListAsync(cancellationToken);

        return specialties.Count == requestedIds.Count
            && specialties.All(specialty => specialty.IsActive || existingIds.Contains(specialty.Id));
    }

    private async Task<IDbContextTransaction?> BeginTransactionIfRelationalAsync(
        CancellationToken cancellationToken) =>
        dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

    private async Task RollbackCreatedUserAsync(
        ApplicationUser user,
        IDbContextTransaction? transaction,
        CancellationToken cancellationToken)
    {
        if (transaction is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        await userManager.DeleteAsync(user);
    }

    private static string NormalizeSpecialtyName(string name) => name.ToUpperInvariant();

    private static string MapIdentityError(IEnumerable<IdentityError> errors)
    {
        var codes = errors.Select(error => error.Code).ToHashSet(StringComparer.Ordinal);
        if (codes.Contains("DuplicateEmail") || codes.Contains("DuplicateUserName"))
        {
            return "duplicate_email";
        }

        return codes.Any(code => code.StartsWith("Password", StringComparison.Ordinal))
            ? "invalid_password"
            : "creation_failed";
    }
}
