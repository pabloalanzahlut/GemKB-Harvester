using System;
using System.Text;
using System.Threading.Tasks;
using GemKBHarvester.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace GemKBHarvester.Services
{
    public class AdvisorService : IAdvisorService
    {
        private readonly IAIService _aiService;
        private readonly IFinancialTransactionService _transactionService;
        private readonly HeuristicFinancialEngine _heuristicEngine;
        private readonly ILogger<AdvisorService> _logger;

        public AdvisorService(
            IAIService aiService, 
            IFinancialTransactionService transactionService,
            ILogger<AdvisorService> logger)
        {
            _aiService = aiService;
            _transactionService = transactionService;
            _logger = logger;
            _heuristicEngine = new HeuristicFinancialEngine();
        }

        public async Task<string> GetAdviceAsync(string userPrompt)
        {
            try
            {
                if (await _aiService.IsOllamaRunningAsync())
                {
                    _logger.LogInformation("Ollama is online. Sending prompt.");
                    
                    // Context injection (simplified for now)
                    var transactions = await _transactionService.GetAllAsync();
                    var summary = BuildContextSummary(transactions);
                    
                    var systemPrompt = $"Eres un Asesor Financiero Personal experto. Base de datos actual: {summary}. Responde a: {userPrompt}";
                    return await _aiService.ProcessPromptAsync(systemPrompt);
                }
                else
                {
                    _logger.LogWarning("Ollama offline. Falling back to Heuristic Engine.");
                    var transactions = await _transactionService.GetAllAsync();
                    var analysis = _heuristicEngine.Analyze(transactions);
                    return $"[OLLAMA OFFLINE]\nHe analizado tus datos localmente usando reglas heurísticas:\n\n{analysis}\n\nNota: Para consejos más detallados, asegúrate de tener Ollama corriendo con el modelo llama3.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AdvisorService");
                return "Lo siento, ocurrió un error interno al intentar procesar tu consulta.";
            }
        }

        public async Task<string> GetAutomaticFinancialAnalysisAsync()
        {
            var transactions = await _transactionService.GetAllAsync();
            if (await _aiService.IsOllamaRunningAsync())
            {
                var summary = BuildContextSummary(transactions);
                var prompt = $"Analiza estos datos financieros y dame 3 consejos clave para mejorar mi ahorro: {summary}";
                return await _aiService.ProcessPromptAsync(prompt);
            }
            return _heuristicEngine.Analyze(transactions);
        }

        public async Task<bool> IsReadyAsync()
        {
            return await _aiService.IsOllamaRunningAsync();
        }

        private string BuildContextSummary(System.Collections.Generic.IEnumerable<GemKBHarvester.Core.Models.FinancialTransaction> transactions)
        {
            var list = transactions.Take(10); // Last 10
            var sb = new StringBuilder();
            foreach (var t in list)
            {
                sb.Append($"[{t.Date:dd/MM} {t.Description}: {t.Amount}] ");
            }
            return sb.ToString();
        }
    }
}
