using System;

namespace FinanzasPersonal.Models
{
    public class BankConnectionConfig
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string BankName { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string AuthEndpoint { get; set; } = string.Empty;
        public string TokenEndpoint { get; set; } = string.Empty;
        public string ApiBaseUrl { get; set; } = string.Empty;
        public string RedirectUri { get; set; } = "http://localhost:8080/callback";
    }

    public class OAuthToken
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string TokenType { get; set; } = "Bearer";
    }
}