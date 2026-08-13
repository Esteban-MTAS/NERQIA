using System.ComponentModel.DataAnnotations;
using NERQIA.Application.Authentication;

namespace NERQIA.Application.MedicalCatalog;

public static class MedicalCatalogValidation
{
    public const int NameMaximumLength = 80;
    public const int SpecialtyNameMaximumLength = 100;
    public const int EmailMaximumLength = 256;
    public const int PhoneMaximumLength = 32;

    public static Dictionary<string, string[]> Validate(CreateDoctorRequest request)
    {
        var errors = ValidateDoctorFields(
            request.FirstName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            request.SpecialtyIds);

        if (string.IsNullOrWhiteSpace(request.Password)
            || request.Password.Length < AuthenticationConstants.PasswordMinimumLength
            || request.Password.Length > AuthenticationConstants.PasswordMaximumLength)
        {
            errors["password"] =
            [
                $"La contraseña debe tener entre {AuthenticationConstants.PasswordMinimumLength} y {AuthenticationConstants.PasswordMaximumLength} caracteres."
            ];
        }

        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
        {
            errors["confirmPassword"] = ["Las contraseñas no coinciden."];
        }

        return errors;
    }

    public static Dictionary<string, string[]> Validate(UpdateDoctorRequest request) =>
        ValidateDoctorFields(
            request.FirstName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            request.SpecialtyIds);

    public static Dictionary<string, string[]> Validate(CreateSpecialtyRequest request) =>
        ValidateSpecialtyName(request.Name);

    public static Dictionary<string, string[]> Validate(UpdateSpecialtyRequest request) =>
        ValidateSpecialtyName(request.Name);

    private static Dictionary<string, string[]> ValidateDoctorFields(
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        IReadOnlyCollection<Guid> specialtyIds)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredLength(firstName, "firstName", "El nombre", NameMaximumLength, errors);
        ValidateRequiredLength(lastName, "lastName", "El apellido", NameMaximumLength, errors);
        ValidateRequiredLength(phoneNumber, "phoneNumber", "El teléfono", PhoneMaximumLength, errors);

        var normalizedEmail = email?.Trim() ?? string.Empty;
        if (normalizedEmail.Length == 0
            || normalizedEmail.Length > EmailMaximumLength
            || !new EmailAddressAttribute().IsValid(normalizedEmail))
        {
            errors["email"] = ["Ingresa un correo electrónico válido."];
        }

        if (specialtyIds.Count != specialtyIds.Distinct().Count())
        {
            errors["specialtyIds"] = ["No se permiten especialidades repetidas."];
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateSpecialtyName(string name)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredLength(
            name,
            "name",
            "El nombre de la especialidad",
            SpecialtyNameMaximumLength,
            errors);
        return errors;
    }

    private static void ValidateRequiredLength(
        string value,
        string key,
        string label,
        int maximumLength,
        IDictionary<string, string[]> errors)
    {
        var length = value?.Trim().Length ?? 0;
        if (length == 0)
        {
            errors[key] = [$"{label} es obligatorio."];
        }
        else if (length > maximumLength)
        {
            errors[key] = [$"{label} no puede superar {maximumLength} caracteres."];
        }
    }
}
