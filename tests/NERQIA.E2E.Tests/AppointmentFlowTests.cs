using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NERQIA.Application.Authentication;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Appointments;
using NERQIA.Infrastructure.Identity;
using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;

namespace NERQIA.E2E.Tests;

[NonParallelizable]
public sealed class AppointmentFlowTests
{
    private const string Password = "Agenda#2026";
    private IWebDriver driver = null!;
    private WebDriverWait wait = null!;
    private string baseUrl = null!;
    private string connectionString = null!;
    private string patientEmail = null!;
    private string doctorEmail = null!;
    private string receptionEmail = null!;
    private string adminEmail = null!;
    private string specialtyName = null!;
    private string availabilityDate = null!;
    private Process? apiProcess;
    private Process? webProcess;

    [OneTimeSetUp]
    public async Task StartLocalServersWhenRequested()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("NERQIA_E2E_MANAGE_SERVERS"),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var repositoryRoot = Path.GetFullPath(
            Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", ".."));
        apiProcess = StartProcess(
            "dotnet",
            "run --no-build -c Release",
            Path.Combine(repositoryRoot, "backend", "NERQIA.Api"),
            new Dictionary<string, string>
            {
                ["Jwt__Key"] = "NERQIA-local-validation-key-2026-at-least-32-characters",
                ["ASPNETCORE_ENVIRONMENT"] = "Development",
                ["ASPNETCORE_URLS"] = "http://localhost:5080",
                ["RateLimiting__AuthenticationPermitLimit"] = "100"
            });
        webProcess = StartProcess(
            "node",
            "node_modules/next/dist/bin/next start -p 3100",
            Path.Combine(repositoryRoot, "frontend"),
            new Dictionary<string, string>());

        await WaitForUrlAsync("http://localhost:5080/api/health");
        await WaitForUrlAsync("http://localhost:3100/login");
    }

    [OneTimeTearDown]
    public async Task StopLocalServers()
    {
        await CleanupTestDataAsync();
        StopProcess(webProcess);
        StopProcess(apiProcess);
        webProcess?.Dispose();
        apiProcess?.Dispose();
    }

    [SetUp]
    public async Task SetUp()
    {
        baseUrl = Environment.GetEnvironmentVariable("NERQIA_E2E_BASE_URL") ?? string.Empty;
        connectionString = Environment.GetEnvironmentVariable("NERQIA_E2E_DB_CONNECTION") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Ignore("Set NERQIA_E2E_BASE_URL and NERQIA_E2E_DB_CONNECTION to execute appointment browser tests.");
        }

        var suffix = Guid.NewGuid().ToString("N")[..8];
        patientEmail = $"appointment-e2e-patient-{suffix}@nerqia.test";
        doctorEmail = $"appointment-e2e-doctor-{suffix}@nerqia.test";
        receptionEmail = $"appointment-e2e-reception-{suffix}@nerqia.test";
        adminEmail = $"appointment-e2e-admin-{suffix}@nerqia.test";
        specialtyName = $"Especialidad agenda {suffix}";
        await CreateScenarioAsync();

        var options = new EdgeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--no-first-run");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--window-size=1440,1100");
        driver = new EdgeDriver(options);
        wait = new WebDriverWait(driver, TimeSpan.FromSeconds(25));
    }

    [TearDown]
    public void TearDown()
    {
        driver?.Quit();
        driver?.Dispose();
    }

    [Test]
    public async Task PatientBooksAndCancelsWhileDoctorSeesOnlyOwnAgenda()
    {
        Login(patientEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        wait.Until(current => current.FindElement(By.LinkText("Gestionar mis citas"))).Click();
        wait.Until(current => current.Url.Contains("/citas", StringComparison.Ordinal));

        wait.Until(current =>
        {
            var select = new SelectElement(current.FindElement(By.TagName("select")));
            return select.Options.Any(option => option.Text == specialtyName)
                || current.FindElements(By.CssSelector("[role='alert']")).Count > 0;
        });
        var specialtySelect = new SelectElement(driver.FindElement(By.TagName("select")));
        var alertText = string.Join(" | ", driver.FindElements(By.CssSelector("[role='alert']")).Select(element => element.Text));
        Assert.That(
            specialtySelect.Options.Any(option => option.Text == specialtyName),
            Is.True,
            $"La especialidad no se cargó. Mensaje visible: {alertText}");
        specialtySelect.SelectByText(specialtyName);
        SetBookingDate();
        wait.Until(current => current.FindElement(By.XPath("//button[contains(., 'Elena E2E')]")).Displayed);
        driver.FindElement(By.XPath("//button[contains(., 'Elena E2E')]")).Click();
        var slot = wait.Until(current => current.FindElement(By.XPath(
            "//h3[normalize-space()='Horarios disponibles']/following-sibling::div[1]//button")));
        slot.Click();
        driver.FindElement(By.XPath("//button[normalize-space()='Confirmar reserva']")).Click();
        wait.Until(current => current.PageSource.Contains("Cita reservada correctamente", StringComparison.Ordinal));
        wait.Until(current => current.FindElement(By.XPath("//article[contains(., 'Programada')]")));
        CaptureScreenshot("citas-paciente-desktop");

        driver.FindElement(By.XPath("//button[normalize-space()='Cancelar cita']")).Click();
        var modal = wait.Until(current => current.FindElement(By.CssSelector("section[role='dialog']")));
        Assert.That(modal.Text, Does.Contain("Elena E2E"));
        modal.FindElement(By.XPath(".//button[normalize-space()='Cancelar cita']")).Click();
        wait.Until(current => current.PageSource.Contains("Cita cancelada correctamente", StringComparison.Ordinal));
        wait.Until(current => current.FindElement(By.XPath("//article[contains(., 'Cancelada')]")));

        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();
        Login(doctorEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        wait.Until(current => current.FindElement(By.LinkText("Abrir mi agenda"))).Click();
        wait.Until(current => current.Url.Contains("/agenda", StringComparison.Ordinal));
        wait.Until(current => current.PageSource.Contains("Paciente E2E", StringComparison.Ordinal));
        Assert.That(driver.PageSource, Does.Contain("Cancelada"));
        CaptureScreenshot("agenda-medica-desktop");

        await using var dbContext = CreateDbContext();
        var patientId = await dbContext.Users
            .Where(user => user.Email == patientEmail)
            .Select(user => user.Id)
            .SingleAsync();
        var appointment = await dbContext.Appointments.SingleAsync(item =>
            item.PatientUserId == patientId);
        Assert.Multiple(() =>
        {
            Assert.That(appointment.Status, Is.EqualTo(AppointmentStatus.Cancelada));
            Assert.That(appointment.CancelledAt, Is.Not.Null);
            Assert.That(dbContext.OutboxMessages.Any(message => message.Payload.Contains(appointment.Id.ToString())), Is.True);
        });
    }

    [Test]
    public void AppointmentExperiencesDoNotOverflowOnMobile()
    {
        Login(patientEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Manage().Window.Size = new System.Drawing.Size(390, 844);
        driver.Navigate().GoToUrl($"{baseUrl}/citas");
        wait.Until(current => current.FindElement(By.CssSelector("h1")));

        var patientOverflow = HasHorizontalOverflow();
        CaptureScreenshot("citas-paciente-mobile");
        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();
        Login(doctorEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Navigate().GoToUrl($"{baseUrl}/agenda");
        wait.Until(current => current.FindElement(By.CssSelector("h1")));
        var doctorOverflow = HasHorizontalOverflow();
        CaptureScreenshot("agenda-medica-mobile");

        Assert.Multiple(() =>
        {
            Assert.That(patientOverflow, Is.False);
            Assert.That(doctorOverflow, Is.False);
        });
    }

    [Test]
    public async Task ReceptionCheckInDoctorConsultationAndPatientHistoryFlow()
    {
        BookCurrentAppointment();
        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();

        Login(receptionEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        var receptionApi = FetchApi($"/api/reception/appointments?date={DateTimeOffset.Now:yyyy-MM-dd}&search={Uri.EscapeDataString(patientEmail)}");
        Assert.That(receptionApi.Status, Is.EqualTo(200), receptionApi.Body);
        Assert.That(receptionApi.Body, Does.Contain(patientEmail), receptionApi.Body);
        wait.Until(current => current.FindElement(By.LinkText("Abrir recepción"))).Click();
        wait.Until(current => current.Url.Contains("/recepcion", StringComparison.Ordinal));
        Fill("reception-search", patientEmail);
        driver.FindElement(By.XPath("//button[normalize-space()='Buscar']")).Click();
        wait.Until(current => current.FindElement(By.XPath("//button[normalize-space()='Marcar Presente']"))).Click();
        wait.Until(current => current.PageSource.Contains("fue marcado como Presente", StringComparison.Ordinal));
        CaptureScreenshot("recepcion-check-in-desktop");
        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();

        Login(doctorEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Navigate().GoToUrl($"{baseUrl}/agenda");
        wait.Until(current => current.PageSource.Contains("Paciente E2E", StringComparison.Ordinal));
        driver.FindElement(By.XPath("//button[normalize-space()='Iniciar consulta']")).Click();
        wait.Until(current => current.PageSource.Contains("está en curso", StringComparison.Ordinal));
        driver.FindElement(By.XPath("//button[normalize-space()='Completar consulta']")).Click();
        wait.Until(current => current.FindElement(By.CssSelector("section[role='dialog']")));
        Fill("diagnosis", "Diagnóstico E2E ficticio");
        Fill("observations", "Observaciones E2E ficticias");
        Fill("instructions", "Indicaciones E2E ficticias");
        driver.FindElement(By.CssSelector("section[role='dialog'] button[type='submit']")).Click();
        wait.Until(current => current.PageSource.Contains("consulta fue completada", StringComparison.Ordinal));
        CaptureScreenshot("consulta-medica-completada");
        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();

        Login(patientEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Navigate().GoToUrl($"{baseUrl}/historial");
        wait.Until(current => current.PageSource.Contains("Diagnóstico E2E ficticio", StringComparison.Ordinal));
        CaptureScreenshot("historial-paciente-desktop");

        await using var dbContext = CreateDbContext();
        var patientId = await dbContext.Users
            .Where(user => user.Email == patientEmail)
            .Select(user => user.Id)
            .SingleAsync();
        var consultation = await dbContext.Consultations.SingleAsync(item => item.PatientUserId == patientId);
        Assert.That(consultation.Diagnosis, Is.EqualTo("Diagnóstico E2E ficticio"));
    }

    [Test]
    public void ReceptionInsuranceAndAdminExperiencesAreResponsive()
    {
        driver.Manage().Window.Size = new System.Drawing.Size(390, 844);
        Login(receptionEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Navigate().GoToUrl($"{baseUrl}/recepcion");
        wait.Until(current => current.FindElement(By.CssSelector("h1")));
        var receptionOverflow = HasHorizontalOverflow();
        CaptureScreenshot("recepcion-mobile");
        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();

        Login(patientEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        var insuranceApi = FetchApi("/api/patient/insurance");
        Assert.That(insuranceApi.Status, Is.EqualTo(200), insuranceApi.Body);
        driver.Navigate().GoToUrl($"{baseUrl}/seguro");
        wait.Until(current => current.FindElement(By.CssSelector("h1")));
        var insuranceText = wait.Until(current =>
        {
            var bodyText = current.FindElement(By.TagName("body")).Text;
            return bodyText.Contains("Plan E2E", StringComparison.Ordinal)
                   || bodyText.Contains("No tienes una afiliaci", StringComparison.Ordinal)
                   || bodyText.Contains("No fue posible", StringComparison.Ordinal)
                ? bodyText
                : null;
        });
        var insuranceOverflow = HasHorizontalOverflow();
        CaptureScreenshot("ars-paciente-mobile");
        Assert.That(insuranceText, Does.Contain("Plan E2E"), insuranceText);
        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();

        Login(adminEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Navigate().GoToUrl($"{baseUrl}/admin");
        wait.Until(current => current.PageSource.Contains("Usuarios activos", StringComparison.Ordinal));
        var adminOverflow = HasHorizontalOverflow();
        CaptureScreenshot("administracion-mobile");

        Assert.Multiple(() =>
        {
            Assert.That(receptionOverflow, Is.False);
            Assert.That(insuranceOverflow, Is.False);
            Assert.That(adminOverflow, Is.False);
        });
    }

    [Test]
    public void BrowserRoleGuardsRejectCrossRoleRoutes()
    {
        Login(patientEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Navigate().GoToUrl($"{baseUrl}/recepcion");
        wait.Until(current => current.Url.EndsWith("/inicio", StringComparison.Ordinal));
        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();

        Login(receptionEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Navigate().GoToUrl($"{baseUrl}/historial");
        wait.Until(current => current.Url.EndsWith("/inicio", StringComparison.Ordinal));

        Assert.That(driver.PageSource, Does.Not.Contain("Tu información de salud"));
    }

    [Test]
    public async Task SqlServerReturnsTheActiveBookingCatalog()
    {
        await using var dbContext = CreateDbContext();
        var service = new AppointmentService(dbContext, TimeProvider.System);

        var specialties = await service.GetBookingSpecialtiesAsync();
        var patientId = await dbContext.Users
            .Where(user => user.Email == patientEmail)
            .Select(user => user.Id)
            .SingleAsync();
        var appointments = await service.GetPatientAppointmentsAsync(patientId);

        Assert.Multiple(() =>
        {
            Assert.That(specialties.Select(item => item.Name), Does.Contain(specialtyName));
            Assert.That(appointments, Is.Empty);
        });
    }

    private bool HasHorizontalOverflow() =>
        ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.documentElement.scrollWidth > document.documentElement.clientWidth;") is true;

    private (long Status, string Body) FetchApi(string path)
    {
        var rawResult = ((IJavaScriptExecutor)driver).ExecuteAsyncScript(
            """
            const path = arguments[0];
            const done = arguments[arguments.length - 1];
            fetch(`http://localhost:5080${path}`, { credentials: "include", headers: { Accept: "application/json" } })
              .then(async response => done({ status: response.status, body: await response.text() }))
              .catch(error => done({ status: 0, body: String(error) }));
            """,
            path);
        if (rawResult is not Dictionary<string, object> result)
        {
            throw new InvalidOperationException("El navegador no devolvió el diagnóstico esperado de la API.");
        }
        return (Convert.ToInt64(result["status"]), result["body"]?.ToString() ?? string.Empty);
    }

    private void SetBookingDate()
    {
        var input = driver.FindElement(By.CssSelector("input[type='date']"));
        ((IJavaScriptExecutor)driver).ExecuteScript(
            """
            const input = arguments[0];
            const value = arguments[1];
            const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, "value").set;
            setter.call(input, value);
            input.dispatchEvent(new Event("input", { bubbles: true }));
            input.dispatchEvent(new Event("change", { bubbles: true }));
            """,
            input,
            availabilityDate);
    }

    private void BookCurrentAppointment()
    {
        Login(patientEmail);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Navigate().GoToUrl($"{baseUrl}/citas");
        wait.Until(current =>
        {
            var select = new SelectElement(current.FindElement(By.TagName("select")));
            return select.Options.Any(option => option.Text == specialtyName);
        });
        new SelectElement(driver.FindElement(By.TagName("select"))).SelectByText(specialtyName);
        SetBookingDate();
        wait.Until(current => current.FindElement(By.XPath("//button[contains(., 'Elena E2E')]"))).Click();
        wait.Until(current => current.FindElement(By.XPath(
            "//h3[normalize-space()='Horarios disponibles']/following-sibling::div[1]//button"))).Click();
        driver.FindElement(By.XPath("//button[normalize-space()='Confirmar reserva']")).Click();
        wait.Until(current => current.PageSource.Contains("Cita reservada correctamente", StringComparison.Ordinal));
    }

    private void CaptureScreenshot(string name)
    {
        var directory = Environment.GetEnvironmentVariable("NERQIA_E2E_SCREENSHOT_DIR");
        if (string.IsNullOrWhiteSpace(directory) || driver is not ITakesScreenshot screenshotDriver)
        {
            return;
        }
        Directory.CreateDirectory(directory);
        screenshotDriver.GetScreenshot().SaveAsFile(Path.Combine(directory, $"{name}.png"));
    }

    private void Login(string email)
    {
        driver.Navigate().GoToUrl($"{baseUrl}/login");
        Fill("email", email);
        Fill("password", Password);
        driver.FindElement(By.CssSelector("button[type='submit']")).Click();
    }

    private void Fill(string id, string value)
    {
        var field = wait.Until(current => current.FindElement(By.Id(id)));
        field.Clear();
        field.SendKeys(value);
    }

    private async Task CreateScenarioAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<NerqiaDbContext>(options => options.UseSqlServer(connectionString));
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = AuthenticationConstants.PasswordMinimumLength;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<NerqiaDbContext>();

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var patient = await CreateUserAsync(userManager, patientEmail, "Paciente", "E2E", SystemRoles.Paciente);
        var doctorUser = await CreateUserAsync(userManager, doctorEmail, "Elena", "E2E", SystemRoles.Medico);
        await CreateUserAsync(userManager, receptionEmail, "Recepción", "E2E", SystemRoles.Recepcionista);
        await CreateUserAsync(userManager, adminEmail, "Admin", "E2E", SystemRoles.Administrador);
        patient.PhoneNumber = "+18095550101";
        var patientUpdate = await userManager.UpdateAsync(patient);
        Assert.That(patientUpdate.Succeeded, Is.True);
        var doctor = new Doctor { Id = Guid.NewGuid(), UserId = doctorUser.Id, IsActive = true };
        var specialty = new Specialty
        {
            Id = Guid.NewGuid(),
            Name = specialtyName,
            NormalizedName = specialtyName.ToUpperInvariant(),
            IsActive = true
        };
        var start = DateTimeOffset.Now.AddMinutes(30);
        availabilityDate = start.ToString("yyyy-MM-dd");
        dbContext.Doctors.Add(doctor);
        dbContext.Specialties.Add(specialty);
        dbContext.DoctorSpecialties.Add(new DoctorSpecialty
        {
            DoctorId = doctor.Id,
            SpecialtyId = specialty.Id
        });
        dbContext.DoctorAvailabilities.Add(new DoctorAvailability
        {
            Id = Guid.NewGuid(),
            DoctorId = doctor.Id,
            StartsAt = start,
            EndsAt = start.AddMinutes(30),
            IsActive = true
        });
        var arsProvider = new ArsProvider
        {
            Id = Guid.NewGuid(),
            Name = $"ARS E2E {specialtyName}",
            NormalizedName = $"ARS E2E {specialtyName}".ToUpperInvariant(),
            IsActive = true,
            IsSimulated = true
        };
        var arsPlan = new ArsPlan
        {
            Id = Guid.NewGuid(),
            ArsProviderId = arsProvider.Id,
            Name = "Plan E2E",
            NormalizedName = "PLAN E2E",
            CoveragePercentage = 80,
            Copay = 500,
            RequiresAuthorization = true,
            IsActive = true
        };
        dbContext.ArsProviders.Add(arsProvider);
        dbContext.ArsPlans.Add(arsPlan);
        dbContext.PatientInsurances.Add(new PatientInsurance
        {
            Id = Guid.NewGuid(),
            PatientUserId = patient.Id,
            ArsPlanId = arsPlan.Id,
            AffiliateNumber = $"E2E-{Guid.NewGuid():N}",
            MembershipStatus = InsuranceMembershipStatus.Activa,
            AuthorizationStatus = InsuranceAuthorizationStatus.Autorizada,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string firstName,
        string lastName,
        string role)
    {
        var user = new ApplicationUser
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            UserName = email
        };
        var creation = await userManager.CreateAsync(user, Password);
        Assert.That(creation.Succeeded, Is.True, string.Join("; ", creation.Errors.Select(error => error.Description)));
        var assignment = await userManager.AddToRoleAsync(user, role);
        Assert.That(assignment.Succeeded, Is.True, string.Join("; ", assignment.Errors.Select(error => error.Description)));
        return user;
    }

    private NerqiaDbContext CreateDbContext() => new(
        new DbContextOptionsBuilder<NerqiaDbContext>()
            .UseSqlServer(connectionString)
            .Options);

    private async Task CleanupTestDataAsync()
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        await using var dbContext = CreateDbContext();
        var users = await dbContext.Users
            .Where(user => user.Email != null && user.Email.StartsWith("appointment-e2e-"))
            .ToListAsync();
        var userIds = users.Select(user => user.Id).ToHashSet();
        var appointments = await dbContext.Appointments
            .Where(appointment => userIds.Contains(appointment.PatientUserId))
            .ToListAsync();
        var consultations = await dbContext.Consultations
            .Where(consultation => userIds.Contains(consultation.PatientUserId))
            .ToListAsync();
        var insurances = await dbContext.PatientInsurances
            .Where(insurance => userIds.Contains(insurance.PatientUserId))
            .ToListAsync();
        var planIds = insurances.Select(insurance => insurance.ArsPlanId).ToHashSet();
        var plans = await dbContext.ArsPlans.Where(plan => planIds.Contains(plan.Id)).ToListAsync();
        var providerIds = plans.Select(plan => plan.ArsProviderId).ToHashSet();
        var providers = await dbContext.ArsProviders
            .Where(provider => providerIds.Contains(provider.Id))
            .ToListAsync();
        var appointmentIds = appointments.Select(appointment => appointment.Id.ToString()).ToArray();
        var outboxCandidates = await dbContext.OutboxMessages.ToListAsync();
        var outbox = outboxCandidates
            .Where(message => appointmentIds.Any(id => message.Payload.Contains(id, StringComparison.Ordinal)))
            .ToArray();
        var doctors = await dbContext.Doctors.Where(doctor => userIds.Contains(doctor.UserId)).ToListAsync();
        var doctorIds = doctors.Select(doctor => doctor.Id).ToHashSet();
        var availability = await dbContext.DoctorAvailabilities
            .Where(slot => doctorIds.Contains(slot.DoctorId))
            .ToListAsync();
        var links = await dbContext.DoctorSpecialties
            .Where(link => doctorIds.Contains(link.DoctorId))
            .ToListAsync();
        var specialtyIds = links.Select(link => link.SpecialtyId).ToHashSet();
        var specialties = await dbContext.Specialties
            .Where(specialty => specialtyIds.Contains(specialty.Id))
            .ToListAsync();

        dbContext.Consultations.RemoveRange(consultations);
        dbContext.PatientInsurances.RemoveRange(insurances);
        dbContext.OutboxMessages.RemoveRange(outbox);
        dbContext.Appointments.RemoveRange(appointments);
        dbContext.DoctorAvailabilities.RemoveRange(availability);
        dbContext.DoctorSpecialties.RemoveRange(links);
        dbContext.Doctors.RemoveRange(doctors);
        dbContext.Specialties.RemoveRange(specialties);
        dbContext.ArsPlans.RemoveRange(plans);
        dbContext.ArsProviders.RemoveRange(providers);
        dbContext.Users.RemoveRange(users);
        await dbContext.SaveChangesAsync();
    }

    private static Process StartProcess(
        string fileName,
        string arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string> environment)
    {
        var startInfo = new ProcessStartInfo(fileName, arguments)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var variable in environment)
        {
            startInfo.Environment[variable.Key] = variable.Value;
        }
        return Process.Start(startInfo)
            ?? throw new InvalidOperationException($"No fue posible iniciar {fileName}.");
    }

    private static async Task WaitForUrlAsync(string url)
    {
        using var client = new HttpClient();
        var deadline = DateTimeOffset.UtcNow.AddSeconds(60);
        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                using var response = await client.GetAsync(url);
                if (response.IsSuccessStatusCode) return;
            }
            catch (HttpRequestException)
            {
                // The local process is still starting.
            }
            await Task.Delay(500);
        }
        throw new TimeoutException($"El servicio no estuvo disponible: {url}");
    }

    private static void StopProcess(Process? process)
    {
        if (process is null || process.HasExited) return;
        process.Kill(entireProcessTree: true);
        process.WaitForExit(TimeSpan.FromSeconds(10));
    }
}
