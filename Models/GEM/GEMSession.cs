using System.Collections.ObjectModel;

namespace FinanzasPersonal.Models.GEM
{
    public class GEMSession
    {
        public Guid SessionId { get; set; } = Guid.NewGuid();
        public DateTime StartTime { get; set; } = DateTime.Now;
        public WealthOSModule? CurrentModule { get; set; }
        public ExpertRole? ActiveExpert { get; set; }
        public ObservableCollection<ExpertMessage> ConversationHistory { get; set; } = new();
        public UserFinancialData? UserData { get; set; }
        public IPSDocument? CurrentIPS { get; set; }
        public OnePagePlan? CurrentOnePagePlan { get; set; }
        public List<ModuleProgress> ModuleProgress { get; set; } = new();
    }

    public class ExpertMessage
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public ExpertRole ExpertRole { get; set; }
        public string ExpertName { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public MessageType Type { get; set; }
        public WealthOSModule? SourceModule { get; set; }
        public bool IsMultiExpert { get; set; }
    }

    public enum MessageType
    {
        Question,
        Analysis,
        Recommendation,
        Alert,
        ActionItem,
        Deliverable
    }

    public class ModuleProgress
    {
        public WealthOSModule Module { get; set; }
        public CompletionStatus Status { get; set; }
        public DateTime? CompletedDate { get; set; }
        public string Notes { get; set; } = string.Empty;
        public double ProgressPercentage { get; set; }
    }

    public enum CompletionStatus
    {
        NotStarted,
        InProgress,
        PendingReview,
        Completed
    }
}
