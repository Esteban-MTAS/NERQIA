using System.Diagnostics;
using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;

namespace NERQIA.E2E.Tests;

[NonParallelizable]
public sealed class AuthenticationFlowTests
{
    private IWebDriver driver = null!;
    private WebDriverWait wait = null!;
    private string baseUrl = null!;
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
    public void StopLocalServers()
    {
        StopProcess(webProcess);
        StopProcess(apiProcess);
        webProcess?.Dispose();
        apiProcess?.Dispose();
    }

    [SetUp]
    public void SetUp()
    {
        baseUrl = Environment.GetEnvironmentVariable("NERQIA_E2E_BASE_URL") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            Assert.Ignore("Set NERQIA_E2E_BASE_URL to execute browser tests.");
        }

        var options = new EdgeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--no-first-run");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--window-size=1440,1000");

        driver = new EdgeDriver(options);
        wait = new WebDriverWait(driver, TimeSpan.FromSeconds(20));
    }

    [TearDown]
    public void TearDown()
    {
        driver?.Quit();
        driver?.Dispose();
    }

    [Test]
    public void PatientCanRegisterLoginReachProtectedExperienceAndLogout()
    {
        var email = $"e2e-{Guid.NewGuid():N}@nerqia.test";
        const string password = "Seguro#2026";

        driver.Navigate().GoToUrl($"{baseUrl}/registro");
        CaptureScreenshot("registro-desktop");
        Fill("firstName", "Lucía");
        Fill("lastName", "Prueba");
        Fill("email", email);
        Fill("phoneNumber", "8095550101");
        Fill("password", password);
        Fill("confirmPassword", password);
        driver.FindElement(By.CssSelector("button[type='submit']")).Click();

        wait.Until(current => current.Url.Contains("/login?registro=exitoso"));
        Assert.That(driver.PageSource, Does.Contain("Tu cuenta fue creada"));

        Fill("email", email);
        Fill("password", password);
        driver.FindElement(By.CssSelector("button[type='submit']")).Click();

        wait.Until(current => current.Url.Contains("/inicio"));
        var heading = wait.Until(current => current.FindElement(By.CssSelector("h1")));
        Assert.Multiple(() =>
        {
            Assert.That(heading.Text, Is.EqualTo("Tu atención comienza aquí"));
            Assert.That(driver.PageSource, Does.Contain("Paciente"));
            Assert.That(driver.PageSource, Does.Contain(email));
        });
        CaptureScreenshot("inicio-paciente-desktop");

        driver.FindElement(By.XPath("//button[contains(., 'Cerrar sesión')]")).Click();
        wait.Until(current => current.Url.EndsWith("/login", StringComparison.Ordinal));
    }

    [TestCase("/login")]
    [TestCase("/registro")]
    public void AuthenticationPagesDoNotOverflowOnMobile(string path)
    {
        driver.Manage().Window.Size = new System.Drawing.Size(390, 844);
        driver.Navigate().GoToUrl(baseUrl + path);
        wait.Until(current => current.FindElement(By.CssSelector("h1")));

        var hasHorizontalOverflow = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.documentElement.scrollWidth > document.documentElement.clientWidth;") is true;

        CaptureScreenshot($"{path.Trim('/')}-mobile");
        Assert.That(hasHorizontalOverflow, Is.False);
    }

    [Test]
    public void InvalidLoginShowsGenericMessageAndProtectedPageRedirectsAnonymousUser()
    {
        driver.Navigate().GoToUrl($"{baseUrl}/login");
        Fill("email", $"inexistente-{Guid.NewGuid():N}@nerqia.test");
        Fill("password", "Incorrecta#2026");
        driver.FindElement(By.CssSelector("button[type='submit']")).Click();

        var alert = wait.Until(current => current.FindElement(By.CssSelector("[role='alert']")));
        Assert.That(alert.Text, Is.EqualTo("Correo o contraseña incorrectos."));

        driver.Navigate().GoToUrl($"{baseUrl}/inicio");
        wait.Until(current => current.Url.EndsWith("/login", StringComparison.Ordinal));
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
