using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class AlertService : IAlertService
    {
        private readonly string _dataFolder;
        private readonly string _rulesFile;
        private readonly string _alertsFile;
        private List<AlertRule> _rules = new();
        private List<FinancialAlert> _alerts = new();

        public event Action<FinancialAlert>? OnAlertTriggered;
        public event Action? OnAlertsChanged;

        public AlertService()
        {
            _dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FinanzasPersonal",
                "alerts"
            );
            _rulesFile = Path.Combine(_dataFolder, "alertrules.json");
            _alertsFile = Path.Combine(_dataFolder, "alerts_history.json");
            Directory.CreateDirectory(_dataFolder);
            LoadRulesAsync().Wait();
            LoadAlertsAsync().Wait();
        }

        public async Task<List<AlertRule>> GetRulesAsync()
        {
            return await Task.FromResult(_rules.ToList());
        }

        public async Task SaveRuleAsync(AlertRule rule)
        {
            if (rule.Id == 0)
            {
                rule.Id = _rules.Count > 0 ? _rules.Max(r => r.Id) + 1 : 1;
                rule.CreatedAt = DateTime.Now;
                _rules.Add(rule);
            }
            else
            {
                var index = _rules.FindIndex(r => r.Id == rule.Id);
                if (index >= 0)
                {
                    _rules[index] = rule;
                }
            }
            await SaveRulesAsync();
            OnAlertsChanged?.Invoke();
        }

        public async Task DeleteRuleAsync(int ruleId)
        {
            _rules.RemoveAll(r => r.Id == ruleId);
            await SaveRulesAsync();
            OnAlertsChanged?.Invoke();
        }

        public async Task<List<FinancialAlert>> GetActiveAlertsAsync()
        {
            return await Task.FromResult(_alerts.Where(a => !a.IsDismissed).OrderByDescending(a => a.TriggeredAt).ToList());
        }

        public async Task<List<FinancialAlert>> GetAllAlertsAsync()
        {
            return await Task.FromResult(_alerts.OrderByDescending(a => a.TriggeredAt).ToList());
        }

        public async Task DismissAlertAsync(Guid alertId)
        {
            var alert = _alerts.FirstOrDefault(a => a.Id == alertId);
            if (alert != null)
            {
                alert.IsDismissed = true;
                await SaveAlertsAsync();
                OnAlertsChanged?.Invoke();
            }
        }

        public async Task ClearAllAlertsAsync()
        {
            foreach (var alert in _alerts)
            {
                alert.IsDismissed = true;
            }
            await SaveAlertsAsync();
            OnAlertsChanged?.Invoke();
        }

        public async Task<List<FinancialAlert>> EvaluateRulesAsync(List<Transaction> transactions)
        {
            var triggeredAlerts = new List<FinancialAlert>();
            var enabledRules = _rules.Where(r => r.IsEnabled).ToList();

            foreach (var rule in enabledRules)
            {
                var categoryTransactions = transactions
                    .Where(t => t.Category.Equals(rule.Category, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                decimal currentValue = CalculateCategoryValue(categoryTransactions, rule);

                if (EvaluateCondition(currentValue, rule.Threshold, rule.Condition))
                {
                    var alert = new FinancialAlert
                    {
                        RuleId = rule.Id,
                        RuleName = rule.Name,
                        Priority = rule.Priority,
                        Title = GenerateAlertTitle(rule, currentValue),
                        Message = GenerateAlertMessage(rule, currentValue),
                        CurrentValue = currentValue,
                        Threshold = rule.Threshold,
                        Category = rule.Category,
                        TriggeredAt = DateTime.Now
                    };

                    if (!AlertExists(alert))
                    {
                        triggeredAlerts.Add(alert);
                        _alerts.Add(alert);
                        rule.LastTriggeredAt = DateTime.Now;
                        rule.TriggerCount++;
                    }
                }
            }

            if (triggeredAlerts.Any())
            {
                await SaveAlertsAsync();
                await SaveRulesAsync();
                foreach (var alert in triggeredAlerts)
                {
                    OnAlertTriggered?.Invoke(alert);
                }
                OnAlertsChanged?.Invoke();
            }

            return triggeredAlerts;
        }

        private decimal CalculateCategoryValue(List<Transaction> transactions, AlertRule rule)
        {
            if (!transactions.Any())
                return 0;

            return rule.Condition == AlertCondition.LessThan
                ? transactions.Max(t => Math.Abs(t.Amount))
                : transactions.Sum(t => Math.Abs(t.Amount));
        }

        private bool EvaluateCondition(decimal currentValue, decimal threshold, AlertCondition condition)
        {
            return condition switch
            {
                AlertCondition.GreaterThan => currentValue > threshold,
                AlertCondition.LessThan => currentValue < threshold,
                AlertCondition.Equals => currentValue == threshold,
                AlertCondition.GreaterThanOrEquals => currentValue >= threshold,
                AlertCondition.LessThanOrEquals => currentValue <= threshold,
                _ => false
            };
        }

        private bool AlertExists(FinancialAlert newAlert)
        {
            var oneHourAgo = DateTime.Now.AddHours(-1);
            return _alerts.Any(a =>
                a.RuleId == newAlert.RuleId &&
                a.TriggeredAt > oneHourAgo &&
                !a.IsDismissed);
        }

        private string GenerateAlertTitle(AlertRule rule, decimal currentValue)
        {
            var conditionText = rule.Condition switch
            {
                AlertCondition.GreaterThan => "supera",
                AlertCondition.LessThan => "está por debajo de",
                AlertCondition.Equals => "iguala",
                AlertCondition.GreaterThanOrEquals => "supera o iguala",
                AlertCondition.LessThanOrEquals => "está por debajo o iguala",
                _ => "alcanza"
            };
            return $"Alerta: {rule.Category} {conditionText} €{ruleThresholdText(rule)}";
        }

        private string GenerateAlertMessage(AlertRule rule, decimal currentValue)
        {
            var difference = Math.Abs(currentValue - rule.Threshold);
            var direction = currentValue > rule.Threshold ? "por encima" : "por debajo";
            return $"El total de '{rule.Category}' ({currentValue:C}) está {direction} del umbral ({rule.Threshold:C}). Diferencia: {difference:C}";
        }

        private string ruleThresholdText(AlertRule rule)
        {
            return rule.Condition switch
            {
                AlertCondition.GreaterThan => $">{rule.Threshold}",
                AlertCondition.LessThan => $"<{rule.Threshold}",
                AlertCondition.Equals => $"={rule.Threshold}",
                AlertCondition.GreaterThanOrEquals => $">={rule.Threshold}",
                AlertCondition.LessThanOrEquals => $"<={rule.Threshold}",
                _ => rule.Threshold.ToString()
            };
        }

        private async Task LoadRulesAsync()
        {
            if (!File.Exists(_rulesFile))
            {
                _rules = GetDefaultRules();
                await SaveRulesAsync();
                return;
            }

            try
            {
                var json = await File.ReadAllTextAsync(_rulesFile);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _rules = JsonSerializer.Deserialize<List<AlertRule>>(json, options) ?? GetDefaultRules();
                }
                else
                {
                    _rules = GetDefaultRules();
                }
            }
            catch
            {
                _rules = GetDefaultRules();
            }
        }

        private async Task SaveRulesAsync()
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(_rules, options);
            await File.WriteAllTextAsync(_rulesFile, json);
        }

        private async Task LoadAlertsAsync()
        {
            if (!File.Exists(_alertsFile))
            {
                _alerts = new List<FinancialAlert>();
                return;
            }

            try
            {
                var json = await File.ReadAllTextAsync(_alertsFile);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _alerts = JsonSerializer.Deserialize<List<FinancialAlert>>(json, options) ?? new List<FinancialAlert>();
                }
                else
                {
                    _alerts = new List<FinancialAlert>();
                }
            }
            catch
            {
                _alerts = new List<FinancialAlert>();
            }
        }

        private async Task SaveAlertsAsync()
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(_alerts, options);
            await File.WriteAllTextAsync(_alertsFile, json);
        }

        private List<AlertRule> GetDefaultRules()
        {
            return new List<AlertRule>
            {
                new AlertRule
                {
                    Id = 1,
                    Name = "Gasto Ocio Alto",
                    Description = "Alerta cuando el gasto en ocio supera €500",
                    Category = "Ocio",
                    Threshold = 500,
                    Condition = AlertCondition.GreaterThan,
                    IsEnabled = true,
                    Priority = AlertPriority.Medium,
                    CreatedAt = DateTime.Now
                },
                new AlertRule
                {
                    Id = 2,
                    Name = "Gasto Supermercado Alto",
                    Description = "Alerta cuando el gasto en supermercado supera €300",
                    Category = "Supermercado",
                    Threshold = 300,
                    Condition = AlertCondition.GreaterThan,
                    IsEnabled = true,
                    Priority = AlertPriority.Low,
                    CreatedAt = DateTime.Now
                },
                new AlertRule
                {
                    Id = 3,
                    Name = "Ahorro Bajo",
                    Description = "Alerta cuando el ahorro mensual es inferior a €100",
                    Category = "Ahorro",
                    Threshold = 100,
                    Condition = AlertCondition.LessThan,
                    IsEnabled = true,
                    Priority = AlertPriority.High,
                    CreatedAt = DateTime.Now
                }
            };
        }
    }
}
