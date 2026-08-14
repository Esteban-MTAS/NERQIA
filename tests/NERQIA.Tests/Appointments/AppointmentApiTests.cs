using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NERQIA.Application.Appointments;
using NERQIA.Application.Authentication;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;
using NERQIA.Tests.Authentication;

namespace NERQIA.Tests.Appointments;

public sealed class AppointmentApiTests
{
    private const string ValidPassword = "Seguro#2026";
    private AuthenticationApiFactory factory = null!;

    [SetUp]
    public void SetUp() => factory = new AuthenticationApiFactory();

    [TearDown]
    public void TearDown() => factory.Dispose();

    [Test]
    public async Task ValidBookingIsCreatedAsProgramadaAndVisibleToPatient()
    {
        var scenario = await CreateScenarioAsync();
        using var patient = await CreateAuthenticatedClientAsync(
            SystemRoles.Paciente,
            scenario.PatientEmail);

        var response = await BookAsync(patient, scenario);
        var appointment = await response.Content.ReadFromJsonAsync<AppointmentSummary>();
        var patientAppointments = await patient.GetFromJsonAsync<AppointmentSummary[]>(
            "/api/patient/appointments");

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(appointment!.Status, Is.EqualTo("Programada"));
            Assert.That(appointment.DoctorId, Is.EqualTo(scenario.DoctorId));
            Assert.That(appointment.SpecialtyId, Is.EqualTo(scenario.SpecialtyId));
            Assert.That(patientAppointments!.Select(item => item.Id), Does.Contain(appointment.Id));
        });
    }

    [Test]
    public async Task PatientCanLoadActiveBookingCatalogAndAvailableSlots()
    {
        var scenario = await CreateScenarioAsync();
        using var patient = await CreateAuthenticatedClientAsync(
            SystemRoles.Paciente,
            scenario.PatientEmail);

        var specialties = await patient.GetAsync("/api/patient/booking/specialties");
        var doctors = await patient.GetAsync(
            $"/api/patient/booking/doctors?specialtyId={scenario.SpecialtyId}");
        var date = DateOnly.FromDateTime(DateTime.Now.AddDays(2)).ToString("yyyy-MM-dd");
        var slots = await patient.GetAsync(
            $"/api/patient/booking/availability?doctorId={scenario.DoctorId}&date={date}");

        Assert.Multiple(() =>
        {
            Assert.That(specialties.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(doctors.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(slots.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });
    }

    [Test]
    public async Task OccupiedSlotRejectsSecondBooking()
    {
        var scenario = await CreateScenarioAsync();
        using var firstPatient = await CreateAuthenticatedClientAsync(
            SystemRoles.Paciente,
            scenario.PatientEmail);
        var secondEmail = UniqueEmail("paciente-dos");
        using var secondPatient = await CreateAuthenticatedClientAsync(SystemRoles.Paciente, secondEmail);

        var first = await BookAsync(firstPatient, scenario);
        var second = await BookAsync(secondPatient, scenario);

        Assert.Multiple(() =>
        {
            Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        });
    }

    [Test]
    public async Task PastSlotIsRejected()
    {
        var scenario = await CreateScenarioAsync(DateTimeOffset.UtcNow.AddHours(-2));
        using var patient = await CreateAuthenticatedClientAsync(
            SystemRoles.Paciente,
            scenario.PatientEmail);

        var response = await BookAsync(patient, scenario);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task PatientSeesOnlyOwnAppointments()
    {
        var first = await CreateScenarioAsync(DateTimeOffset.UtcNow.AddDays(2));
        var secondPatientEmail = UniqueEmail("paciente-privado");
        await factory.CreateUserAsync(secondPatientEmail, ValidPassword, SystemRoles.Paciente);
        var second = await AddSlotAsync(first, DateTimeOffset.UtcNow.AddDays(3), secondPatientEmail);
        using var firstClient = await LoginAsync(first.PatientEmail);
        using var secondClient = await LoginAsync(second.PatientEmail);
        await BookAsync(firstClient, first);
        var secondBooking = await BookAsync(secondClient, second);
        var secondAppointment = await secondBooking.Content.ReadFromJsonAsync<AppointmentSummary>();

        var visible = await firstClient.GetFromJsonAsync<AppointmentSummary[]>(
            "/api/patient/appointments");

        Assert.That(visible!.Select(item => item.Id), Does.Not.Contain(secondAppointment!.Id));
    }

    [Test]
    public async Task ValidCancellationPreservesAppointmentAndCreatesOutboxEvent()
    {
        var scenario = await CreateScenarioAsync();
        using var patient = await CreateAuthenticatedClientAsync(
            SystemRoles.Paciente,
            scenario.PatientEmail);
        var booking = await BookAsync(patient, scenario);
        var created = await booking.Content.ReadFromJsonAsync<AppointmentSummary>();

        var cancellation = await patient.PatchAsync(
            $"/api/patient/appointments/{created!.Id}/cancel",
            null);
        var cancelled = await cancellation.Content.ReadFromJsonAsync<AppointmentSummary>();

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var persisted = await dbContext.Appointments.SingleAsync(item => item.Id == created.Id);
        var outbox = await dbContext.OutboxMessages.SingleAsync(
            message => message.Type == "AppointmentCancelled");

        Assert.Multiple(() =>
        {
            Assert.That(cancellation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(cancelled!.Status, Is.EqualTo("Cancelada"));
            Assert.That(cancelled.CancelledAt, Is.Not.Null);
            Assert.That(persisted.Status, Is.EqualTo(AppointmentStatus.Cancelada));
            Assert.That(outbox.Type, Is.EqualTo("AppointmentCancelled"));
            Assert.That(outbox.Payload, Does.Contain(created.Id.ToString()));
        });
    }

    [Test]
    public async Task CancelledSlotCanBeBookedByAnotherPatient()
    {
        var scenario = await CreateScenarioAsync();
        using var firstPatient = await CreateAuthenticatedClientAsync(
            SystemRoles.Paciente,
            scenario.PatientEmail);
        var firstBooking = await BookAsync(firstPatient, scenario);
        var firstAppointment = await firstBooking.Content.ReadFromJsonAsync<AppointmentSummary>();
        await firstPatient.PatchAsync($"/api/patient/appointments/{firstAppointment!.Id}/cancel", null);

        var secondEmail = UniqueEmail("paciente-reutiliza");
        using var secondPatient = await CreateAuthenticatedClientAsync(SystemRoles.Paciente, secondEmail);
        var secondBooking = await BookAsync(secondPatient, scenario);

        Assert.That(secondBooking.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task PatientCannotCancelAnotherPatientsAppointment()
    {
        var scenario = await CreateScenarioAsync();
        using var owner = await CreateAuthenticatedClientAsync(SystemRoles.Paciente, scenario.PatientEmail);
        var booking = await BookAsync(owner, scenario);
        var appointment = await booking.Content.ReadFromJsonAsync<AppointmentSummary>();
        using var intruder = await CreateAuthenticatedClientAsync(
            SystemRoles.Paciente,
            UniqueEmail("intruso"));

        var response = await intruder.PatchAsync(
            $"/api/patient/appointments/{appointment!.Id}/cancel",
            null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task DoctorAgendaContainsOnlyOwnAppointments()
    {
        var own = await CreateScenarioAsync(DateTimeOffset.UtcNow.AddDays(2));
        using var patient = await CreateAuthenticatedClientAsync(SystemRoles.Paciente, own.PatientEmail);
        await BookAsync(patient, own);
        var other = await CreateScenarioAsync(DateTimeOffset.UtcNow.AddDays(3));
        using var otherPatient = await CreateAuthenticatedClientAsync(SystemRoles.Paciente, other.PatientEmail);
        await BookAsync(otherPatient, other);
        using var doctor = await LoginAsync(own.DoctorEmail);

        var agenda = await doctor.GetFromJsonAsync<AppointmentSummary[]>("/api/doctor/agenda");

        Assert.Multiple(() =>
        {
            Assert.That(agenda, Has.Length.EqualTo(1));
            Assert.That(agenda![0].DoctorId, Is.EqualTo(own.DoctorId));
            Assert.That(agenda[0].PatientName, Is.Not.Empty);
        });
    }

    [Test]
    public async Task AppointmentEndpointsEnforceRoles()
    {
        var scenario = await CreateScenarioAsync();
        using var patient = await CreateAuthenticatedClientAsync(SystemRoles.Paciente, scenario.PatientEmail);
        using var doctor = await LoginAsync(scenario.DoctorEmail);
        using var anonymous = factory.CreateClient(new() { HandleCookies = false });

        var patientOnDoctorAgenda = await patient.GetAsync("/api/doctor/agenda");
        var doctorOnPatientAppointments = await doctor.GetAsync("/api/patient/appointments");
        var anonymousAccess = await anonymous.GetAsync("/api/patient/appointments");

        Assert.Multiple(() =>
        {
            Assert.That(patientOnDoctorAgenda.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(doctorOnPatientAppointments.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(anonymousAccess.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task ConcurrentBookingAllowsExactlyOneAppointment()
    {
        var scenario = await CreateScenarioAsync();
        using var first = await CreateAuthenticatedClientAsync(SystemRoles.Paciente, scenario.PatientEmail);
        using var second = await CreateAuthenticatedClientAsync(
            SystemRoles.Paciente,
            UniqueEmail("concurrente"));

        var responses = await Task.WhenAll(BookAsync(first, scenario), BookAsync(second, scenario));

        Assert.Multiple(() =>
        {
            Assert.That(responses.Count(item => item.StatusCode == HttpStatusCode.Created), Is.EqualTo(1));
            Assert.That(responses.Count(item => item.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(1));
        });
    }

    [Test]
    public void ModelDefinesFilteredUniqueIndexesForActiveBookings()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var entity = dbContext.Model.FindEntityType(typeof(Appointment));
        var indexes = entity!.GetIndexes().Where(index => index.IsUnique).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(indexes.Any(index =>
                index.Properties.Select(property => property.Name)
                    .SequenceEqual(new[] { nameof(Appointment.DoctorId), nameof(Appointment.StartsAt) })
                && index.GetFilter() == "[Status] IN (0, 3, 4)"), Is.True);
            Assert.That(indexes.Any(index =>
                index.Properties.Single().Name == nameof(Appointment.AvailabilityId)
                && index.GetFilter() == "[Status] IN (0, 3, 4)"), Is.True);
        });
    }

    private async Task<TestScenario> CreateScenarioAsync(DateTimeOffset? startsAt = null)
    {
        var patientEmail = UniqueEmail("paciente");
        var doctorEmail = UniqueEmail("medico");
        await factory.CreateUserAsync(patientEmail, ValidPassword, SystemRoles.Paciente);
        await factory.CreateUserAsync(doctorEmail, ValidPassword, SystemRoles.Medico);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var doctorUser = await dbContext.Users.SingleAsync(user => user.Email == doctorEmail);
        var doctor = await dbContext.Doctors.SingleAsync(item => item.UserId == doctorUser.Id);
        var specialty = new Specialty
        {
            Id = Guid.NewGuid(),
            Name = $"Especialidad {Guid.NewGuid():N}",
            NormalizedName = Guid.NewGuid().ToString("N").ToUpperInvariant(),
            IsActive = true
        };
        dbContext.Specialties.Add(specialty);
        dbContext.DoctorSpecialties.Add(new DoctorSpecialty
        {
            DoctorId = doctor.Id,
            SpecialtyId = specialty.Id
        });
        var start = startsAt ?? DateTimeOffset.UtcNow.AddDays(2);
        var availability = new DoctorAvailability
        {
            Id = Guid.NewGuid(),
            DoctorId = doctor.Id,
            StartsAt = start,
            EndsAt = start.AddMinutes(30),
            IsActive = true
        };
        dbContext.DoctorAvailabilities.Add(availability);
        await dbContext.SaveChangesAsync();

        return new TestScenario(
            patientEmail,
            doctorEmail,
            doctor.Id,
            specialty.Id,
            availability.Id);
    }

    private async Task<TestScenario> AddSlotAsync(
        TestScenario source,
        DateTimeOffset startsAt,
        string patientEmail)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var slot = new DoctorAvailability
        {
            Id = Guid.NewGuid(),
            DoctorId = source.DoctorId,
            StartsAt = startsAt,
            EndsAt = startsAt.AddMinutes(30),
            IsActive = true
        };
        dbContext.DoctorAvailabilities.Add(slot);
        await dbContext.SaveChangesAsync();
        return source with { PatientEmail = patientEmail, AvailabilityId = slot.Id };
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string role, string email)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        if (!await dbContext.Users.AnyAsync(user => user.Email == email))
        {
            await factory.CreateUserAsync(email, ValidPassword, role);
        }
        return await LoginAsync(email);
    }

    private async Task<HttpClient> LoginAsync(string email)
    {
        var client = factory.CreateClient(new() { HandleCookies = false });
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = email, Password = ValidPassword });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var cookie = response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }

    private static Task<HttpResponseMessage> BookAsync(HttpClient client, TestScenario scenario) =>
        client.PostAsJsonAsync(
            "/api/patient/appointments",
            new CreateAppointmentRequest
            {
                DoctorId = scenario.DoctorId,
                SpecialtyId = scenario.SpecialtyId,
                AvailabilityId = scenario.AvailabilityId
            });

    private static string UniqueEmail(string prefix) => $"{prefix}-{Guid.NewGuid():N}@nerqia.test";

    private sealed record TestScenario(
        string PatientEmail,
        string DoctorEmail,
        Guid DoctorId,
        Guid SpecialtyId,
        Guid AvailabilityId);
}
