using CommunityToolkit.Mvvm.ComponentModel;
using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM
{
    public partial class GEMSessionManager : ObservableObject, IGEMSessionManager
    {
        [ObservableProperty]
        private GEMSession _currentSession = new();

        private readonly Dictionary<WealthOSModule, IModuleExecutor> _moduleExecutors;
        private readonly Dictionary<ExpertRole, IExpertAdvisor> _expertAdvisors;
        private readonly IIPSGenerator _ipsGenerator;
        private readonly IOnePagePlanGenerator _onePagePlanGenerator;

        public GEMSessionManager(
            Dictionary<WealthOSModule, IModuleExecutor> moduleExecutors,
            Dictionary<ExpertRole, IExpertAdvisor> expertAdvisors,
            IIPSGenerator ipsGenerator,
            IOnePagePlanGenerator onePagePlanGenerator)
        {
            _moduleExecutors = moduleExecutors;
            _expertAdvisors = expertAdvisors;
            _ipsGenerator = ipsGenerator;
            _onePagePlanGenerator = onePagePlanGenerator;
        }

        public void StartNewSession()
        {
            CurrentSession = new GEMSession
            {
                SessionId = Guid.NewGuid(),
                StartTime = DateTime.Now,
                ConversationHistory = new System.Collections.ObjectModel.ObservableCollection<ExpertMessage>()
            };

            foreach (WealthOSModule module in Enum.GetValues<WealthOSModule>())
            {
                CurrentSession.ModuleProgress.Add(new ModuleProgress
                {
                    Module = module,
                    Status = CompletionStatus.NotStarted,
                    ProgressPercentage = 0
                });
            }

            var welcomeMessage = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Arquitecto Financiero FIRE",
                Content = "Bienvenido al Consejo de Administración Personal (C.A.P.) Élite. " +
                          "Somos un equipo de 5 expertos con más de 10 años de experiencia cada uno, " +
                          "integrados para guiarte en la construcción de tu Investment Policy Statement (IPS) " +
                          "y One-Page Plan. ¿En qué Módulo o Entregable del Wealth OS necesitas hoy nuestra experiencia combinada?",
                Timestamp = DateTime.Now,
                Type = MessageType.Question,
                IsMultiExpert = true
            };

            AddMessage(welcomeMessage);
        }

        public void SetActiveModule(WealthOSModule module)
        {
            CurrentSession.CurrentModule = module;

            var moduleInfo = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Arquitecto Financiero FIRE",
                Content = $"Entrando al {module.GetDisplayName()}. {module.GetDescription()}",
                Timestamp = DateTime.Now,
                Type = MessageType.Analysis,
                SourceModule = module
            };

            AddMessage(moduleInfo);

            var progress = GetModuleProgress(module);
            progress.Status = CompletionStatus.InProgress;
        }

        public void SetActiveExpert(ExpertRole expert)
        {
            CurrentSession.ActiveExpert = expert;
        }

        public void AddMessage(ExpertMessage message)
        {
            CurrentSession.ConversationHistory.Add(message);
        }

        public void UpdateUserData(UserFinancialData data)
        {
            CurrentSession.UserData = data;

            var analysis = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Arquitecto Financiero FIRE",
                Content = $"Datos actualizados. Resumen: Ingresos: {data.MonthlyIncome:C}, " +
                          $"Gastos: {data.MonthlyExpenses:C}, Patrimonio Neto: {data.NetWorth:C}, " +
                          $"Tasa de Ahorro: {data.SavingsRate:P1}",
                Timestamp = DateTime.Now,
                Type = MessageType.Analysis
            };

            AddMessage(analysis);
        }

        public void GenerateIPS()
        {
            if (CurrentSession.UserData == null)
            {
                var error = new ExpertMessage
                {
                    MessageId = Guid.NewGuid(),
                    ExpertRole = ExpertRole.FinancialArchitect,
                    ExpertName = "Arquitecto Financiero FIRE",
                    Content = "No puedo generar el IPS sin datos financieros del usuario.",
                    Timestamp = DateTime.Now,
                    Type = MessageType.Alert
                };
                AddMessage(error);
                return;
            }

            CurrentSession.CurrentIPS = _ipsGenerator.GenerateIPS(CurrentSession.UserData);

            var ipsMessage = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Arquitecto Financiero FIRE",
                Content = "Investment Policy Statement (IPS) generado correctamente. " +
                          $"Objetivo: {CurrentSession.CurrentIPS.Objectives.PrimaryGoal}, " +
                          $"Horizonte: {CurrentSession.CurrentIPS.Objectives.TimeHorizonYears} años",
                Timestamp = DateTime.Now,
                Type = MessageType.Deliverable
            };

            AddMessage(ipsMessage);
        }

        public void GenerateOnePagePlan()
        {
            if (CurrentSession.UserData == null)
            {
                var error = new ExpertMessage
                {
                    MessageId = Guid.NewGuid(),
                    ExpertRole = ExpertRole.FinancialArchitect,
                    ExpertName = "Arquitecto Financiero FIRE",
                    Content = "No puedo generar el One-Page Plan sin datos financieros del usuario.",
                    Timestamp = DateTime.Now,
                    Type = MessageType.Alert
                };
                AddMessage(error);
                return;
            }

            CurrentSession.CurrentOnePagePlan = _onePagePlanGenerator.GenerateOnePagePlan(
                CurrentSession.UserData, CurrentSession.CurrentIPS);

            var planMessage = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Arquitecto Financiero FIRE",
                Content = "One-Page Plan financiero generado. Incluye resumen ejecutivo, " +
                          "estrategia de inversión y plan de acción semanal.",
                Timestamp = DateTime.Now,
                Type = MessageType.Deliverable
            };

            AddMessage(planMessage);
        }

        public List<ExpertMessage> GetConversationHistory()
        {
            return CurrentSession.ConversationHistory.ToList();
        }

        public ModuleProgress GetModuleProgress(WealthOSModule module)
        {
            return CurrentSession.ModuleProgress.First(m => m.Module == module);
        }

        public void CompleteModule(WealthOSModule module)
        {
            var progress = GetModuleProgress(module);
            progress.Status = CompletionStatus.Completed;
            progress.CompletedDate = DateTime.Now;
            progress.ProgressPercentage = 100;

            var completeMessage = new ExpertMessage
            {
                MessageId = Guid.NewGuid(),
                ExpertRole = ExpertRole.FinancialArchitect,
                ExpertName = "Arquitecto Financiero FIRE",
                Content = $"{module.GetDisplayName()} completado.",
                Timestamp = DateTime.Now,
                Type = MessageType.Recommendation,
                SourceModule = module
            };

            AddMessage(completeMessage);
        }
    }
}
