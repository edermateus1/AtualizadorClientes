// Services/AtualizadorService.cs
using System.Net;

namespace AtualizadorClientes.Services
{
    public class AtualizadorService
    {
        private readonly HttpClient _httpClient;

        public AtualizadorService()
        {
            var handler = new HttpClientHandler
            {
                CookieContainer = new CookieContainer(),
                UseCookies = true,
                AllowAutoRedirect = true
            };

            _httpClient = new HttpClient(handler);
        }

        public async Task<bool> LoginAsync(string baseUrl)
        {
            var loginUrl = $"{baseUrl}/Account/Login";

            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("Email", "eder.arcenego@narwalsistemas.com.br"),
                new KeyValuePair<string, string>("Senha", "9kkwyAtg")
            });

            var response = await _httpClient.PostAsync(loginUrl, content);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> AcessarAutoUpdateAsync(string baseUrl)
        {
            var autoUpdateUrl = $"{baseUrl}/AutoUpdate";
            var response = await _httpClient.GetAsync(autoUpdateUrl);

            return response.IsSuccessStatusCode;
        }
    }
}
