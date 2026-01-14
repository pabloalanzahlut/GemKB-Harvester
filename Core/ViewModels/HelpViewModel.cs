using CommunityToolkit.Mvvm.ComponentModel;

namespace FinanzasPersonal.Core.ViewModels
{
    public class HelpViewModel : ObservableObject
    {
        public string AppVersion => "2.0.0";
        public string Developer => "Alan Henselane";
        
        public string QuickStartGuide => 
@"1. Carga tu 'Presupuesto anual.xlsx' usando el botón 'Importar Excel'.
2. Ve a 'AI Advisor' y pregunta sobre tu situación financiera.
3. Usa 'YouTube Transcription' para agregar conocimiento externo.
4. Revisa el Dashboard para ver tus métricas en tiempo real.

Nota: Todos los datos se procesan localmente.";
    }
}