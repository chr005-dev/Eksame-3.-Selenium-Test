using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;

namespace Test
{
    public class NummerpladeTests : IDisposable
    {
        private readonly EdgeDriver _driver;
        private readonly WebDriverWait _wait;

        private readonly string _frontendUrl =
            Environment.GetEnvironmentVariable("UI_FRONTEND_URL")
            ?? "http://127.0.0.1:5500/nummerplade.html";

        public NummerpladeTests()
        {
            var options = new EdgeOptions
            {
                AcceptInsecureCertificates = true
            };
            // options.AddArgument("--headless=new");
            options.AddArgument("--window-size=1280,900");

            var service = EdgeDriverService.CreateDefaultService();
            service.HideCommandPromptWindow = true;

            _driver = new EdgeDriver(service, options);
            _driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);
            _wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(20));
        }

        [Fact]
        public void FraForsideKanManAabneNummerpladeopslag()
        {
            var searchPageUrl = new Uri(_frontendUrl);
            var homePageUrl = new Uri(searchPageUrl, "index.html").AbsoluteUri;

            _driver.Navigate().GoToUrl(homePageUrl);

            _wait.Message = "Linket til nummerpladeopslag blev ikke vist på forsiden.";
            _wait.Until(driver =>
                driver.FindElement(By.LinkText("Nummerpladeopslag")).Displayed);

            Assert.Equal("Parkering", _driver.FindElement(By.TagName("h1")).Text);
            Thread.Sleep(2000); // Vis forsiden før klikket.

            _driver.FindElement(By.LinkText("Nummerpladeopslag")).Click();

            _wait.Message = "Klikket på Nummerpladeopslag åbnede ikke søgesiden.";
            _wait.Until(driver =>
                driver.Url == searchPageUrl.AbsoluteUri
                && driver.FindElement(By.Id("plate-search")).Displayed
                && driver.FindElement(By.Id("plate")).Displayed);

            Assert.Equal("Nummerpladeopslag",
                _driver.FindElement(By.TagName("h1")).Text);
            Assert.Equal(string.Empty,
                _driver.FindElement(By.Id("plate")).GetDomProperty("value"));
            Assert.True(_driver.FindElement(
                By.CssSelector("#plate-search button[type='submit']")).Enabled);

            Thread.Sleep(5000); // Vis søgesiden, før browseren lukker.
        }

        [Fact]
        public void SogningMedGyldigNummerpladeViserBilensOplysninger()
        {
            // Testdata kan ændres via miljøvariabler, hvis I bruger en anden bil.
            var plate = Environment.GetEnvironmentVariable("UI_TEST_PLATE") ?? "YL28431";
            var expectedMake = Environment.GetEnvironmentVariable("UI_EXPECTED_MAKE") ?? "CITROËN";
            var expectedModel = Environment.GetEnvironmentVariable("UI_EXPECTED_MODEL") ?? "C 1";

            OpenSearchPage();

            var input = _driver.FindElement(By.Id("plate"));
            input.Clear();
            input.SendKeys(plate.ToLowerInvariant());
            Thread.Sleep(2000); // Vis indtastningen før søgningen.
            _driver.FindElement(By.CssSelector("#plate-search button[type='submit']")).Click();

            // Vent på et resultat eller en fejlbesked fra opslaget.
            _wait.Message = "Nummerpladeopslaget blev ikke afsluttet inden for 20 sekunder.";
            _wait.Until(driver =>
            {
                var hasResult = driver.FindElements(By.Id("vehicle"))
                    .Any(element => element.Displayed);
                var message = driver.FindElement(By.Id("search-status")).Text;

                return hasResult
                    || (!string.IsNullOrWhiteSpace(message)
                        && message != "Slår nummerpladen op…");
            });

            var result = _driver.FindElements(By.Id("vehicle"));
            var status = _driver.FindElement(By.Id("search-status")).Text;
            Assert.True(result.Count == 1 && result[0].Displayed,
                $"Bilens oplysninger blev ikke vist. Besked på siden: {status}");

            Assert.Equal(expectedMake.ToUpperInvariant(),
                _driver.FindElement(By.Id("make")).Text.ToUpperInvariant());
            Assert.Equal(expectedModel.ToUpperInvariant(),
                _driver.FindElement(By.Id("model")).Text.ToUpperInvariant());

            var inspectionDate = _driver.FindElement(By.Id("inspection-date")).Text;
            Assert.True(inspectionDate == "Ikke oplyst"
                || DateOnly.TryParse(inspectionDate,
                    CultureInfo.GetCultureInfo("da-DK"), DateTimeStyles.None, out _),
                $"Synsdatoen har et uventet format: {inspectionDate}");

            Assert.Equal(string.Empty, status);
            Assert.True(_driver.FindElement(
                By.CssSelector("#plate-search button[type='submit']")).Enabled);

            Thread.Sleep(5000); // Vis resultatet, før browseren lukker.
        }

        [Fact]
        public void SogningMedUgyldigNummerpladeViserFejlbesked()
        {
            OpenSearchPage();

            _driver.FindElement(By.Id("plate")).SendKeys("???");
            Thread.Sleep(2000); // Vis indtastningen før søgningen.
            _driver.FindElement(By.CssSelector("#plate-search button[type='submit']")).Click();

            const string expectedMessage =
                "Indtast en nummerplade med 2 til 7 bogstaver eller tal.";

            _wait.Until(driver =>
                driver.FindElement(By.Id("search-status")).Text == expectedMessage);

            Assert.Equal(expectedMessage,
                _driver.FindElement(By.Id("search-status")).Text);
            Assert.Empty(_driver.FindElements(By.Id("vehicle")));
            Assert.True(_driver.FindElement(
                By.CssSelector("#plate-search button[type='submit']")).Enabled);

            Thread.Sleep(5000); // Vis resultatet, før browseren lukker.
        }

        private void OpenSearchPage()
        {
            _driver.Navigate().GoToUrl(_frontendUrl);

            // Vue fjerner v-cloak, når formularen er klar til brug.
            _wait.Message = "Nummerpladesiden blev ikke klar. Kontrollér frontendadressen og CDN-forbindelsen.";
            _wait.Until(driver =>
                driver.FindElement(By.Id("app")).GetDomAttribute("v-cloak") == null
                && driver.FindElement(By.Id("plate")).Displayed);
        }

        public void Dispose()
        {
            _driver.Dispose();
        }
    }
}
