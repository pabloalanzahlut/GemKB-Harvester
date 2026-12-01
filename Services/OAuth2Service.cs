using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using System.Diagnostics;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class OAuth2Service
    {
        public async Task<OAuthToken> AuthenticateAsync(BankConnectionConfig config)
        {
            // 1. Iniciar Listener Local
            using var listener = new HttpListener();
            listener.Prefixes.Add(config.RedirectUri + "/");
            listener.Start();

            // 2. Abrir Navegador
            var authUrl = $"{config.AuthEndpoint}?client_id={config.ClientId}&redirect_uri={Uri.EscapeDataString(config.RedirectUri)}&response_type=code&scope=read_transactions";
            Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true });

            // 3. Esperar Código
            var context = await listener.GetContextAsync();
            var code = context.Request.QueryString["code"];
            
            // Respuesta al navegador
            var response = context.Response;
            string responseString = "<html><body><h2>Autenticacion Exitosa. Puedes cerrar esta ventana y volver a Finanzas Personal AI.</h2></body></html>";
            byte[] buffer = System.Text.Encoding.UTF8.GetBytes(responseString);
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.OutputStream.Close();
            listener.Stop();

            if (string.IsNullOrEmpty(code)) throw new Exception("No se recibió el código de autorización.");

            // 4. Intercambiar Código por Token
            return await ExchangeCodeForTokenAsync(code, config);
        }

        private async Task<OAuthToken> ExchangeCodeForTokenAsync(string code, BankConnectionConfig config)
        {
            using var client = new HttpClient();
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type", "authorization_code"),
                new KeyValuePair<string, string>("code", code),
                new KeyValuePair<string, string>("redirect_uri", config.RedirectUri),
                new KeyValuePair<string, string>("client_id", config.ClientId),
                new KeyValuePair<string, string>("client_secret", config.ClientSecret)
            });

            var response = await client.PostAsync(config.TokenEndpoint, content);
            var json = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode) throw new Exception($"Error al obtener token: {json}");

            var doc = JsonDocument.Parse(json);
            return new OAuthToken
            {
                AccessToken = doc.RootElement.GetProperty("access_token").GetString() ?? "",
                RefreshToken = doc.RootElement.TryGetProperty("refresh_token", out var rt) ? rt.GetString() ?? "" : "",
                ExpiresAt = DateTime.Now.AddSeconds(doc.RootElement.TryGetProperty("expires_in", out var exp) ? exp.GetInt32() : 3600)
            };
        }
    }
}