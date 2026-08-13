using System.ComponentModel.DataAnnotations;

namespace NERQIA.Application.Authentication;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo válido.")]
    [StringLength(256, ErrorMessage = "El correo no puede superar 256 caracteres.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(AuthenticationConstants.PasswordMaximumLength)]
    public string Password { get; init; } = string.Empty;
}
