using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using ClosedXML.Excel;
using OpenQA.Selenium.Support.UI;
using SeleniumExtras.WaitHelpers;

class Program
{
    static void Main(string[] args)
    {
        Console.Write("Login Gestão - Digite o e-mail: ");
        string email = Console.ReadLine();

        Console.Write("Digite a senha: ");
        string senha = LerSenha();

        Console.Write("\n Informe o caminho completo da planilha .xlsx: ");
        string excelPath = Console.ReadLine()?.Trim('"');

        if (string.IsNullOrEmpty(excelPath) || !File.Exists(excelPath))
        {
            Console.WriteLine("Caminho da planilha inválido!");
            return;
        }

        ChromeOptions options = new ChromeOptions();
        options.AddArgument("--start-maximized");

        using IWebDriver driver = new ChromeDriver(ChromeDriverService.CreateDefaultService(), options);
        using var workbook = new XLWorkbook(excelPath);
        var worksheet = workbook.Worksheet(1); // primeira aba
        var rows = worksheet.RangeUsed().RowsUsed();

        foreach (var row in rows.Skip(1)) // pula o cabeçalho
        {
            string baseUrl = row.Cell(1).GetString().Trim();
            string nomeCliente = row.Cell(2).GetString().Trim();
            string versao = row.Cell(3).GetString().Trim();

            Console.WriteLine($"\n Iniciando atualização do cliente: {nomeCliente} ({baseUrl}) para versão {versao}");

            try
            {
                // 🔹 Pré-aquecer a aplicação antes de abrir no Selenium
                WakeUpApp(baseUrl).GetAwaiter().GetResult();

                Console.WriteLine("⏳ Aguardando 10 segundos para garantir que a aplicação está pronta...");
                Task.Delay(10000).Wait();

                driver.Navigate().GoToUrl(baseUrl);

                var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(30));

                // Login
                var inputLogin = wait.Until(ExpectedConditions.ElementIsVisible(By.Id("Login")));
                inputLogin.SendKeys(email);

                driver.FindElement(By.Id("senha")).SendKeys(senha);
                driver.FindElement(By.CssSelector("input[type='submit'][value='Enviar']")).Click();

                // Buscar Atualizador
                var campoBuscaMenu = wait.Until(ExpectedConditions.ElementIsVisible(By.Id("BuscaMenu")));
                campoBuscaMenu.Clear();
                campoBuscaMenu.SendKeys("Atualizador");
                campoBuscaMenu.SendKeys(Keys.Enter);

                // Clicar no menu "Atualizador"
                var itemAtualizador = wait.Until(ExpectedConditions.ElementToBeClickable(
                    By.XPath("//span[normalize-space()='Atualizador']")));
                itemAtualizador.Click();

                // Selecionar versão no dropdown
                SelecionarVersao(driver, wait, versao);

                // Clicar em "Atualizar agora"
                var btnAtualizar = wait.Until(ExpectedConditions.ElementToBeClickable(By.Id("btnAtualizarAgora")));
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView(true);", btnAtualizar);
                btnAtualizar.Click();

                // Confirmar atualização (clique no "Sim")
                var botaoSim = wait.Until(ExpectedConditions.ElementToBeClickable(By.Id("button-0")));
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView(true);", botaoSim);
                botaoSim.Click();

                Console.WriteLine($"✅ Cliente {nomeCliente} atualizado com sucesso!\n");
            }
            catch (Exception ex)
            {
                try
                {
                    var screenshot = ((ITakesScreenshot)driver).GetScreenshot();
                    string screenshotPath = $"erro_{nomeCliente.Replace(" ", "_")}.png";
                    screenshot.SaveAsFile(screenshotPath); // formato detectado pela extensão
                    Console.WriteLine($"📸 Screenshot salvo: {screenshotPath}");
                }
                catch
                {
                    Console.WriteLine("⚠️ Erro ao tirar screenshot.");
                }

                Console.WriteLine($"❌ Erro ao atualizar {nomeCliente}: {ex.Message}\n");
            }
        }

        Console.WriteLine("\n Processo finalizado. Pressione qualquer tecla para sair.");
        Console.ReadKey();
    }

    // 🔹 Novo método: seleciona versão com fallback
    static void SelecionarVersao(IWebDriver driver, WebDriverWait wait, string versao)
    {
        try
        {
            // Abrir o dropdown de versões
            var comboVersao = wait.Until(ExpectedConditions.ElementToBeClickable(
                By.XPath("//label[contains(text(),'Versão')]/following::span[contains(@class,'k-select')][1]")));
            ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView(true);", comboVersao);
            comboVersao.Click();

            // Aguardar item aparecer
            var itemVersao = wait.Until(d =>
            {
                var el = d.FindElement(By.XPath($"//li[normalize-space()='{versao}']"));
                return (el.Displayed && el.Enabled) ? el : null;
            });

            try
            {
                // Tenta clique normal
                itemVersao.Click();
            }
            catch (ElementClickInterceptedException)
            {
                // Fallback 1: scroll
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView(true);", itemVersao);
                try
                {
                    itemVersao.Click();
                }
                catch
                {
                    // Fallback 2: clique via JS
                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", itemVersao);
                }
            }

            Console.WriteLine($"✅ Versão {versao} selecionada com sucesso!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erro ao selecionar versão {versao}: {ex.Message}");
            throw;
        }
    }

    static async Task WakeUpApp(string baseUrl)
    {
        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromMinutes(2); 
        try
        {
            Console.WriteLine($"🔄 Acordando aplicação em {baseUrl}...");
            var response = await httpClient.GetAsync(baseUrl);
            Console.WriteLine($"✅ App respondeu: {response.StatusCode}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Falha ao acordar {baseUrl}: {ex.Message}");
        }
    }

    static string LerSenha()
    {
        var senha = string.Empty;
        ConsoleKeyInfo tecla;

        do
        {
            tecla = Console.ReadKey(true);

            if (tecla.Key == ConsoleKey.Backspace && senha.Length > 0)
            {
                senha = senha.Substring(0, senha.Length - 1);
                Console.Write("\b \b");
            }
            else if (!char.IsControl(tecla.KeyChar))
            {
                senha += tecla.KeyChar;
                Console.Write("*");
            }
        } while (tecla.Key != ConsoleKey.Enter);

        return senha;
    }
}
