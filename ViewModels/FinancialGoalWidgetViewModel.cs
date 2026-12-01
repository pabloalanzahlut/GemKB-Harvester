using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace FinanzasPersonal.ViewModels
{
    public partial class FinancialGoalWidgetViewModel : BaseViewModel
    {
        [ObservableProperty]
        private List<GoalDisplayItem> _goals = new();

        [ObservableProperty]
        private bool _hasGoals;

        public FinancialGoalWidgetViewModel()
        {
        }

        public System.Threading.Tasks.Task LoadGoalsAsync()
        {
            try
            {
                var goals = LoadSampleGoals();
                Goals = goals.Select(g => CreateGoalDisplayItem(g)).ToList();
                HasGoals = Goals.Any();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando metas: {ex.Message}");
            }
            return System.Threading.Tasks.Task.CompletedTask;
        }

        private List<GoalDisplayItem> LoadSampleGoals()
        {
            return new List<GoalDisplayItem>
            {
                new GoalDisplayItem
                {
                    Id = 1,
                    Name = "Fondo de Emergencia",
                    TargetAmount = 10000,
                    CurrentAmount = 4500,
                    ProgressPercentage = 45,
                    TargetDate = DateTime.Now.AddMonths(6),
                    DaysRemaining = 180,
                    IsOnTrack = true,
                    OnTrackStatus = "On Track",
                    OnTrackColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")),
                    ProgressColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366f1")),
                    FormattedProgress = "4.500 / 10.000"
                },
                new GoalDisplayItem
                {
                    Id = 2,
                    Name = "Vacaciones",
                    TargetAmount = 3000,
                    CurrentAmount = 1200,
                    ProgressPercentage = 40,
                    TargetDate = DateTime.Now.AddMonths(4),
                    DaysRemaining = 120,
                    IsOnTrack = true,
                    OnTrackStatus = "On Track",
                    OnTrackColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")),
                    ProgressColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366f1")),
                    FormattedProgress = "1.200 / 3.000"
                },
                new GoalDisplayItem
                {
                    Id = 3,
                    Name = "Nuevo Computador",
                    TargetAmount = 2000,
                    CurrentAmount = 800,
                    ProgressPercentage = 40,
                    TargetDate = DateTime.Now.AddMonths(8),
                    DaysRemaining = 240,
                    IsOnTrack = false,
                    OnTrackStatus = "Atrasado",
                    OnTrackColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444")),
                    ProgressColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366f1")),
                    FormattedProgress = "800 / 2.000"
                }
            };
        }

        private GoalDisplayItem CreateGoalDisplayItem(GoalDisplayItem goal)
        {
            return goal;
        }
    }

    public class GoalDisplayItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal TargetAmount { get; set; }
        public decimal CurrentAmount { get; set; }
        public double ProgressPercentage { get; set; }
        public DateTime TargetDate { get; set; }
        public int DaysRemaining { get; set; }
        public bool IsOnTrack { get; set; }
        public string OnTrackStatus { get; set; } = string.Empty;
        public SolidColorBrush OnTrackColor { get; set; } = Brushes.Gray;
        public SolidColorBrush ProgressColor { get; set; } = Brushes.Gray;
        public string FormattedProgress { get; set; } = string.Empty;
    }
}
