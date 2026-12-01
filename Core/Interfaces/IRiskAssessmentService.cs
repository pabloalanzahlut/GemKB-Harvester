using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IRiskAssessmentService
    {
        Task<RiskProfile?> GetLatestProfileAsync();
        Task SaveProfileAsync(RiskProfile profile);
        List<RiskQuestion> GetAssessmentQuestions();
        Task<RiskProfile> CalculateRiskProfileAsync(List<RiskAnswer> answers);
    }
}
