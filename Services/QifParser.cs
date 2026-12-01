using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using System.Globalization;

namespace FinanzasPersonal.Services
{
    public class QifParser
    {
        public async Task<List<Transaction>> ParseAsync(string filePath)
        {
            var transactions = new List<Transaction>();
            var lines = await File.ReadAllLinesAsync(filePath);
            
            Transaction? currentTx = null;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                
                char code = line[0];
                string data = line.Substring(1).Trim();

                if (code == '!') // Header
                {
                    // !Type:Bank, etc.
                    continue;
                }

                if (code == '^') // Fin de registro
                {
                    if (currentTx != null)
                    {
                        transactions.Add(currentTx);
                        currentTx = null;
                    }
                    continue;
                }

                if (currentTx == null) currentTx = new Transaction { Category = "Sin Clasificar" };

                switch (code)
                {
                    case 'D': // Fecha
                        if (DateTime.TryParse(data, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date) ||
                            DateTime.TryParse(data, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                        {
                            currentTx.Date = date;
                        }
                        break;
                    case 'T': // Monto
                        if (decimal.TryParse(data, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount))
                        {
                            currentTx.Amount = Math.Abs(amount);
                            currentTx.IsIncome = amount > 0;
                        }
                        break;
                    case 'P': // Payee (Descripción)
                        currentTx.Description = data;
                        break;
                    case 'M': // Memo
                        if (string.IsNullOrEmpty(currentTx.Description)) currentTx.Description = data;
                        else currentTx.Description += $" ({data})";
                        break;
                    case 'L': // Categoría
                        currentTx.Category = data;
                        break;
                }
            }

            return transactions;
        }
    }
}