using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public abstract class BankConnectorBase
    {
        protected readonly BankConnectionConfig Config;
        protected OAuthToken? Token;
        protected readonly HttpClient HttpClient;

        protected BankConnectorBase(BankConnectionConfig config)
        {
            Config = config;
            HttpClient = new HttpClient { BaseAddress = new Uri(config.ApiBaseUrl) };
        }

        public void SetToken(OAuthToken token)
        {
            Token = token;
            HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        }

        public abstract Task<List<Transaction>> FetchTransactionsAsync(DateTime fromDate);
    }

    // Plantilla de Implementación Genérica
    public class GenericBankConnector : BankConnectorBase
    {
        public GenericBankConnector(BankConnectionConfig config) : base(config) { }

        public override async Task<List<Transaction>> FetchTransactionsAsync(DateTime fromDate)
        {
            if (Token == null) throw new InvalidOperationException("Token no configurado.");

            var response = await HttpClient.GetAsync($"/transactions?from={fromDate:yyyy-MM-dd}");
            response.EnsureSuccessStatusCode();
            
            // Aquí iría la lógica de mapeo JSON -> Transaction específica del banco
            return new List<Transaction>(); 
        }
    }
}