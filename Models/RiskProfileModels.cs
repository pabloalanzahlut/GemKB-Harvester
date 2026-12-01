using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    public class RiskProfile
    {
        public int Id { get; set; }
        public int RiskToleranceScore { get; set; } // 0-100
        public string RiskCategory { get; set; } = "Unknown"; // Conservador, Moderado, Crecimiento, Agresivo
        public string TimeHorizon { get; set; } = "Medio";
        public List<string> DetectedBiases { get; set; } = new();
        public DateTime AssessmentDate { get; set; } = DateTime.Now;
        public string Recommendations { get; set; } = string.Empty;
    }

    public class RiskQuestion
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public List<RiskOption> Options { get; set; } = new();
        public RiskOption? SelectedOption { get; set; }
    }

    public class RiskOption
    {
        public string Text { get; set; } = string.Empty;
        public int ScoreValue { get; set; }
        public string? BiasIndicator { get; set; } // e.g., "LossAversion", "FOMO", "Overconfidence"
    }
}