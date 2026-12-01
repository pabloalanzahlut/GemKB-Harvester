using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models.GEM;
using FinanzasPersonal.Services.GEM;
using System.Collections.ObjectModel;

namespace FinanzasPersonal.ViewModels.GEM
{
    public partial class GEMDashboardViewModel : ObservableObject
    {
        private readonly IGEMSessionManager _sessionManager;

        [ObservableProperty]
        private GEMSession? _currentSession;

        [ObservableProperty]
        private ObservableCollection<ExpertMessage> _conversationHistory = new();

        [ObservableProperty]
        private ObservableCollection<WealthOSModule> _availableModules = new();

        [ObservableProperty]
        private WealthOSModule? _selectedModule;

        [ObservableProperty]
        private ObservableCollection<ModuleProgress> _moduleProgress = new();

        [ObservableProperty]
        private string _userInput = string.Empty;

        [ObservableProperty]
        private bool _isProcessing;

        [ObservableProperty]
        private UserFinancialData _userData = new();

        [ObservableProperty]
        private string _currentExpert = "Arquitecto Financiero FIRE";

        public GEMDashboardViewModel(IGEMSessionManager sessionManager)
        {
            _sessionManager = sessionManager;
            InitializeModules();
            StartNewSession();
        }

        private void InitializeModules()
        {
            foreach (WealthOSModule module in Enum.GetValues<WealthOSModule>())
            {
                AvailableModules.Add(module);
            }
        }

        private void StartNewSession()
        {
            _sessionManager.StartNewSession();
            CurrentSession = _sessionManager.CurrentSession;
            UpdateFromSession();
        }

        private void UpdateFromSession()
        {
            if (CurrentSession != null)
            {
                ConversationHistory = CurrentSession.ConversationHistory;
                ModuleProgress = new ObservableCollection<ModuleProgress>(CurrentSession.ModuleProgress);
            }
        }

        [RelayCommand]
        private async Task SendMessage()
        {
            if (string.IsNullOrWhiteSpace(UserInput) || IsProcessing)
                return;

            IsProcessing = true;
            var input = UserInput;
            UserInput = string.Empty;

            await Task.Run(() =>
            {
                ProcessUserInput(input);
            });

            IsProcessing = false;
        }

        private void ProcessUserInput(string input)
        {
            var lowerInput = input.ToLower();

            if (lowerInput.Contains("módulo 1") || lowerInput.Contains("modulo 1") || lowerInput.Contains("diagnóstico"))
            {
                SelectModule(WealthOSModule.Module01_Diagnostico);
                AddSystemMessage("Entrando al Módulo 1: Diagnóstico Inicial");
            }
            else if (lowerInput.Contains("módulo 2") || lowerInput.Contains("modulo 2") || lowerInput.Contains("cash flow"))
            {
                SelectModule(WealthOSModule.Module02_CashFlow);
                AddSystemMessage("Entrando al Módulo 2: Cash Flow y Automatización");
            }
            else if (lowerInput.Contains("módulo 3") || lowerInput.Contains("modulo 3") || lowerInput.Contains("riesgo") || lowerInput.Contains("psicología"))
            {
                SelectModule(WealthOSModule.Module03_PerfilRiesgo);
                AddSystemMessage("Entrando al Módulo 3: Perfil de Riesgo y Psicología");
            }
            else if (lowerInput.Contains("ips") || lowerInput.Contains("investment policy"))
            {
                _sessionManager.GenerateIPS();
                AddSystemMessage("Investment Policy Statement (IPS) generado");
            }
            else if (lowerInput.Contains("one-page") || lowerInput.Contains("one page") || lowerInput.Contains("plan"))
            {
                _sessionManager.GenerateOnePagePlan();
                AddSystemMessage("One-Page Plan generado");
            }
            else
            {
                AddUserMessage(input);
                AddExpertResponse(input);
            }

            UpdateFromSession();
        }

        private void AddUserMessage(string content)
        {
            var message = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.PersonalFinanceExpert,
                ExpertName = "Usuario",
                Content = content,
                Timestamp = DateTime.Now,
                Type = MessageType.Question
            };
            _sessionManager.AddMessage(message);
        }

        private void AddExpertResponse(string input)
        {
            var response = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = CurrentExpert,
                Content = GenerateResponse(input),
                Timestamp = DateTime.Now,
                Type = MessageType.Analysis,
                IsMultiExpert = true
            };
            _sessionManager.AddMessage(response);
        }

        private void AddSystemMessage(string content)
        {
            var message = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Sistema GEM",
                Content = content,
                Timestamp = DateTime.Now,
                Type = MessageType.ActionItem
            };
            _sessionManager.AddMessage(message);
        }

        private string GenerateResponse(string input)
        {
            var lowerInput = input.ToLower();

            if (lowerInput.Contains("ayuda") || lowerInput.Contains("help"))
            {
                return "Soy tu Consejo de Administración Personal (C.A.P.) Élite. " +
                       "Podemos trabajar en cualquiera de los 12 módulos del Wealth OS. " +
                       "También puedo generar tu Investment Policy Statement (IPS) o One-Page Plan. " +
                       "¿En qué necesitas ayuda?";
            }

            if (lowerInput.Contains("error") || lowerInput.Contains("problema"))
            {
                return "Entiendo que tienes un problema. Por favor describe los detalles " +
                       "para que el C.A.P. pueda analizar y darte una recomendación específica.";
            }

            return "Gracias por tu consulta. El Consejo de Administración Personal está analizando tu solicitud. " +
                   "Para darte la mejor recomendación, necesito más contexto sobre tu situación financiera actual. " +
                   "¿Podrías proporcionarme más detalles?";
        }

        partial void OnSelectedModuleChanged(WealthOSModule? value)
        {
            if (value.HasValue)
            {
                SelectModule(value.Value);
            }
        }

        private void SelectModule(WealthOSModule module)
        {
            _sessionManager.SetActiveModule(module);
            SelectedModule = module;
            UpdateFromSession();
        }

        [RelayCommand]
        private void GenerateIPS()
        {
            _sessionManager.GenerateIPS();
            UpdateFromSession();
        }

        [RelayCommand]
        private void GenerateOnePagePlan()
        {
            _sessionManager.GenerateOnePagePlan();
            UpdateFromSession();
        }

        [RelayCommand]
        private void StartOver()
        {
            StartNewSession();
        }
    }
}
