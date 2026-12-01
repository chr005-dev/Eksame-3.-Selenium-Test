using System.Globalization;
using OpenQA.Selenium;

namespace Test;

[Collection("UI")]
public class NummerpladeTests : UiTestBase
{
    [Fact]
    public void SogningMedGyldigNummerpladeViserBilensOplysninger()
    {
        var plate = Environment.GetEnvironmentVariable("UI_TEST_PLATE") ?? "YL28431";
        var expectedMake = Environment.GetEnvironmentVariable("UI_EXPECTED_MAKE") ?? "CITROËN";
        var expectedModel = Environment.GetEnvironmentVariable("UI_EXPECTED_MODEL") ?? "C 1";

        OpenSearchPage();
        TypeSlowly(By.Id("plate"), " " + plate.ToLowerInvariant() + " ");
        Pause();
        Driver.FindElement(By.CssSelector("#plate-search button[type='submit']")).Click();

        Wait.Message = "Nummerpladeopslaget blev ikke afsluttet. Kontrollér Motor-API og API-nøglen.";
        Wait.Until(driver =>
        {
            var hasResult = driver.FindElements(By.Id("vehicle")).Any(element => element.Displayed);
            var message = driver.FindElement(By.Id("search-status")).Text;
            return hasResult || (!string.IsNullOrWhiteSpace(message) && message != "Slår nummerpladen op…");
        });

        var result = Driver.FindElements(By.Id("vehicle"));
        var status = Driver.FindElement(By.Id("search-status")).Text;
        Assert.True(result.Count == 1 && result[0].Displayed,
            $"Bilens oplysninger blev ikke vist. Besked på siden: {status}");
        Assert.Equal(expectedMake.ToUpperInvariant(), Driver.FindElement(By.Id("make")).Text.ToUpperInvariant());
        Assert.Equal(expectedModel.ToUpperInvariant(), Driver.FindElement(By.Id("model")).Text.ToUpperInvariant());
        Assert.Equal(plate.Replace(" ", "").ToUpperInvariant(),
            Driver.FindElement(By.Id("plate")).GetDomProperty("value"));

        var inspectionDate = Driver.FindElement(By.Id("inspection-date")).Text;
        Assert.True(inspectionDate == "Ikke oplyst" || DateOnly.TryParse(inspectionDate,
            CultureInfo.GetCultureInfo("da-DK"), DateTimeStyles.None, out _),
            $"Synsdatoen har et uventet format: {inspectionDate}");
        Assert.Equal(string.Empty, status);
        Assert.True(Driver.FindElement(By.CssSelector("#plate-search button[type='submit']")).Enabled);
    }

    [Fact]
    public void SogningMedUgyldigNummerpladeViserFejlbesked()
    {
        OpenSearchPage();
        TypeSlowly(By.Id("plate"), "???");
        Pause();
        Driver.FindElement(By.Id("plate")).SendKeys(Keys.Enter);

        const string expectedMessage = "Indtast en nummerplade med 2 til 7 bogstaver eller tal.";
        Wait.Until(driver => driver.FindElement(By.Id("search-status")).Text == expectedMessage);

        Assert.Empty(Driver.FindElements(By.Id("vehicle")));
        Assert.True(Driver.FindElement(By.CssSelector("#plate-search button[type='submit']")).Enabled);
    }
}
