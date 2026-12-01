using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class RiskAssessmentService : IRiskAssessmentService
    {
        private readonly SqliteDataService _dataService;

        public RiskAssessmentService(SqliteDataService dataService)
        {
            _dataService = dataService;
        }

        public async Task<RiskProfile?> GetLatestProfileAsync()
        {
            return await _dataService.GetLatestRiskProfileAsync();
        }

        public async Task SaveProfileAsync(RiskProfile profile)
        {
            await _dataService.SaveRiskProfileAsync(profile);
        }

        public List<RiskQuestion> GetAssessmentQuestions()
        {
            return new List<RiskQuestion>
            {
                new RiskQuestion
                {
                    Id = 1,
                    Text = "El mercado cae un 20% en una semana. ¿Qué haces?",
                    Options = new List<RiskOption>
                    {
                        new RiskOption { Text = "Vendo todo para evitar más pérdidas", ScoreValue = 0, BiasIndicator = "Aversión a la Pérdida" },
                        new RiskOption { Text = "No hago nada, espero recuperación", ScoreValue = 5, BiasIndicator = "Status Quo" },
                        new RiskOption { Text = "Compro más (está en oferta)", ScoreValue = 10, BiasIndicator = null }
                    }
                },
                new RiskQuestion
                {
                    Id = 2,
                    Text = "¿Cuál es tu horizonte temporal para estas inversiones?",
                    Options = new List<RiskOption>
                    {
                        new RiskOption { Text = "Menos de 2 años", ScoreValue = 0 },
                        new RiskOption { Text = "2 a 5 años", ScoreValue = 5 },
                        new RiskOption { Text = "Más de 10 años", ScoreValue = 10 }
                    }
                },
                new RiskQuestion
                {
                    Id = 3,
                    Text = "Un amigo te cuenta sobre una criptomoneda que subió 300% ayer. ¿Tu reacción?",
                    Options = new List<RiskOption>
                    {
                        new RiskOption { Text = "Investigo de inmediato para entrar", ScoreValue = 8, BiasIndicator = "FOMO" },
                        new RiskOption { Text = "Lo ignoro, es especulación", ScoreValue = 2 },
                        new RiskOption { Text = "Analizo si encaja en mi estrategia", ScoreValue = 5 }
                    }
                },
                new RiskQuestion
                {
                    Id = 4,
                    Text = "¿Qué prefieres?",
                    Options = new List<RiskOption>
                    {
                        new RiskOption { Text = "Ganancia segura de $500", ScoreValue = 2, BiasIndicator = "Aversión al Riesgo" },
                        new RiskOption { Text = "50% probabilidad de ganar $1200", ScoreValue = 8 }
                    }
                },
                new RiskQuestion
                {
                    Id = 5,
                    Text = "¿Cómo describirías tu conocimiento financiero?",
                    Options = new List<RiskOption>
                    {
                        new RiskOption { Text = "Básico / Nulo", ScoreValue = 0 },
                        new RiskOption { Text = "Intermedio", ScoreValue = 5 },
                        new RiskOption { Text = "Avanzado / Experto", ScoreValue = 10, BiasIndicator = "Exceso de Confianza" } // Posible bias si score es bajo en otras
                    }
                }
            };
        }

        public RiskProfile CalculateProfile(List<RiskQuestion> answeredQuestions)
        {
            var profile = new RiskProfile();
            int totalScore = 0;
            int maxScore = 0;
            var biases = new HashSet<string>();

            foreach (var q in answeredQuestions)
            {
                if (q.SelectedOption != null)
                {
                    totalScore += q.SelectedOption.ScoreValue;
                    maxScore += q.Options.Max(o => o.ScoreValue);

                    if (!string.IsNullOrEmpty(q.SelectedOption.BiasIndicator))
                    {
                        biases.Add(q.SelectedOption.BiasIndicator);
                    }
                }
            }

            // Normalizar score a 0-100
            profile.RiskToleranceScore = maxScore > 0 ? (int)((double)totalScore / maxScore * 100) : 0;
            profile.DetectedBiases = biases.ToList();

            // Determinar Categoría
            if (profile.RiskToleranceScore < 30) profile.RiskCategory = "Conservador";
            else if (profile.RiskToleranceScore < 60) profile.RiskCategory = "Moderado";
            else if (profile.RiskToleranceScore < 85) profile.RiskCategory = "Crecimiento";
            else profile.RiskCategory = "Agresivo";

            // Determinar Horizonte (simplificado basado en pregunta 2 si existe)
            var horizonQ = answeredQuestions.FirstOrDefault(q => q.Id == 2);
            if (horizonQ?.SelectedOption != null)
            {
                profile.TimeHorizon = horizonQ.SelectedOption.Text;
            }

            // Generar Recomendaciones
            var recs = new List<string>();
            if (biases.Contains("FOMO")) recs.Add("⚠️ Cuidado con el FOMO: Establece reglas de espera de 24h antes de invertir en tendencias.");
            if (biases.Contains("Aversión a la Pérdida")) recs.Add("🛡️ Tu aversión a la pérdida es alta. Prioriza bonos y renta fija.");
            if (profile.RiskCategory == "Agresivo") recs.Add("🚀 Perfil Agresivo: Asegúrate de tener un fondo de emergencia sólido (Módulo 9) antes de arriesgar.");
            
            profile.Recommendations = string.Join("\n", recs);

            return profile;
        }
    }
}