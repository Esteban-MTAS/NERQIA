namespace NERQIA.Infrastructure.Identity;

public static class SystemRoles
{
    public const string Paciente = "Paciente";
    public const string Medico = "Medico";
    public const string Recepcionista = "Recepcionista";
    public const string Administrador = "Administrador";

    public static readonly IReadOnlyCollection<string> All =
        [Paciente, Medico, Recepcionista, Administrador];
}
