using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace FinanzasPersonal.Services
{
    public interface ITranscriptCleaningService
    {
        Task<string> CleanTranscriptAsync(string rawText);
    }

    public class TranscriptCleaningService : ITranscriptCleaningService
    {
        public Task<string> CleanTranscriptAsync(string rawText)
        {
            return Task.Run(() =>
            {
                if (string.IsNullOrEmpty(rawText)) return string.Empty;

                // 1. Eliminar timestamps [00:12]
                var text = Regex.Replace(rawText, @"\[\d{2}:\d{2}(:\d{2})?\]", "");

                // 2. Eliminar filler words comunes (básico)
                text = Regex.Replace(text, @"\b(uh|um|ah|like)\b", "", RegexOptions.IgnoreCase);

                // 3. Normalizar espacios
                text = Regex.Replace(text, @"\s+", " ").Trim();

                // 4. Lógica específica de negocio (ej. eliminar intros de YouTube)
                // ...

                return text;
            });
        }
    }
}