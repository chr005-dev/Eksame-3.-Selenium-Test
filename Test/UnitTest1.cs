using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Support.UI;

namespace Test
{
    public class UITest1
    {
        private static readonly string DriverDirectory = "C:\\webDrivers";
        private IWebDriver _driver;

        public UITest1()
        {
            //_driver = new ChromeDriver(DriverDirectory);
            _driver = new FirefoxDriver(DriverDirectory);
            //_driver = new EdgeDriver(DriverDirectory);
        }

        [Fact]
        public void AdminLoginTest()
        {
            string url = "http://127.0.0.1:5500/login.html";

            _driver.Navigate().GoToUrl(url);

            Assert.Equal("Parkering", _driver.Title);

            IWebElement usernameInput = _driver.FindElement(By.Id("Username"));
            usernameInput.SendKeys("admin");

            IWebElement passwordInput = _driver.FindElement(By.Id("Password"));
            passwordInput.SendKeys("1234");

            IWebElement loginButton = _driver.FindElement(By.Id("loginButton"));
            loginButton.Click();

            _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(2);

            IWebElement message = _driver.FindElement(By.Id("loginMessage"));

            Assert.Equal("Logged in as admin, role: Admin Logout", message.Text);

            _driver.Dispose();

        }
    }
}
