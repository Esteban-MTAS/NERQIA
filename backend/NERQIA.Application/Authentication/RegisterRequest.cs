using System.ComponentModel.DataAnnotations;

namespace NERQIA.Application.Authentication;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 80 caracteres.")]
    [RegularExpression(@".*\S.*", ErrorMessage = "El nombre es obligatorio.")]
    public string FirstName { get; init; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 80 caracteres.")]
    [RegularExpression(@".*\S.*", ErrorMessage = "El apellido es obligatorio.")]
    public string LastName { get; init; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo válido.")]
    [StringLength(256, ErrorMessage = "El correo no puede superar 256 caracteres.")]
    public string Email { get; init; } = string.Empty;

    [Phone(ErrorMessage = "Ingresa un teléfono válido.")]
    [StringLength(30, ErrorMessage = "El teléfono no puede superar 30 caracteres.")]
    public string? PhoneNumber { get; init; }

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(
        AuthenticationConstants.PasswordMaximumLength,
        MinimumLength = AuthenticationConstants.PasswordMinimumLength,
        ErrorMessage = "La contraseña debe tener entre 10 y 128 caracteres.")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "Confirma tu contraseña.")]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmPassword { get; init; } = string.Empty;
}
