using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;

namespace NERQIA.E2E.Tests;

public sealed class TechnicalHomePageTests
{
    [Test]
    public void OpensTechnicalHomePageWithSeleniumManager()
    {
        var baseUrl = Environment.GetEnvironmentVariable("NERQIA_E2E_BASE_URL");

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            Assert.Ignore(
                "Set NERQIA_E2E_BASE_URL to execute the browser smoke test.");
            return;
        }

        var options = new EdgeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--no-first-run");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--window-size=1280,800");

        using var driver = new EdgeDriver(options);
        driver.Navigate().GoToUrl(baseUrl);

        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(15));
        var heading = wait.Until(currentDriver =>
            currentDriver.FindElement(By.CssSelector("h1")));

        var apiStatus = wait.Until(currentDriver =>
        {
            var statuses = currentDriver.FindElements(By.CssSelector("dl dd"));
            return statuses.Count >= 2 && statuses[1].Text == "OK"
                ? statuses[1]
                : null;
        });

        Assert.That(heading.Text, Is.EqualTo("NERQIA"));
        Assert.That(apiStatus.Text, Is.EqualTo("OK"));
    }
}
