using Microsoft.AspNetCore.Identity;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NERQIA.Application.Authentication;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;
using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;

namespace NERQIA.E2E.Tests;

[NonParallelizable]
public sealed class MedicalCatalogFlowTests
{
    private const string AdminPassword = "Administrador#2026";
    private IWebDriver driver = null!;
    private WebDriverWait wait = null!;
    private string baseUrl = null!;
    private string adminEmail = null!;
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
        var connectionString = Environment.GetEnvironmentVariable("NERQIA_E2E_DB_CONNECTION") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Ignore("Set NERQIA_E2E_BASE_URL and NERQIA_E2E_DB_CONNECTION to execute catalog browser tests.");
        }

        adminEmail = $"admin-e2e-{Guid.NewGuid():N}@nerqia.test";
        await CreateAdministratorAsync(connectionString);

        var options = new EdgeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--no-first-run");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--window-size=1440,1000");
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
    public void AdministratorCreatesSpecialtyAndDoctorThenDisabledDoctorCannotLogin()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var specialtyName = $"Especialidad E2E {suffix}";
        var doctorEmail = $"medico-e2e-{suffix}@nerqia.test";

        Login(adminEmail, AdminPassword);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        wait.Until(current => current.FindElement(By.LinkText("Abrir administración"))).Click();
        wait.Until(current => current.Url.EndsWith("/admin", StringComparison.Ordinal));
        wait.Until(current => current.FindElement(By.LinkText("Médicos"))).Click();
        wait.Until(current => current.Url.Contains("/admin/medicos", StringComparison.Ordinal));

        wait.Until(current => current.FindElement(By.LinkText("Especialidades"))).Click();
        wait.Until(current => current.Url.Contains("/admin/especialidades", StringComparison.Ordinal));
        wait.Until(current => current.FindElement(
            By.XPath("//button[normalize-space()='Crear especialidad']"))).Click();
        Fill("specialtyName", specialtyName);
        driver.FindElement(By.XPath("//button[normalize-space()='Guardar especialidad']")).Click();
        wait.Until(current => current.PageSource.Contains(specialtyName, StringComparison.Ordinal));

        wait.Until(current => current.FindElement(By.LinkText("Médicos"))).Click();
        wait.Until(current => current.Url.Contains("/admin/medicos", StringComparison.Ordinal));
        wait.Until(current => current.FindElement(
            By.XPath("//button[normalize-space()='Crear médico']"))).Click();
        Fill("firstName", "Elena");
        Fill("lastName", "Prueba E2E");
        Fill("doctorEmail", doctorEmail);
        Fill("phoneNumber", "8095550199");
        Fill("doctorPassword", "Medico#2026");
        Fill("doctorConfirmPassword", "Medico#2026");
        driver.FindElement(By.XPath($"//label[contains(., '{specialtyName}')]//input")).Click();
        driver.FindElement(By.XPath("//button[normalize-space()='Guardar médico']")).Click();

        wait.Until(current => current.PageSource.Contains(doctorEmail, StringComparison.Ordinal));
        var row = wait.Until(current => current.FindElement(
            By.XPath($"//tr[contains(., '{doctorEmail}')]")));
        row.FindElement(By.XPath(".//button[normalize-space()='Desactivar']")).Click();
        wait.Until(current => current.FindElement(
            By.XPath("//section[@role='dialog']//button[normalize-space()='Desactivar']"))).Click();
        wait.Until(current => current.PageSource.Contains(
            "Médico desactivado. Su acceso y nuevas asignaciones quedaron bloqueados.",
            StringComparison.Ordinal));
        CaptureScreenshot("catalogo-medicos-desktop");

        driver.FindElement(By.XPath("//button[normalize-space()='Cerrar sesión']")).Click();
        wait.Until(current => current.Url.EndsWith("/login", StringComparison.Ordinal));
        Login(doctorEmail, "Medico#2026");
        var alert = wait.Until(current => current.FindElement(By.CssSelector("[role='alert']")));

        Assert.That(alert.Text, Is.EqualTo("Correo o contraseña incorrectos."));
    }

    [Test]
    public void AdministrativeCatalogDoesNotOverflowOnMobile()
    {
        Login(adminEmail, AdminPassword);
        wait.Until(current => current.Url.Contains("/inicio", StringComparison.Ordinal));
        driver.Manage().Window.Size = new System.Drawing.Size(390, 844);
        driver.Navigate().GoToUrl($"{baseUrl}/admin/especialidades");
        wait.Until(current => current.FindElement(By.CssSelector("h1")));
        wait.Until(current => current.PageSource.Contains("Especialidades", StringComparison.Ordinal));

        var hasHorizontalOverflow = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.documentElement.scrollWidth > document.documentElement.clientWidth;") is true;
        CaptureScreenshot("catalogo-especialidades-mobile");

        Assert.That(hasHorizontalOverflow, Is.False);
    }

    private void Login(string email, string password)
    {
        driver.Navigate().GoToUrl($"{baseUrl}/login");
        Fill("email", email);
        Fill("password", password);
        driver.FindElement(By.CssSelector("button[type='submit']")).Click();
    }

    private void Fill(string id, string value)
    {
        var field = wait.Until(current => current.FindElement(By.Id(id)));
        field.Clear();
        field.SendKeys(value);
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

    private async Task CreateAdministratorAsync(string connectionString)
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
        await dbContext.Database.MigrateAsync();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            FirstName = "Admin",
            LastName = "E2E",
            Email = adminEmail,
            UserName = adminEmail
        };
        var creation = await userManager.CreateAsync(user, AdminPassword);
        Assert.That(creation.Succeeded, Is.True, string.Join("; ", creation.Errors.Select(error => error.Description)));
        var role = await userManager.AddToRoleAsync(user, SystemRoles.Administrador);
        Assert.That(role.Succeeded, Is.True, string.Join("; ", role.Errors.Select(error => error.Description)));
    }

    private static async Task CleanupTestDataAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable("NERQIA_E2E_DB_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        var options = new DbContextOptionsBuilder<NerqiaDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        await using var dbContext = new NerqiaDbContext(options);
        var users = await dbContext.Users
            .Where(user => user.Email != null
                && (user.Email.StartsWith("admin-e2e-") || user.Email.StartsWith("medico-e2e-")))
            .ToListAsync();
        var userIds = users.Select(user => user.Id).ToHashSet();
        var doctors = await dbContext.Doctors
            .Where(doctor => userIds.Contains(doctor.UserId))
            .ToListAsync();
        var specialties = await dbContext.Specialties
            .Where(specialty => specialty.Name.StartsWith("Especialidad E2E "))
            .ToListAsync();
        var doctorIds = doctors.Select(doctor => doctor.Id).ToHashSet();
        var specialtyIds = specialties.Select(specialty => specialty.Id).ToHashSet();
        var links = await dbContext.DoctorSpecialties
            .Where(link => doctorIds.Contains(link.DoctorId) || specialtyIds.Contains(link.SpecialtyId))
            .ToListAsync();

        dbContext.DoctorSpecialties.RemoveRange(links);
        dbContext.Doctors.RemoveRange(doctors);
        dbContext.Specialties.RemoveRange(specialties);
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
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // The process is still starting.
            }

            await Task.Delay(500);
        }

        throw new TimeoutException($"El servicio no estuvo disponible: {url}");
    }

    private static void StopProcess(Process? process)
    {
        if (process is null || process.HasExited)
        {
            return;
        }

        process.Kill(entireProcessTree: true);
        process.WaitForExit(TimeSpan.FromSeconds(10));
    }
}
