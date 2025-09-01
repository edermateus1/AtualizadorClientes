using System;
using System.IO;
using System.Linq;
using System.Threading;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using ClosedXML.Excel;
using OpenQA.Selenium.Support.UI;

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

        using IWebDriver driver = new ChromeDriver(options);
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
                driver.Navigate().GoToUrl(baseUrl);
                Thread.Sleep(3000);

                // Login
                driver.FindElement(By.Id("Login")).SendKeys(email);
                driver.FindElement(By.Id("senha")).SendKeys(senha);
                driver.FindElement(By.CssSelector("input[type='submit'][value='Enviar']")).Click();
                Thread.Sleep(5000);

                // Buscar Atualizador
                var campoBuscaMenu = driver.FindElement(By.Id("BuscaMenu"));
                campoBuscaMenu.Clear();
                campoBuscaMenu.SendKeys("Atualizador");
                campoBuscaMenu.SendKeys(Keys.Enter);
                Thread.Sleep(2000);

                // Clicar no menu "Atualizador"
                var itemAtualizador = driver.FindElement(By.XPath("//span[@class='k-link' and contains(.,'Atualizador')]"));
                itemAtualizador.Click();
                Thread.Sleep(15000); // aguarda o carregamento da tela

                var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(30)); // tempo de espera aumentado

                // Espera o dropdown de versão ficar visível
                IWebElement dropdownWrap = null;
                bool dropdownCarregado = wait.Until(d =>
                {
                    try
                    {
                        dropdownWrap = d.FindElement(By.XPath("//label[contains(text(),'Versão')]/following::span[contains(@class,'k-dropdown')][1]"));
                        return dropdownWrap.Displayed && dropdownWrap.Enabled;
                    }
                    catch
                    {
                        return false;
                    }
                });

                if (!dropdownCarregado || dropdownWrap == null)
                {
                    throw new Exception("Dropdown de versão não foi carregado corretamente.");
                }

                // Rola até o dropdown ficar visível
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView(true);", dropdownWrap);
                Thread.Sleep(500);

                // Tenta clicar normalmente
                try
                {
                    dropdownWrap.Click();
                }
                catch (ElementNotInteractableException)
                {
                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", dropdownWrap);
                }

                Thread.Sleep(1000);

                // Selecionar versão
                var itemVersao = driver.FindElement(By.XPath($"//li[normalize-space()='{versao}']"));
                itemVersao.Click();
                Thread.Sleep(1000);

                // Clicar em "Atualizar agora"
                var btnAtualizar = wait.Until(driver =>
                    driver.FindElement(By.Id("btnAtualizarAgora"))
                );
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView(true);", btnAtualizar);
                Thread.Sleep(500);

                try
                {
                    btnAtualizar.Click();
                }
                catch (ElementNotInteractableException)
                {
                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", btnAtualizar);
                }

                // Confirmar atualização (clique no "Sim")
                var botaoSim = wait.Until(driver =>
                    driver.FindElement(By.Id("button-0"))
                );
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].scrollIntoView(true);", botaoSim);
                Thread.Sleep(300);

                try
                {
                    botaoSim.Click();
                }
                catch (ElementNotInteractableException)
                {
                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", botaoSim);
                }

                Console.WriteLine($"✅ Cliente {nomeCliente} atualizado com sucesso!\n");
                Thread.Sleep(5000);
            }
            catch (Exception ex)
            {
                // Salvar screenshot se der erro
                try
                {
                    var screenshot = ((ITakesScreenshot)driver).GetScreenshot();
                    string screenshotPath = $"erro_{nomeCliente.Replace(" ", "_")}.png";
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
