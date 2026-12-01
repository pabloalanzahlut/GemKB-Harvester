using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace FinanzasPersonal.ViewModels
{
    public partial class RiskAssessmentViewModel : ObservableObject
    {
        private readonly RiskAssessmentService _service;

        [ObservableProperty]
        private RiskProfile? _currentProfile;

        [ObservableProperty]
        private ObservableCollection<RiskQuestion> _questions = new();

        [ObservableProperty]
        private bool _isAssessmentActive = false;

        [ObservableProperty]
        private bool _hasResults = false;

        public RiskAssessmentViewModel()
        {
            var dataService = new SqliteDataService();
            _service = new RiskAssessmentService(dataService);
        }

        public async Task LoadDataAsync()
        {
            CurrentProfile = await _service.GetLatestProfileAsync();
            HasResults = CurrentProfile != null;
            IsAssessmentActive = !HasResults;
            
            if (IsAssessmentActive)
            {
                StartNewAssessment();
            }
        }

        [RelayCommand]
        public void StartNewAssessment()
        {
            Questions.Clear();
            var qs = _service.GetAssessmentQuestions();
            foreach (var q in qs) Questions.Add(q);
            
            IsAssessmentActive = true;
            HasResults = false;
            CurrentProfile = null;
        }

        [RelayCommand]
        public async Task SubmitAssessment()
        {
            // Validar que todas las preguntas tengan respuesta
            if (Questions.Any(q => q.SelectedOption == null))
            {
                MessageBox.Show("Por favor responde todas las preguntas.", "Incompleto", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var profile = _service.CalculateProfile(Questions.ToList());
            await _service.SaveProfileAsync(profile);

            CurrentProfile = profile;
            IsAssessmentActive = false;
            HasResults = true;
        }

        [RelayCommand]
        public void SelectOption(object parameter)
        {
            // Helper para binding desde la vista si es necesario
            if (parameter is object[] values && values.Length == 2)
            {
                var question = values[0] as RiskQuestion;
                var option = values[1] as RiskOption;
                if (question != null) question.SelectedOption = option;
            }
        }
    }
}