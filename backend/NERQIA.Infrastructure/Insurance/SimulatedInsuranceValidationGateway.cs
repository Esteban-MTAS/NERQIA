using NERQIA.Application.Insurance;

namespace NERQIA.Infrastructure.Insurance;

public sealed class SimulatedInsuranceValidationGateway : IInsuranceValidationGateway
{
    public PatientInsuranceSummary Validate(PatientInsuranceSummary storedInsurance) =>
        storedInsurance with
        {
            IsSimulated = true,
            SimulationNotice = "Simulación académica con datos ficticios; no consulta una ARS real."
        };
}
