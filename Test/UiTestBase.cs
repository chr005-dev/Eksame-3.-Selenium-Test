using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;

namespace Test;

public abstract class UiTestBase : IDisposable
{
    protected readonly EdgeDriver Driver;
    protected readonly WebDriverWait Wait;

    protected UiTestBase()
    {
        var options = new EdgeOptions { AcceptInsecureCertificates = true };
        options.AddArgument("--window-size=1280,900");
        if (Environment.GetEnvironmentVariable("UI_HEADLESS") == "1")
            options.AddArgument("--headless=new");

        var service = EdgeDriverService.CreateDefaultService();
        service.HideCommandPromptWindow = true;
        Driver = new EdgeDriver(service, options);
        Driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);
        Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(20));
    }

    protected string PageUrl(string file)
    {
        var frontendUrl = Environment.GetEnvironmentVariable("UI_FRONTEND_URL")
            ?? "http://127.0.0.1:5500/";
        return new Uri(new Uri(frontendUrl), file).AbsoluteUri;
    }

    protected void Login()
    {
        Driver.Navigate().GoToUrl(PageUrl("index.html"));
        Wait.Until(driver => driver.FindElement(
            By.CssSelector(".navbar a[href='login.html']")).Displayed);
        Pause();
        Driver.FindElement(By.CssSelector(".navbar a[href='login.html']")).Click();
        WaitForLoginPage();

        TypeSlowly(By.Id("Username"),
            Environment.GetEnvironmentVariable("UI_ADMIN_USERNAME") ?? "admin");
        TypeSlowly(By.Id("Password"),
            Environment.GetEnvironmentVariable("UI_ADMIN_PASSWORD") ?? "1234");
        Pause();
        Driver.FindElement(By.Id("loginButton")).Click();

        Wait.Message = "Login sendte ikke brugeren til admin.html. Kontrollér parkerings-API og loginoplysninger.";
        Wait.Until(driver => driver.Url == PageUrl("admin.html")
            && driver.FindElement(By.CssSelector("#admin-app h1")).Displayed);
        Pause();
    }

    protected void WaitForLoginPage()
    {
        Wait.Message = "Loginsiden blev ikke klar. Kontrollér Live Server og CDN-forbindelsen.";
        Wait.Until(driver => driver.Url == PageUrl("login.html")
            && driver.FindElement(By.Id("app")).GetDomAttribute("data-v-app") != null
            && driver.FindElement(By.Id("loginButton")).Displayed);
        Pause();
    }

    protected void OpenSearchPage()
    {
        Driver.Navigate().GoToUrl(PageUrl("nummerplade.html"));
        Wait.Message = "Nummerpladesiden blev ikke klar. Kontrollér Live Server og CDN-forbindelsen.";
        Wait.Until(driver => driver.FindElement(By.Id("app")).GetDomAttribute("v-cloak") == null
            && driver.FindElement(By.Id("plate")).Displayed);
        Pause();
    }

    // Pauserne gør testforløbet synligt; WebDriverWait venter stadig på sidens indhold.
    protected void Pause(int milliseconds = 2000) => Thread.Sleep(milliseconds);

    protected void TypeSlowly(By locator, string text)
    {
        var input = Driver.FindElement(locator);
        foreach (var character in text)
        {
            input.SendKeys(character.ToString());
            Thread.Sleep(150);
        }
    }

    public void Dispose()
    {
        try { Pause(5000); }
        finally { Driver.Dispose(); }
    }
}
