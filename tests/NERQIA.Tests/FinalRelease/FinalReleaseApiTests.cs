using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NERQIA.Application.Administration;
using NERQIA.Application.Appointments;
using NERQIA.Application.Authentication;
using NERQIA.Application.Clinical;
using NERQIA.Application.Insurance;
using NERQIA.Application.Notifications;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;
using NERQIA.Tests.Authentication;

namespace NERQIA.Tests.FinalRelease;

public sealed class FinalReleaseApiTests
{
    private const string Password = "Seguro#2026";
    private AuthenticationApiFactory factory = null!;

    [SetUp]
    public void SetUp() => factory = new AuthenticationApiFactory();

    [TearDown]
    public void TearDown() => factory.Dispose();

    [Test]
    public async Task ReceptionistCanSearchTodayAndCheckInWithoutClinicalAccess()
    {
        var scenario = await CreateBookedScenarioAsync(DateTimeOffset.Now.AddHours(2));
        using var reception = await LoginAsNewUserAsync(SystemRoles.Recepcionista, "recepcion");

        var appointments = await reception.GetFromJsonAsync<ReceptionAppointmentSummary[]>(
            $"/api/reception/appointments?search={Uri.EscapeDataString(scenario.PatientEmail)}");
        var checkIn = await reception.PatchAsync(
            $"/api/reception/appointments/{scenario.AppointmentId}/check-in",
            null);
        var clinical = await reception.GetAsync("/api/patient/history");

        Assert.Multiple(() =>
        {
            Assert.That(appointments, Has.Length.EqualTo(1));
            Assert.That(checkIn.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(clinical.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        });
        Assert.That((await checkIn.Content.ReadFromJsonAsync<ReceptionAppointmentSummary>())!.Status, Is.EqualTo("Presente"));
    }

    [Test]
    public async Task ReceptionistCanRescheduleAndCancelWithoutDeletingAppointment()
    {
        var scenario = await CreateBookedScenarioAsync(DateTimeOffset.Now.AddDays(1));
        var newSlotId = Guid.NewGuid();
        var newStart = DateTimeOffset.Now.AddDays(2);
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
            dbContext.DoctorAvailabilities.Add(new DoctorAvailability
            {
                Id = newSlotId,
                DoctorId = scenario.DoctorId,
                StartsAt = newStart,
                EndsAt = newStart.AddMinutes(30),
                IsActive = true
            });
            await dbContext.SaveChangesAsync();
        }
        using var reception = await LoginAsNewUserAsync(SystemRoles.Recepcionista, "reprograma");

        var reschedule = await reception.PatchAsJsonAsync(
            $"/api/reception/appointments/{scenario.AppointmentId}/reschedule",
            new RescheduleAppointmentRequest
            {
                DoctorId = scenario.DoctorId,
                SpecialtyId = scenario.SpecialtyId,
                AvailabilityId = newSlotId
            });
        var cancellation = await reception.PatchAsync(
            $"/api/reception/appointments/{scenario.AppointmentId}/cancel",
            null);

        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var persisted = await verificationDb.Appointments.SingleAsync(item => item.Id == scenario.AppointmentId);
        Assert.Multiple(() =>
        {
            Assert.That(reschedule.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(cancellation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(persisted.Status, Is.EqualTo(AppointmentStatus.Cancelada));
            Assert.That(persisted.StartsAt, Is.EqualTo(newStart));
            Assert.That(persisted.CancelledAt, Is.Not.Null);
        });
    }

    [Test]
    public async Task ReceptionistCanMarkNoShowOnlyAfterAppointmentStart()
    {
        var scenario = await CreateSeededAppointmentAsync(DateTimeOffset.Now.AddMinutes(-10));
        using var reception = await LoginAsNewUserAsync(SystemRoles.Recepcionista, "inasistencia");

        var response = await reception.PatchAsync(
            $"/api/reception/appointments/{scenario.AppointmentId}/no-show",
            null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await response.Content.ReadFromJsonAsync<ReceptionAppointmentSummary>())!.Status, Is.EqualTo("No asistió"));
    }

    [Test]
    public async Task AssignedDoctorCompletesConsultationAndPatientReadsOnlyOwnHistory()
    {
        var scenario = await CreateBookedScenarioAsync(DateTimeOffset.Now.AddHours(1));
        using var reception = await LoginAsNewUserAsync(SystemRoles.Recepcionista, "flujo");
        await reception.PatchAsync($"/api/reception/appointments/{scenario.AppointmentId}/check-in", null);
        using var doctor = await LoginAsync(scenario.DoctorEmail);

        var started = await doctor.PatchAsync(
            $"/api/doctor/appointments/{scenario.AppointmentId}/start-consultation",
            null);
        var completed = await doctor.PostAsJsonAsync(
            $"/api/doctor/appointments/{scenario.AppointmentId}/consultation",
            new CompleteConsultationRequest
            {
                Diagnosis = "Diagnóstico de prueba no real",
                Observations = "Observaciones clínicas ficticias",
                Instructions = "Indicaciones ficticias"
            });
        using var patient = await LoginAsync(scenario.PatientEmail);
        var ownHistory = await patient.GetFromJsonAsync<ClinicalHistoryItem[]>("/api/patient/history");
        using var otherPatient = await LoginAsNewUserAsync(SystemRoles.Paciente, "historial-ajeno");
        var otherHistory = await otherPatient.GetFromJsonAsync<ClinicalHistoryItem[]>("/api/patient/history");

        Assert.Multiple(() =>
        {
            Assert.That(started.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(completed.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(ownHistory, Has.Length.EqualTo(1));
            Assert.That(ownHistory![0].Diagnosis, Is.EqualTo("Diagnóstico de prueba no real"));
            Assert.That(otherHistory, Is.Empty);
        });
    }

    [Test]
    public async Task DoctorCannotStartAnotherDoctorsAppointmentOrReadUnrelatedHistory()
    {
        var scenario = await CreateBookedScenarioAsync(DateTimeOffset.Now.AddHours(1));
        using var otherDoctor = await LoginAsNewUserAsync(SystemRoles.Medico, "medico-ajeno");

        var start = await otherDoctor.PatchAsync(
            $"/api/doctor/appointments/{scenario.AppointmentId}/start-consultation",
            null);
        var history = await otherDoctor.GetAsync(
            $"/api/doctor/patients/{scenario.PatientUserId}/history");

        Assert.Multiple(() =>
        {
            Assert.That(start.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(history.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        });
    }

    [Test]
    public async Task AdminManagesSimulatedArsAndPatientReadsOwnCoverage()
    {
        var patientEmail = UniqueEmail("ars-paciente");
        var patientId = await factory.CreateUserAsync(patientEmail, Password, SystemRoles.Paciente);
        using var admin = await LoginAsNewUserAsync(SystemRoles.Administrador, "ars-admin");

        var providerResponse = await admin.PostAsJsonAsync(
            "/api/admin/insurance/providers",
            new { name = "ARS Académica Ficticia" });
        var provider = await providerResponse.Content.ReadFromJsonAsync<ArsProviderSummary>();
        var providerUpdate = await admin.PutAsJsonAsync(
            $"/api/admin/insurance/providers/{provider!.Id}",
            new { name = "ARS AcadÃ©mica Ficticia Actualizada" });
        var planResponse = await admin.PostAsJsonAsync(
            "/api/admin/insurance/plans",
            new
            {
                arsProviderId = provider!.Id,
                name = "Plan Simulado 80",
                coveragePercentage = 80,
                copay = 500,
                requiresAuthorization = true
            });
        var plan = await planResponse.Content.ReadFromJsonAsync<ArsPlanSummary>();
        var planUpdate = await admin.PutAsJsonAsync(
            $"/api/admin/insurance/plans/{plan!.Id}",
            new
            {
                arsProviderId = provider.Id,
                name = "Plan Simulado 85",
                coveragePercentage = 85,
                copay = 450,
                requiresAuthorization = true
            });
        var saved = await admin.PutAsJsonAsync(
            $"/api/admin/insurance/patients/{patientId}",
            new
            {
                arsPlanId = plan!.Id,
                affiliateNumber = "FICT-001",
                membershipStatus = "Activa",
                authorizationStatus = "Autorizada"
            });
        using var patient = await LoginAsync(patientEmail);
        var insurance = await patient.GetFromJsonAsync<PatientInsuranceSummary>("/api/patient/insurance");
        var planDeactivation = await admin.PatchAsJsonAsync(
            $"/api/admin/insurance/plans/{plan.Id}/active",
            new { isActive = false });
        var providerDeactivation = await admin.PatchAsJsonAsync(
            $"/api/admin/insurance/providers/{provider.Id}/active",
            new { isActive = false });
        await using var verificationScope = factory.Services.CreateAsyncScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var storedProvider = await verificationDb.ArsProviders.FindAsync(provider.Id);
        var storedPlan = await verificationDb.ArsPlans.FindAsync(plan.Id);

        Assert.Multiple(() =>
        {
            Assert.That(providerResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(providerUpdate.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(planResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(planUpdate.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(saved.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(insurance!.IsSimulated, Is.True);
            Assert.That(insurance.CoveragePercentage, Is.EqualTo(85));
            Assert.That(insurance.SimulationNotice, Does.Contain("ficticios"));
            Assert.That(planDeactivation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(providerDeactivation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(storedProvider, Is.Not.Null);
            Assert.That(storedProvider!.IsActive, Is.False);
            Assert.That(storedPlan, Is.Not.Null);
            Assert.That(storedPlan!.IsActive, Is.False);
        });
    }

    [Test]
    public async Task AdminCreatesAndDeactivatesReceptionistAndSessionAccessIsRevoked()
    {
        using var admin = await LoginAsNewUserAsync(SystemRoles.Administrador, "usuarios-admin");
        var email = UniqueEmail("recepcion-creada");
        var createdResponse = await admin.PostAsJsonAsync(
            "/api/admin/users",
            new CreateStaffUserRequest
            {
                FirstName = "Recepción",
                LastName = "Prueba",
                Email = email,
                Password = Password,
                Role = SystemRoles.Recepcionista
            });
        var created = await createdResponse.Content.ReadFromJsonAsync<AdminUserSummary>();
        using var receptionist = await LoginAsync(email);
        var accessBefore = await receptionist.GetAsync("/api/access/recepcionista");
        var deactivated = await admin.PatchAsJsonAsync(
            $"/api/admin/users/{created!.Id}/active",
            new { isActive = false });
        var accessAfter = await receptionist.GetAsync("/api/access/recepcionista");

        Assert.Multiple(() =>
        {
            Assert.That(createdResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(accessBefore.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(deactivated.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(accessAfter.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task NotificationFailureIsolationKeepsAppointmentAndOutboxPending()
    {
        var scenario = await CreateBookedScenarioAsync(DateTimeOffset.Now.AddHours(2));
        using var admin = await LoginAsNewUserAsync(SystemRoles.Administrador, "notificaciones");

        var response = await admin.PostAsync("/api/admin/notifications/dispatch", null);
        var summary = await response.Content.ReadFromJsonAsync<NotificationDispatchSummary>();
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(summary!.IsConfigured, Is.False);
            Assert.That(dbContext.Appointments.Any(item => item.Id == scenario.AppointmentId), Is.True);
            Assert.That(dbContext.OutboxMessages.Any(item => item.Type == "AppointmentCreated" && item.ProcessedAt == null), Is.True);
        });
    }

    private async Task<TestScenario> CreateBookedScenarioAsync(DateTimeOffset startsAt)
    {
        var seeded = await CreateSeededScenarioAsync(startsAt);
        using var patient = await LoginAsync(seeded.PatientEmail);
        var response = await patient.PostAsJsonAsync(
            "/api/patient/appointments",
            new CreateAppointmentRequest
            {
                DoctorId = seeded.DoctorId,
                SpecialtyId = seeded.SpecialtyId,
                AvailabilityId = seeded.AvailabilityId
            });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var appointment = await response.Content.ReadFromJsonAsync<AppointmentSummary>();
        return seeded with { AppointmentId = appointment!.Id };
    }

    private async Task<TestScenario> CreateSeededAppointmentAsync(DateTimeOffset startsAt)
    {
        var seeded = await CreateSeededScenarioAsync(startsAt);
        var appointmentId = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        dbContext.Appointments.Add(new Appointment
        {
            Id = appointmentId,
            PatientUserId = seeded.PatientUserId,
            DoctorId = seeded.DoctorId,
            SpecialtyId = seeded.SpecialtyId,
            AvailabilityId = seeded.AvailabilityId,
            StartsAt = startsAt,
            EndsAt = startsAt.AddMinutes(30),
            CreatedAt = startsAt.AddDays(-1),
            Status = AppointmentStatus.Programada
        });
        await dbContext.SaveChangesAsync();
        return seeded with { AppointmentId = appointmentId };
    }

    private async Task<TestScenario> CreateSeededScenarioAsync(DateTimeOffset startsAt)
    {
        var patientEmail = UniqueEmail("paciente-final");
        var doctorEmail = UniqueEmail("medico-final");
        var patientUserId = await factory.CreateUserAsync(patientEmail, Password, SystemRoles.Paciente);
        var doctorUserId = await factory.CreateUserAsync(doctorEmail, Password, SystemRoles.Medico);
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var doctorId = await dbContext.Doctors.Where(item => item.UserId == doctorUserId).Select(item => item.Id).SingleAsync();
        var specialty = new Specialty
        {
            Id = Guid.NewGuid(),
            Name = $"Especialidad {Guid.NewGuid():N}",
            NormalizedName = $"ESP-{Guid.NewGuid():N}".ToUpperInvariant(),
            IsActive = true
        };
        var availabilityId = Guid.NewGuid();
        dbContext.Specialties.Add(specialty);
        dbContext.DoctorSpecialties.Add(new DoctorSpecialty { DoctorId = doctorId, SpecialtyId = specialty.Id });
        dbContext.DoctorAvailabilities.Add(new DoctorAvailability
        {
            Id = availabilityId,
            DoctorId = doctorId,
            StartsAt = startsAt,
            EndsAt = startsAt.AddMinutes(30),
            IsActive = true
        });
        await dbContext.SaveChangesAsync();
        return new TestScenario(
            patientUserId,
            patientEmail,
            doctorEmail,
            doctorId,
            specialty.Id,
            availabilityId,
            Guid.Empty);
    }

    private async Task<HttpClient> LoginAsNewUserAsync(string role, string prefix)
    {
        var email = UniqueEmail(prefix);
        await factory.CreateUserAsync(email, Password, role);
        return await LoginAsync(email);
    }

    private async Task<HttpClient> LoginAsync(string email)
    {
        var client = factory.CreateClient(new() { HandleCookies = true });
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return client;
    }

    private static string UniqueEmail(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}@nerqia.test";

    private sealed record TestScenario(
        string PatientUserId,
        string PatientEmail,
        string DoctorEmail,
        Guid DoctorId,
        Guid SpecialtyId,
        Guid AvailabilityId,
        Guid AppointmentId);
}
