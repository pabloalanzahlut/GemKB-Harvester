# Guía de Integración - FinanzasPersonal

## 📋 Tabla de Contenidos
1. [Resumen del Proyecto](#resumen-del-proyecto)
2. [Arquitectura](#arquitectura)
3. [Servicios Principales](#servicios-principales)
4. [Contratos de API](#contratos-de-api)
5. [Ejemplos de Uso](#ejemplos-de-uso)
6. [Patrones de Integración](#patrones-de-integración)
7. [Configuración](#configuración)
8. [Testing](#testing)

---

## Resumen del Proyecto

**FinanzasPersonal** es una aplicación de gestión financiera personal con capacidades de inteligencia artificial local. El sistema está construido sobre .NET 8 con WPF para la interfaz de usuario y utiliza SQLite como base de datos embebida.

### Características Principales
- 📊 Gestión de transacciones financieras
- 📹 Transcripción y procesamiento de videos de YouTube
- 🧠 Motor de conocimiento con IA local (Ollama)
- 📈 Análisis avanzado de finanzas personales
- 📋 Exportación a múltiples formatos (Excel, PDF, CSV)
- 🔐 Encriptación AES-256-GCM para datos sensibles

---

## Arquitectura

```
FinanzasPersonal/
├── Core/
│   ├── ViewModels/      # MVVM ViewModels
│   ├── Services/        # Servicios de infraestructura
│   └── Infrastructure/  # Settings, Logging, etc.
├── Services/            # Lógica de negocio
├── Views/               # UI WPF (MVVM)
├── Models/              # Modelos de datos
└── Tests/               # Unit y E2E tests
```

### Patrón de Diseño
El proyecto sigue el patrón **MVVM (Model-View-ViewModel)** con inyección de dependencias:

```
┌─────────────┐     ┌──────────────┐     ┌─────────────┐
│   View      │◄───►│  ViewModel   │◄───►│   Service   │
│  (XAML)     │     │ (MVVM)       │     │ (Lógica)    │
└─────────────┘     └──────────────┘     └─────────────┘
       │                    │                    │
       │                    │                    ▼
       │                    │              ┌─────────────┐
       └───────────────────►│              │   SQLite    │
                            │              │  (Datos)    │
                            └─────────────►└─────────────┘
```

---

## Servicios Principales

### 1. SqliteDataService

Servicio central de acceso a datos. Todas las operaciones CRUD pasan por este servicio.

```csharp
// Inicialización
var dataService = new SqliteDataService();

// Transacciones
await dataService.AddTransactionAsync(transaction);
var transactions = await dataService.GetAllTransactionsAsync();

// Contexto KB
await dataService.AddKnowledgeEntryAsync(entry);
var entries = await dataService.GetAllKnowledgeEntriesAsync();

// Cola YouTube
await dataService.AddYouTubeQueueItemAsync(item);
var queue = await dataService.GetPendingYouTubeQueueItemsAsync();
```

**Ubicación:** `Services/SqliteDataService.cs`

### 2. YouTubeTranscriptionService

Obtiene y procesa transcripciones de videos de YouTube.

```csharp
var service = new YouTubeTranscriptionService(dataService);

// Obtener transcripción
var result = await service.FetchTranscriptAsync("https://youtube.com/watch?v=...");

// Procesar para KB
var processed = await service.ProcessWithSynthLearnAsync(transcript, title);

// Guardar en KB
var saveResult = await service.SaveToKnowledgeBaseAsync(processed, videoId, domain);
```

**Contrato:**
```csharp
public class TranscriptionResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string? Transcript { get; set; }
    public string? Title { get; set; }
}

public class SaveResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? FilePath { get; set; }
}
```

### 3. KnowledgeEngine

Motor de búsqueda semántica local basado en los 12 módulos Wealth OS.

```csharp
var engine = new KnowledgeEngine(configuration);

// Búsqueda básica
var result = await engine.QueryAsync("cómo invertir en ETFs", "Inversiones");

// Búsqueda con scoring
var results = await engine.QueryWithScoringAsync(
    query: "estrategias de ahorro", 
    category: "Finanzas", 
    topN: 5
);

// Búsqueda por módulo Wealth OS
var moduleResults = await engine.QueryByModuleAsync("presupuesto", moduleNumber: 2);
```

**Módulos Wealth OS:**
1. Diagnóstico Patrimonial
2. Cash Flow y Presupuesto
3. Psicología del Dinero
4. Hábitos y Productividad
5. Inversión Core
6. Vehículos de Inversión
7. Asignación de Activos
8. Rebalanceo
9. Resiliencia
10. Estructura Legal
11. KPIs y Reportes
12. Legado

### 4. EncryptionService

Encriptación AES-256-GCM para datos sensibles como API keys.

```csharp
var encryption = new EncryptionService("mi-secreto-maquina");

// Encriptar
var encrypted = encryption.Encrypt("mi-api-key-secreta");

// Desencriptar
var decrypted = encryption.Decrypt(encrypted);
```

### 5. YouTubeQueueViewModel

Gestiona la cola de procesamiento de videos con selección múltiple.

```csharp
// Agregar URL a la cola
await viewModel.AddToQueueAsync();

// Iniciar procesamiento
await viewModel.StartProcessingAsync();

// Selección múltiple
viewModel.SelectAllItems(true);
var selected = viewModel.QueueItems.Where(i => i.IsSelected);
await viewModel.ProcessSelectedAsync();
```

### 6. SettingsViewModel

Gestiona configuración persistente incluyendo API keys encriptadas.

```csharp
var settingsVM = new SettingsViewModel();

// Cambiar tema
settingsVM.Settings.Ui.DarkMode = true;

// Configurar monitoreo
settingsVM.Settings.Monitoring.MonitorIntervalMinutes = 5;

// Guardar API key encriptada
settingsVM.ApiKeyInput = "mi-api-key";
settingsVM.SaveApiKeyCommand.Execute(null);
```

---

## Contratos de API

### Modelos Principales

```csharp
// Transacción financiera
public class Transaction
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
    public decimal Amount { get; set; }
    public bool IsIncome { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Video de YouTube
public class YouTubeVideo
{
    public int Id { get; set; }
    public string Url { get; set; }
    public string Title { get; set; }
    public string Transcription { get; set; }
    public DateTime ProcessedDate { get; set; }
}

// Entrada de Knowledge Base
public class KnowledgeEntry
{
    public int Id { get; set; }
    public string KbId { get; set; }
    public string Domain { get; set; }
    public string Content { get; set; }
    public string? Source { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Item de cola YouTube
public class YouTubeQueueItem
{
    public int Id { get; set; }
    public string VideoUrl { get; set; }
    public string Title { get; set; }
    public string Status { get; set; } // Pending, Processing, Completed, Error
    public double Progress { get; set; }
    public string? Log { get; set; }
    public DateTime AddedDate { get; set; }
    public bool IsSelected { get; set; } // Para selección múltiple
}
```

### Interfaces de Servicio

```csharp
public interface IKnowledgeEngine
{
    Task<string> QueryAsync(string query, string category);
    Task ReloadBasesAsync();
    Task<IEnumerable<KnowledgeResult>> QueryWithScoringAsync(
        string query, string category, int topN = 5);
    Task<string> QueryByModuleAsync(string query, int moduleNumber);
}

public interface IFinancialAdvisor
{
    Task<string> GetAdviceAsync(string context, string query);
    Task<FinancialHealthReport> GetHealthReportAsync();
}

public interface IToastNotificationService
{
    void ShowSuccess(string title, string message);
    void ShowError(string title, string message);
    void ShowWarning(string title, string message);
    void ShowInfo(string title, string message);
}
```

---

## Ejemplos de Uso

### Ejemplo 1: Agregar Transacción y Consultar KB

```csharp
using var dataService = new SqliteDataService();
var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();
var knowledgeEngine = new KnowledgeEngine(config);

// 1. Agregar transacción
var transaction = new Transaction
{
    Date = DateTime.Now,
    Description = "Salario enero",
    Category = "Ingresos",
    Amount = 5000,
    IsIncome = true
};
await dataService.AddTransactionAsync(transaction);

// 2. Consultar KB sobre inversiones
var advice = await knowledgeEngine.QueryAsync(
    "cómo invertir mi salario", 
    "Inversiones"
);
Console.WriteLine(advice);
```

### Ejemplo 2: Procesar Video YouTube

```csharp
using var dataService = new SqliteDataService();
var transcriptionService = new YouTubeTranscriptionService(dataService);

// 1. Obtener transcripción
var result = await transcriptionService.FetchTranscriptAsync(
    "https://www.youtube.com/watch?v=dQw4w9WgXcQ"
);

if (result.Success)
{
    // 2. Procesar con IA local
    var processed = await transcriptionService.ProcessWithSynthLearnAsync(
        result.Transcript, 
        result.Title
    );
    
    // 3. Guardar en KB
    var saveResult = await transcriptionService.SaveToKnowledgeBaseAsync(
        processed, 
        result.VideoId, 
        "Inversiones"
    );
    
    Console.WriteLine(saveResult.Message);
}
```

### Ejemplo 3: Exportar a Excel

```csharp
using var dataService = new SqliteDataService();
var excelService = new ExcelService(dataService);

// 1. Obtener datos
var transactions = await dataService.GetAllTransactionsAsync();

// 2. Exportar
var filePath = await excelService.ExportToExcelAsync(
    transactions,
    "reporte_mensual.xlsx",
    "Reporte Mensual"
);

Console.WriteLine($"Exportado: {filePath}");
```

### Ejemplo 4: Configuración de API Key Encriptada

```csharp
var settingsVM = new SettingsViewModel();

// Guardar API key de forma segura
settingsVM.ApiKeyInput = "sk-1234567890abcdef";
settingsVM.SaveApiKeyCommand.Execute(null);

// Recuperar API key desencriptada
var apiKey = settingsVM.GetDecryptedApiKey();
```

### Ejemplo 5: Modo Offline

```csharp
var offlineService = new OfflineModeService(dataService);

// Activar modo offline
offlineService.EnableOfflineMode();

// Verificar estado
Console.WriteLine($"Modo offline: {offlineService.IsOfflineModeEnabled}");

// Contenido demo disponible offline
var demos = offlineService.GetDemoTranscriptions();
foreach (var demo in demos)
{
    Console.WriteLine($"Demo: {demo.Title}");
}

// Búsqueda local funciona sin internet
var results = await offlineService.SearchLocalKnowledgeAsync("ahorro");
```

---

## Patrones de Integración

### Patrón 1: Inyección de Dependencia

```csharp
// En App.xaml.cs o Startup
var services = new ServiceCollection();

// Singleton para datos
services.AddSingleton<SqliteDataService>();

// Transiente para servicios de negocio
services.AddTransient<YouTubeTranscriptionService>();
services.AddTransient<KnowledgeEngine>();

// Scoped para ViewModels
services.AddScoped<YouTubeViewModel>();
services.AddScoped<SettingsViewModel>();

var provider = services.BuildServiceProvider();
```

### Patrón 2: Repository Pattern

```csharp
// El SqliteDataService actúa como Repository central
public class TransaccionesRepository
{
    private readonly SqliteDataService _dataService;
    
    public TransaccionesRepository(SqliteDataService dataService)
    {
        _dataService = dataService;
    }
    
    public async Task<IEnumerable<Transaction>> GetByDateRange(
        DateTime from, DateTime to)
    {
        return (await _dataService.GetAllTransactionsAsync())
            .Where(t => t.Date >= from && t.Date <= to);
    }
}
```

### Patrón 3: Command Pattern

```csharp
// ViewModels usan RelayCommand de CommunityToolkit.Mvvm
public partial class YouTubeViewModel : ObservableObject
{
    [RelayCommand]
    private async Task AddToQueueAsync()
    {
        // Implementación del comando
    }
    
    [RelayCommand]
    private async Task StartProcessingAsync()
    {
        // Implementación del comando
    }
}

// Uso en XAML
// Command="{Binding AddToQueueCommand}"
```

### Patrón 4: Unit of Work

```csharp
// SqliteDataService implementa Unit of Work implícito
public class TransaccionService
{
    private readonly SqliteDataService _dataService;
    
    public TransaccionService(SqliteDataService dataService)
    {
        _dataService = dataService;
    }
    
    public async Task<bool> TransferirFondos(
        decimal monto, int cuentaOrigen, int cuentaDestino)
    {
        // Todo en una transacción atómica
        // Si algo falla, todo se revierte implícitamente por SQLite
    }
}
```

---

## Configuración

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=finanzas.db"
  },
  "AppSettings": {
    "DarkMode": true,
    "MonitorIntervalMinutes": 5,
    "ApiKeys": {
      "EncryptedApiKey": "",
      "HasStoredKey": false
    }
  },
  "Ollama": {
    "Url": "http://localhost:11434",
    "Model": "phi3"
  },
  "YouTube": {
    "YtDlpPath": "C:\\yt-dlp\\yt-dlp.exe"
  }
}
```

### Configuración de Tema

```csharp
var themeService = new ThemeService();
themeService.SetTheme(Theme.Dark); // o Theme.Light
```

---

## Testing

### Unit Tests

```csharp
// Ejemplo de test
public class TransaccionTests
{
    [Fact]
    public async Task AgregarTransaccion_ActualizaTotal()
    {
        // Arrange
        using var dataService = new SqliteDataService();
        var service = new TransaccionService(dataService);
        
        var transaccion = new Transaction
        {
            Amount = 1000,
            IsIncome = true
        };
        
        // Act
        await service.AgregarAsync(transaccion);
        var total = await service.GetTotalAsync();
        
        // Assert
        Assert.Equal(1000, total);
    }
}
```

### Integration Tests

```csharp
public class IntegrationTests
{
    [Fact]
    public async Task YouTubeWorkflow_EndToEnd()
    {
        // Test completo del flujo YouTube → KB
    }
    
    [Fact]
    public async Task OfflineMode_WorksWithoutInternet()
    {
        // Test del modo offline
    }
}
```

### Ejecutar Tests

```bash
# Todos los tests
dotnet test

# Tests específicos
dotnet test --filter "FullyQualifiedName~YouTube"
dotnet test --filter "FullyQualifiedName~KnowledgeEngine"

# Tests con cobertura
dotnet test --collect:"XPlat Code Coverage"
```

---

## Contribución

### Guidelines
1. Seguir patrón MVVM estrictamente
2. Agregar XML Docs a todas las APIs públicas
3. Mantener compatibilidad hacia atrás
4. Escribir tests para nuevas funcionalidades
5. Documentar cambios en CHANGELOG.md

### Code Style
```csharp
// Usar PascalCase para métodos y propiedades
public class MyService
{
    public void DoWork() { }
    public int Progress { get; }
}

// Usar camelCase para variables locales
var transactionList = new List<Transaction>();

// Constantes en MAYÚSCULAS
public const int MaxRetries = 3;
```

---

## Soporte

- **Documentación:** Consultar `docs/` folder
- **Issues:** GitHub Issues
- **Wiki:** [Wiki del proyecto](https://github.com/tu-repo/wiki)

---

*Última actualización: Febrero 2026*
*Versión: 2.1.0*
