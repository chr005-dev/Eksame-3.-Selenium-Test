using System.Globalization;
using System.Text.Json;
using OpenQA.Selenium;

namespace Test;

[Collection("UI")]
public class AdminTests : UiTestBase
{
    [Fact]
    public async Task LoginViserAlleRegistreredeParkeringspladserUdenDubletter()
    {
        // Sammenlign UI-listen med de registrerede pladser fra API'et.
        using var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        var apiUrl = Environment.GetEnvironmentVariable("UI_PARKING_API_URL")
            ?? "https://localhost:7054/Parking";
        using var response = await client.GetAsync(apiUrl);
        response.EnsureSuccessStatusCode();
        using var data = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var expectedIds = data.RootElement.EnumerateArray()
            .Select(space => space.GetProperty("id").GetInt32()).OrderBy(id => id).ToArray();

        Login();
        const string emptyMessage = "Ingen parkeringspladser registreret";
        Wait.Message = "Adminlisten blev ikke færdig med at hente parkeringspladser.";
        Wait.Until(driver => driver.FindElements(By.CssSelector(".admin-list")).Count > 0
            || driver.FindElements(By.CssSelector(".admin-panel [role='alert']")).Count > 0
            || driver.FindElements(By.CssSelector(".admin-panel [role='status']"))
                .Any(element => element.Text == emptyMessage));

        var errors = Driver.FindElements(By.CssSelector(".admin-panel [role='alert']"));
        Assert.True(errors.Count == 0, errors.FirstOrDefault()?.Text);
        var actualIds = Driver.FindElements(By.CssSelector(".admin-list li strong"))
            .Select(element => int.Parse(element.Text.Replace("Plads ", ""), CultureInfo.InvariantCulture))
            .ToArray();

        Assert.Equal(expectedIds, actualIds);
        Assert.Equal(actualIds.Length, actualIds.Distinct().Count());
        if (expectedIds.Length == 0)
            Assert.Equal(emptyMessage, Driver.FindElement(
                By.CssSelector(".admin-panel [role='status']")).Text);
    }

    [Fact]
    public void AdminsideUdenLoginSenderTilLogin()
    {
        Driver.Navigate().GoToUrl(PageUrl("admin.html"));
        WaitForLoginPage();
        Assert.True(Driver.FindElement(By.Id("Username")).Displayed);
    }

    [Fact]
    public void LogUdSenderTilLoginOgFjernerToken()
    {
        Login();
        Assert.NotNull(Driver.ExecuteScript("return sessionStorage.getItem('adminToken');"));
        Driver.FindElement(By.CssSelector(".navbar button")).Click();
        WaitForLoginPage();
        Assert.Null(Driver.ExecuteScript("return sessionStorage.getItem('adminToken');"));
    }

    [Fact]
    public void FraAdminKanManAabneNummerpladesogningOgGaaTilbage()
    {
        Login();
        Driver.FindElement(By.LinkText("Nummerpladeopslag")).Click();
        Wait.Until(driver => driver.Url == PageUrl("nummerplade.html")
            && driver.FindElement(By.Id("plate")).Displayed);
        Assert.Equal("Nummerpladeopslag", Driver.FindElement(By.TagName("h1")).Text);
        Pause();

        Driver.FindElement(By.CssSelector(".plate-back")).Click();
        Wait.Until(driver => driver.Url == PageUrl("admin.html")
            && driver.FindElement(By.CssSelector("#admin-app h1")).Displayed);
        Assert.Equal("Administration", Driver.FindElement(By.TagName("h1")).Text);
    }
}
