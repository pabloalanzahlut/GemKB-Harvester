using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using System.Globalization;

namespace FinanzasPersonal.Services
{
    public class OfxParser
    {
        public async Task<List<Transaction>> ParseAsync(string filePath)
        {
            var transactions = new List<Transaction>();
            var content = await File.ReadAllTextAsync(filePath);

            // Parsing basado en Regex para manejar la naturaleza híbrida SGML/XML de OFX
            // Buscar bloques STMTTRN
            var matches = Regex.Matches(content, @"<STMTTRN>(.*?)<\/STMTTRN>", RegexOptions.Singleline);

            foreach (Match match in matches)
            {
                var block = match.Groups[1].Value;
                
                var dateStr = ExtractTag(block, "DTPOSTED");
                var amountStr = ExtractTag(block, "TRNAMT");
                var name = ExtractTag(block, "NAME");
                var memo = ExtractTag(block, "MEMO");
                
                if (string.IsNullOrEmpty(dateStr) || string.IsNullOrEmpty(amountStr)) continue;

                // Parsear Fecha (YYYYMMDD...)
                DateTime date;
                if (dateStr.Length >= 8)
                {
                    if (int.TryParse(dateStr.Substring(0, 4), out int yyyy) &&
                        int.TryParse(dateStr.Substring(4, 2), out int mm) &&
                        int.TryParse(dateStr.Substring(6, 2), out int dd))
                    {
                        date = new DateTime(yyyy, mm, dd);
                    }
                    else continue;
                }
                else continue;

                // Parsear Monto
                if (!decimal.TryParse(amountStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount)) continue;

                var description = !string.IsNullOrWhiteSpace(name) ? name : memo;
                if (string.IsNullOrWhiteSpace(description)) description = "Transacción OFX";

                transactions.Add(new Transaction
                {
                    Date = date,
                    Description = description,
                    Amount = Math.Abs(amount),
                    IsIncome = amount > 0,
                    Category = "Sin Clasificar" // Default
                });
            }

            return transactions;
        }

        private string ExtractTag(string content, string tagName)
        {
            var match = Regex.Match(content, $"<{tagName}>(.*?)(<|$)", RegexOptions.Singleline);
            return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
        }
    }
}