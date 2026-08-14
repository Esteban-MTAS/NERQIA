namespace NERQIA.Application.Insurance;

public interface IInsuranceValidationGateway
{
    PatientInsuranceSummary Validate(PatientInsuranceSummary storedInsurance);
}
