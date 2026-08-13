using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NERQIA.Application.Authentication;
using NERQIA.Application.MedicalCatalog;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;
using NERQIA.Tests.Authentication;

namespace NERQIA.Tests.MedicalCatalog;

public sealed class MedicalCatalogApiTests
{
    private const string ValidPassword = "Seguro#2026";
    private AuthenticationApiFactory factory = null!;

    [SetUp]
    public void SetUp() => factory = new AuthenticationApiFactory();

    [TearDown]
    public void TearDown() => factory.Dispose();

    [Test]
    public async Task AdministratorCreatesDoctorWithIdentityRoleAndSpecialty()
    {
        using var client = await CreateAuthenticatedClientAsync(SystemRoles.Administrador);
        var specialty = await CreateSpecialtyAsync(client, "Cardiología");

        var response = await client.PostAsJsonAsync(
            "/api/admin/doctors",
            CreateDoctor("medico@nerqia.test", specialty.Id));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var doctor = await response.Content.ReadFromJsonAsync<DoctorSummary>();
        Assert.That(doctor, Is.Not.Null);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var user = await dbContext.Users.SingleAsync(user => user.Email == "medico@nerqia.test");
        var roleName = await dbContext.UserRoles
            .Where(role => role.UserId == user.Id)
            .Join(dbContext.Roles, role => role.RoleId, role => role.Id, (_, role) => role.Name)
            .SingleAsync();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>();

        Assert.Multiple(() =>
        {
            Assert.That(doctor!.Specialties.Select(item => item.Name), Is.EquivalentTo(new[] { "Cardiología" }));
            Assert.That(roleName, Is.EqualTo(SystemRoles.Medico));
            Assert.That(user.PasswordHash, Is.Not.Null.And.Not.EqualTo(ValidPassword));
            Assert.That(
                passwordHasher.VerifyHashedPassword(user, user.PasswordHash!, ValidPassword),
                Is.Not.EqualTo(PasswordVerificationResult.Failed));
        });
    }

    [Test]
    public async Task DuplicateDoctorEmailIsRejected()
    {
        await factory.CreateUserAsync("existente@nerqia.test", ValidPassword, SystemRoles.Paciente);
        using var client = await CreateAuthenticatedClientAsync(SystemRoles.Administrador);

        var response = await client.PostAsJsonAsync(
            "/api/admin/doctors",
            CreateDoctor("existente@nerqia.test"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task AdministratorCanEditDeactivateAndReactivateDoctor()
    {
        using var client = await CreateAuthenticatedClientAsync(SystemRoles.Administrador);
        var creation = await client.PostAsJsonAsync(
            "/api/admin/doctors",
            CreateDoctor("ciclo-medico@nerqia.test"));
        var doctor = await creation.Content.ReadFromJsonAsync<DoctorSummary>();

        var update = await client.PutAsJsonAsync(
            $"/api/admin/doctors/{doctor!.Id}",
            new UpdateDoctorRequest
            {
                FirstName = "Carlos",
                LastName = "Actualizado",
                Email = doctor.Email,
                PhoneNumber = "+1 809 555 0190"
            });
        var deactivation = await client.PatchAsJsonAsync(
            $"/api/admin/doctors/{doctor.Id}/status",
            new ChangeActiveStatusRequest { IsActive = false });
        var reactivation = await client.PatchAsJsonAsync(
            $"/api/admin/doctors/{doctor.Id}/status",
            new ChangeActiveStatusRequest { IsActive = true });
        var result = await reactivation.Content.ReadFromJsonAsync<DoctorSummary>();

        Assert.Multiple(() =>
        {
            Assert.That(update.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(deactivation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(reactivation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(result!.FirstName, Is.EqualTo("Carlos"));
            Assert.That(result.LastName, Is.EqualTo("Actualizado"));
            Assert.That(result.IsActive, Is.True);
        });
    }

    [Test]
    public async Task NonAdministratorCannotCreateDoctorsOrSpecialties()
    {
        using var client = await CreateAuthenticatedClientAsync(SystemRoles.Paciente);

        var doctorResponse = await client.PostAsJsonAsync(
            "/api/admin/doctors",
            CreateDoctor("prohibido@nerqia.test"));
        var specialtyResponse = await client.PostAsJsonAsync(
            "/api/admin/specialties",
            new CreateSpecialtyRequest { Name = "Neurología" });

        Assert.Multiple(() =>
        {
            Assert.That(doctorResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(specialtyResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        });
    }

    [Test]
    public async Task DeactivatedDoctorCannotLoginAndExistingSessionIsRevoked()
    {
        using var adminClient = await CreateAuthenticatedClientAsync(SystemRoles.Administrador);
        var creation = await adminClient.PostAsJsonAsync(
            "/api/admin/doctors",
            CreateDoctor("inactivo@nerqia.test"));
        var doctor = await creation.Content.ReadFromJsonAsync<DoctorSummary>();
        Assert.That(doctor, Is.Not.Null);

        using var doctorClient = factory.CreateClient(new() { HandleCookies = false });
        var firstLogin = await LoginAndSetCookieAsync(doctorClient, "inactivo@nerqia.test");
        var deactivation = await adminClient.PatchAsJsonAsync(
            $"/api/admin/doctors/{doctor!.Id}/status",
            new ChangeActiveStatusRequest { IsActive = false });
        var existingSessionAccess = await doctorClient.GetAsync("/api/auth/me");
        var secondLogin = await doctorClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = "inactivo@nerqia.test", Password = ValidPassword });

        Assert.Multiple(() =>
        {
            Assert.That(firstLogin.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(deactivation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(existingSessionAccess.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(secondLogin.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task ValidSpecialtyIsCreatedAndDuplicateNameIsRejectedCaseInsensitively()
    {
        using var client = await CreateAuthenticatedClientAsync(SystemRoles.Administrador);

        var first = await client.PostAsJsonAsync(
            "/api/admin/specialties",
            new CreateSpecialtyRequest { Name = "Pediatría" });
        var duplicate = await client.PostAsJsonAsync(
            "/api/admin/specialties",
            new CreateSpecialtyRequest { Name = "  pediatría  " });

        Assert.Multiple(() =>
        {
            Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        });
    }

    [Test]
    public async Task AdministratorCanEditDeactivateAndReactivateSpecialty()
    {
        using var client = await CreateAuthenticatedClientAsync(SystemRoles.Administrador);
        var specialty = await CreateSpecialtyAsync(client, "Medicina familiar");

        var update = await client.PutAsJsonAsync(
            $"/api/admin/specialties/{specialty.Id}",
            new UpdateSpecialtyRequest { Name = "Medicina general" });
        var deactivation = await client.PatchAsJsonAsync(
            $"/api/admin/specialties/{specialty.Id}/status",
            new ChangeActiveStatusRequest { IsActive = false });
        var reactivation = await client.PatchAsJsonAsync(
            $"/api/admin/specialties/{specialty.Id}/status",
            new ChangeActiveStatusRequest { IsActive = true });
        var result = await reactivation.Content.ReadFromJsonAsync<SpecialtySummary>();

        Assert.Multiple(() =>
        {
            Assert.That(update.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(deactivation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(reactivation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(result!.Name, Is.EqualTo("Medicina general"));
            Assert.That(result.IsActive, Is.True);
        });
    }

    [Test]
    public async Task SpecialtyCanBeAssociatedToDoctor()
    {
        using var client = await CreateAuthenticatedClientAsync(SystemRoles.Administrador);
        var specialty = await CreateSpecialtyAsync(client, "Dermatología");
        var creation = await client.PostAsJsonAsync(
            "/api/admin/doctors",
            CreateDoctor("asociado@nerqia.test"));
        var doctor = await creation.Content.ReadFromJsonAsync<DoctorSummary>();

        var update = await client.PutAsJsonAsync(
            $"/api/admin/doctors/{doctor!.Id}",
            new UpdateDoctorRequest
            {
                FirstName = doctor.FirstName,
                LastName = doctor.LastName,
                Email = doctor.Email,
                PhoneNumber = doctor.PhoneNumber!,
                SpecialtyIds = [specialty.Id]
            });
        var updatedDoctor = await update.Content.ReadFromJsonAsync<DoctorSummary>();

        Assert.Multiple(() =>
        {
            Assert.That(update.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(updatedDoctor!.Specialties.Select(item => item.Id), Is.EquivalentTo(new[] { specialty.Id }));
        });
    }

    [Test]
    public async Task InactiveSpecialtyCannotBeUsedForNewAssignmentsButExistingRelationRemains()
    {
        using var client = await CreateAuthenticatedClientAsync(SystemRoles.Administrador);
        var specialty = await CreateSpecialtyAsync(client, "Oftalmología");
        var firstCreation = await client.PostAsJsonAsync(
            "/api/admin/doctors",
            CreateDoctor("primero@nerqia.test", specialty.Id));
        var firstDoctor = await firstCreation.Content.ReadFromJsonAsync<DoctorSummary>();

        var deactivation = await client.PatchAsJsonAsync(
            $"/api/admin/specialties/{specialty.Id}/status",
            new ChangeActiveStatusRequest { IsActive = false });
        var secondCreation = await client.PostAsJsonAsync(
            "/api/admin/doctors",
            CreateDoctor("segundo@nerqia.test", specialty.Id));
        var persistedDoctor = await client.GetFromJsonAsync<DoctorSummary>(
            $"/api/admin/doctors/{firstDoctor!.Id}");

        Assert.Multiple(() =>
        {
            Assert.That(deactivation.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(secondCreation.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(persistedDoctor!.Specialties.Single().IsActive, Is.False);
        });
    }

    [TestCase("/api/admin/doctors")]
    [TestCase("/api/admin/specialties")]
    public async Task AdministrativeEndpointsRejectAnonymousRequests(string path)
    {
        using var client = factory.CreateClient(new()
        {
            HandleCookies = false,
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync(path);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string role)
    {
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@nerqia.test";
        await factory.CreateUserAsync(email, ValidPassword, role);
        var client = factory.CreateClient(new() { HandleCookies = false });
        var login = await LoginAndSetCookieAsync(client, email);
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return client;
    }

    private static async Task<HttpResponseMessage> LoginAndSetCookieAsync(HttpClient client, string email)
    {
        var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = email, Password = ValidPassword });
        if (login.Headers.TryGetValues("Set-Cookie", out var values))
        {
            client.DefaultRequestHeaders.Remove("Cookie");
            client.DefaultRequestHeaders.Add("Cookie", values.Single().Split(';')[0]);
        }

        return login;
    }

    private static async Task<SpecialtySummary> CreateSpecialtyAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync(
            "/api/admin/specialties",
            new CreateSpecialtyRequest { Name = name });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        return (await response.Content.ReadFromJsonAsync<SpecialtySummary>())!;
    }

    private static CreateDoctorRequest CreateDoctor(string email, params Guid[] specialtyIds) => new()
    {
        FirstName = "María",
        LastName = "Rodríguez",
        Email = email,
        PhoneNumber = "+1 809 555 0144",
        Password = ValidPassword,
        ConfirmPassword = ValidPassword,
        SpecialtyIds = specialtyIds
    };
}
