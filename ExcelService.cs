using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class ExcelService : IExcelService
    {
        public async Task<List<Transaction>> ImportDataAsync(string filePath)
        {
            return await Task.Run(() =>
            {
                var list = new List<Transaction>();
                try
                {
                    // Micro-proceso 1: Validación de Archivo
                    if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                        throw new FileNotFoundException("El archivo especificado no existe.", filePath);

                    var lines = File.ReadAllLines(filePath);
                    if (lines.Length <= 1) return list; // Archivo vacío o solo cabecera

                    // Micro-proceso 2: Parsing Resiliente (Línea por línea)
                    for (int i = 1; i < lines.Length; i++)
                    {
                        var line = lines[i];
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        try
                        {
                            var parts = line.Split(','); // Soporte básico CSV
                            if (parts.Length < 4) continue;

                            // Validación defensiva de tipos
                            if (!DateTime.TryParse(parts[0], out var date)) continue;
                            var desc = parts[1].Trim('"');
                            var cat = parts[2].Trim('"');
                            
                            // Parsing robusto con múltiples culturas
                            var amount = ParseDecimalWithCultureSupport(parts[3].Trim('"'));

                            // Detección de tipo (si existe columna, sino inferir)
                            var type = amount < 0 ? TransactionType.Gasto : TransactionType.Ingreso;
                            if (parts.Length > 4 && Enum.TryParse<TransactionType>(parts[4], out var parsedType))
                            {
                                type = parsedType;
                            }

                            list.Add(new Transaction
                            {
                                Date = date,
                                Description = desc,
                                Category = cat,
                                Amount = Math.Abs(amount), // Regla de negocio: Montos absolutos
                                Type = type
                            });
                        }
                        catch
                        {
                            // Excepción controlada: Ignorar solo la fila corrupta
                            continue;
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Excepción crítica: Error de acceso o lectura global
                    throw new Exception($"Error crítico al importar datos: {ex.Message}", ex);
                }
                return list;
            });
        }

        private decimal ParseDecimalWithCultureSupport(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value cannot be null or empty");

            // Remove common thousand separators and whitespace
            var cleanedValue = value.Replace(" ", "").Trim();

            // Try parsing with invariant culture (uses '.' as decimal separator)
            if (decimal.TryParse(cleanedValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
                return result;

            // Try parsing with Spanish culture (uses ',' as decimal separator, '.' as thousand separator)
            var esCulture = CultureInfo.GetCultureInfo("es-ES");
            if (decimal.TryParse(cleanedValue, NumberStyles.Any, esCulture, out result))
                return result;

            // Try parsing with various culture formats
            var cultures = new[]
            {
                CultureInfo.GetCultureInfo("en-US"), // 1,234.56
                CultureInfo.GetCultureInfo("de-DE"), // 1.234,56
                CultureInfo.GetCultureInfo("fr-FR"), // 1 234,56
                CultureInfo.GetCultureInfo("it-IT"), // 1.234,56
                CultureInfo.GetCultureInfo("pt-BR")  // 1.234,56
            };

            foreach (var culture in cultures)
            {
                if (decimal.TryParse(cleanedValue, NumberStyles.Currency | NumberStyles.AllowThousands, culture, out result))
                    return result;
            }

            throw new FormatException($"Unable to parse decimal value: '{value}'");
        }

        public async Task ExportDataAsync(string filePath, IEnumerable<Transaction> data)
        {
            await Task.Run(() =>
            {
                // Micro-proceso 3: Exportación Segura
                var lines = new List<string> { "Date,Description,Category,Amount,Type" };
                lines.AddRange(data.Select(t => $"{t.Date:yyyy-MM-dd},\"{t.Description}\",\"{t.Category}\",{t.Amount},{t.Type}"));
                File.WriteAllLines(filePath, lines);
            });
        }
    }
}