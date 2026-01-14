using System.Text.RegularExpressions;

namespace FinanzasPersonal.Core.Security
{
    public static class InputSanitizer
    {
        public static string SanitizeText(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            
            // Remove potential script tags (XSS protection)
            var sanitized = Regex.Replace(input, "<.*?>", string.Empty);
            
            // Remove SQL injection common patterns (basic mitigation for raw queries)
            sanitized = Regex.Replace(sanitized, "(--|;--|;|%|/\\*|\\*/|@@|@)", string.Empty);
            
            return sanitized.Trim();
        }

        public static bool ValidateAmount(decimal amount)
        {
            return amount >= 0 && amount < 1000000000; // Reasonable limits
        }

        public static bool ValidateCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category)) return false;
            if (category.Length > 50) return false;
            // Allow letters, numbers, spaces, hyphens
            return Regex.IsMatch(category, "^[a-zA-Z0-9\\s\\-_]+$");
        }
    }
}