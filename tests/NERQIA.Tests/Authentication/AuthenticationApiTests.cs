using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NERQIA.Application.Authentication;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Tests.Authentication;

public sealed class AuthenticationApiTests
{
    private const string ValidPassword = "Seguro#2026";
    private AuthenticationApiFactory factory = null!;

    [SetUp]
    public void SetUp() => factory = new AuthenticationApiFactory();

    [TearDown]
    public void TearDown() => factory.Dispose();

    [Test]
    public async Task RegisterCreatesPatientWithIdentityPasswordHash()
    {
        using var client = factory.CreateClient(new() { HandleCookies = false });
        var request = CreateRegistration("paciente@nerqia.test");

        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var user = await dbContext.Users.SingleAsync();
        var roles = await dbContext.UserRoles
            .Where(userRole => userRole.UserId == user.Id)
            .Join(dbContext.Roles, userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name)
            .ToListAsync();
        var passwordHasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher<ApplicationUser>>();

        Assert.Multiple(() =>
        {
            Assert.That(user.FirstName, Is.EqualTo("Ana"));
            Assert.That(user.LastName, Is.EqualTo("Pérez"));
            Assert.That(user.PasswordHash, Is.Not.Null.And.Not.EqualTo(ValidPassword));
            Assert.That(roles, Is.EquivalentTo(new[] { SystemRoles.Paciente }));
            Assert.That(
                passwordHasher.VerifyHashedPassword(user, user.PasswordHash!, ValidPassword),
                Is.Not.EqualTo(PasswordVerificationResult.Failed));
        });
    }

    [Test]
    public async Task RegisterRejectsDuplicateEmailAndInvalidData()
    {
        using var client = factory.CreateClient();
        var validRequest = CreateRegistration("duplicado@nerqia.test");
        var firstResponse = await client.PostAsJsonAsync("/api/auth/register", validRequest);

        var duplicateResponse = await client.PostAsJsonAsync("/api/auth/register", validRequest);
        var invalidResponse = await client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "",
            lastName = "",
            email = "correo-invalido",
            password = "débil",
            confirmPassword = "distinta"
        });
        var whitespaceNameResponse = await client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "  ",
            lastName = "Prueba",
            email = "espacios@nerqia.test",
            password = ValidPassword,
            confirmPassword = ValidPassword
        });

        Assert.Multiple(() =>
        {
            Assert.That(firstResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(duplicateResponse.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(invalidResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(whitespaceNameResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        });
    }

    [Test]
    public async Task PublicRegistrationCannotChoosePrivilegedRole()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            firstName = "Ana",
            lastName = "Pérez",
            email = "intruso@nerqia.test",
            phoneNumber = "+1 809 555 0101",
            password = ValidPassword,
            confirmPassword = ValidPassword,
            role = SystemRoles.Administrador
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        Assert.That(await dbContext.Users.AnyAsync(), Is.False);
    }

    [Test]
    public async Task ValidLoginProvidesProtectedAccessAndLogoutRevokesSession()
    {
        using var client = factory.CreateClient();
        var registration = await client.PostAsJsonAsync(
            "/api/auth/register",
            CreateRegistration("sesion@nerqia.test"));
        Assert.That(registration.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var login = await LoginAndSetCookieAsync(client, "sesion@nerqia.test");
        var currentUser = await client.GetAsync("/api/auth/me");
        var patientAccess = await client.GetAsync("/api/access/paciente");
        var adminAccess = await client.GetAsync("/api/access/administrador");
        var logout = await client.PostAsync("/api/auth/logout", null);
        var accessAfterLogout = await client.GetAsync("/api/auth/me");

        Assert.Multiple(() =>
        {
            Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(currentUser.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(patientAccess.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(adminAccess.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(logout.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(accessAfterLogout.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task InvalidLoginsUseTheSameSafeResponse()
    {
        using var client = factory.CreateClient();
        await factory.CreateUserAsync("existente@nerqia.test", ValidPassword, SystemRoles.Paciente);

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "existente@nerqia.test",
            Password = "Incorrecta#2026"
        });
        var unknownEmail = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "desconocido@nerqia.test",
            Password = "Incorrecta#2026"
        });

        Assert.Multiple(() =>
        {
            Assert.That(wrongPassword.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(unknownEmail.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
        Assert.That(
            await wrongPassword.Content.ReadAsStringAsync(),
            Is.EqualTo(await unknownEmail.Content.ReadAsStringAsync()));
    }

    [Test]
    public async Task AuthenticationRateLimiterRejectsTheEleventhRequest()
    {
        using var client = factory.CreateClient(new() { HandleCookies = false });
        var statuses = new List<HttpStatusCode>();

        for (var attempt = 0; attempt < 11; attempt++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
            {
                Email = $"limit-{attempt}@nerqia.test",
                Password = "Incorrecta#2026"
            });
            statuses.Add(response.StatusCode);
        }

        Assert.Multiple(() =>
        {
            Assert.That(statuses.Take(10), Is.All.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(statuses[10], Is.EqualTo(HttpStatusCode.TooManyRequests));
        });
    }

    [Test]
    public async Task ProtectedEndpointRejectsAnonymousRequests()
    {
        using var client = factory.CreateClient(new()
        {
            HandleCookies = false,
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/api/auth/me");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase(SystemRoles.Paciente, "/api/access/paciente", HttpStatusCode.OK)]
    [TestCase(SystemRoles.Paciente, "/api/access/medico", HttpStatusCode.Forbidden)]
    [TestCase(SystemRoles.Medico, "/api/access/medico", HttpStatusCode.OK)]
    [TestCase(SystemRoles.Medico, "/api/access/administrador", HttpStatusCode.Forbidden)]
    [TestCase(SystemRoles.Administrador, "/api/access/administrador", HttpStatusCode.OK)]
    [TestCase(SystemRoles.Administrador, "/api/access/paciente", HttpStatusCode.Forbidden)]
    public async Task RoleEndpointsEnforceExactRole(
        string role,
        string endpoint,
        HttpStatusCode expectedStatus)
    {
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@nerqia.test";
        await factory.CreateUserAsync(email, ValidPassword, role);
        using var client = factory.CreateClient(new() { HandleCookies = false });
        var login = await LoginAndSetCookieAsync(client, email);
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var response = await client.GetAsync(endpoint);

        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
    }

    private static RegisterRequest CreateRegistration(string email) => new()
    {
        FirstName = "Ana",
        LastName = "Pérez",
        Email = email,
        PhoneNumber = "+1 809 555 0101",
        Password = ValidPassword,
        ConfirmPassword = ValidPassword
    };

    private static async Task<HttpResponseMessage> LoginAndSetCookieAsync(
        HttpClient client,
        string email)
    {
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = ValidPassword
        });

        if (login.Headers.TryGetValues("Set-Cookie", out var values))
        {
            client.DefaultRequestHeaders.Remove("Cookie");
            client.DefaultRequestHeaders.Add("Cookie", values.Single().Split(';')[0]);
        }

        return login;
    }
}
