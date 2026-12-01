# Arquitectura Técnica - FinanzPersonal / GemKB Harvester

## 1. Visión General del Sistema

FinanzPersonal (también conocido como GemKB Harvester) es una aplicación de escritorio desarrollada en .NET 9.0 con WPF/WinUI 3, diseñada para la gestión financiera personal combinada con capacidades de transcripción de videos de YouTube y gestión de base de conocimientos.

### 1.1 Objetivos de Arquitectura
- **Modularidad**: Separación clara de responsabilidades entre módulos
- **Escalabilidad**: Capacidad de extender funcionalidades sin modificar el núcleo
- **Rendimiento**: Operaciones asíncronas y optimizaciones específicas para SSD/HDD
- **Seguridad**: Cifrado AES-256-GCM para datos sensibles
- **Offline-First**: Funcionalidad completa sin conexión a internet

### 1.2 Stack Tecnológico Principal
| Componente | Tecnología | Versión |
|------------|------------|---------|
| Framework | .NET | 9.0 |
| UI Framework | WPF / WinUI 3 | Latest |
| Base de Datos | SQLite | 3.44+ |
| ORM | Entity Framework Core | 8.0.11 |
| Serialización | System.Text.Json | Built-in |
| UI Styling | Fluent Design | Custom |
| Excel Processing | EPPlus | 7.2.1 |
| Testing | xUnit | Latest |

---

## 2. Estructura del Proyecto

```
GemKB Harvester/
├── Core/                    # Núcleo del dominio
│   ├── Interfaces/         # Contratos de servicios
│   ├── Models/             # Modelos de dominio
│   └── Utilities/          # Utilidades del dominio
├── Services/               # Capa de servicios
│   ├── DataServices/      # Acceso a datos
│   ├── BusinessServices/  # Lógica de negocio
│   └── IntegrationServices/# Integraciones externas
├── ViewModels/             # MVVM ViewModels
├── Views/                  # Vistas XAML
├── Models/                 # Modelos de datos
├── Resources/              # Recursos embebidos
│   └── ExcelTemplates/    # Plantillas Excel
├── Tests/                  # Pruebas unitarias y E2E
├── scripts/               # Scripts de utilidad
├── docs/                  # Documentación
└── bin/                   # Compilados
```

---

## 3. Patrón de Arquitectura

### 3.1 MVVM (Model-View-ViewModel)
La aplicación sigue el patrón MVVM con CommunityToolkit.Mvvm:

```csharp
// ViewModel Base
public abstract class ViewModelBase : ObservableObject
{
    protected readonly ISettingsService _settings;
    protected readonly IToastService _toast;
    
    public virtual Task LoadAsync() => Task.CompletedTask;
}

// Ejemplo de ViewModel
public partial class DashboardViewModel : ViewModelBase
{
    [ObservableProperty]
    private FinancialSummary _summary;
    
    [ObservableProperty]
    private ObservableCollection<Transaction> _recentTransactions;
    
    [RelayCommand]
    private async Task RefreshDataAsync()
    {
        IsLoading = true;
        Summary = await _dataService.GetFinancialSummaryAsync();
        IsLoading = false;
    }
}
```

### 3.2 Inyección de Dependencias
```csharp
// Registration en App.xaml.cs
services.AddSingleton<SqliteDataService>();
services.AddSingleton<YouTubeTranscriptionService>();
services.AddSingleton<EncryptionService>();
services.AddSingleton<ExcelService>();
services.AddScoped<ITransactionRepository, TransactionRepository>();
```

---

## 4. Capa de Datos

### 4.1 Esquema de Base de Datos SQLite

#### Tabla: Transactions
```sql
CREATE TABLE Transactions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Date TEXT NOT NULL,
    Description TEXT NOT NULL,
    Category TEXT NOT NULL,
    Amount REAL NOT NULL,
    IsIncome INTEGER NOT NULL,
    Notes TEXT,
    CreatedAt TEXT NOT NULL
);
```

#### Tabla: KnowledgeBase
```sql
CREATE TABLE KnowledgeBase (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    KbId TEXT UNIQUE NOT NULL,
    Domain TEXT NOT NULL,
    Content TEXT NOT NULL,
    Source TEXT,
    CreatedAt TEXT NOT NULL
);
```

#### Tabla: YouTubeQueueItems
```sql
CREATE TABLE YouTubeQueueItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    VideoUrl TEXT NOT NULL,
    Title TEXT,
    Status TEXT NOT NULL,
    Progress INTEGER,
    Log TEXT,
    AddedDate TEXT NOT NULL
);
```

#### Tabla: PortfolioAssets (Módulo 7)
```sql
CREATE TABLE PortfolioAssets (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Symbol TEXT NOT NULL,
    Type INTEGER NOT NULL,
    Category TEXT,
    TargetAllocation REAL NOT NULL,
    CurrentValue REAL NOT NULL,
    CostBasis REAL,
    Quantity REAL,
    AcquisitionDate TEXT NOT NULL,
    Notes TEXT,
    IsCoreHolding INTEGER NOT NULL DEFAULT 1,
    AutoRebalance INTEGER NOT NULL DEFAULT 1,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT
);
```

### 4.2 Optimizaciones de Rendimiento (R-03)

```csharp
public class SqliteDataService
{
    private readonly DiskType _diskType;
    private readonly int _busyTimeout;
    
    private DiskType DetectDiskType(string dbPath)
    {
        // Detección SSD/HDD mediante PowerShell o benchmark
        return BenchmarkDiskSpeed(dbPath) ? DiskType.SSD : DiskType.HDD;
    }
    
    private string BuildConnectionString()
    {
        var sb = new StringBuilder();
        sb.Append($"Data Source={_dbPath};Version=3;");
        sb.Append($"BusyTimeout={_busyTimeout};");  // 500ms SSD, 5000ms HDD
        sb.Append("Journal Mode=WAL;");              // Write-Ahead Logging
        sb.Append(_diskType == DiskType.SSD 
            ? "Synchronous=NORMAL;" 
            : "Synchronous=FULL;");                  // Consistencia según disco
        sb.Append("Cache Size=-64000;");             // 64MB cache
        return sb.ToString();
    }
}
```

---

## 5. Servicios Principales

### 5.1 ExcelService (R-01 Resuelto)

```csharp
public class ExcelService
{
    public class ExcelProgressInfo
    {
        public int Percent { get; }
        public string Message { get; }
        public DateTime Timestamp { get; }
    }
    
    public async Task ExportTransactionsAsync(
        string filePath, 
        IEnumerable<Transaction> transactions,
        IProgress<ExcelProgressInfo>? progress = null)
    {
        await Task.Run(() =>
        {
            progress?.Report(new ExcelProgressInfo(30, "Creando archivo..."));
            
            using var package = new ExcelPackage(new FileInfo(filePath));
            var worksheet = package.Workbook.Worksheets.Add("Transacciones");
            
            // Fluent Design styling
            var headerRange = worksheet.Cells[1, 1, 1, 5];
            headerRange.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(99, 102, 241));
            headerRange.Style.Font.Color.SetColor(Color.White);
            
            // Auto-fit columns
            worksheet.Cells.AutoFitColumns();
            
            progress?.Report(new ExcelProgressInfo(100, "Completo"));
        });
    }
}
```

### 5.2 YouTubeTranscriptionService

```csharp
public class YouTubeTranscriptionService
{
    private readonly HttpClient _httpClient;
    private readonly SqliteDataService _dataService;
    
    public async Task<TranscriptionResult> TranscribeAsync(
        string videoUrl, 
        IProgress<TranscriptionProgress>? progress = null)
    {
        progress?.Report(new TranscriptionProgress(10, "Descargando video..."));
        
        // Validar URL
        if (!IsValidYouTubeUrl(videoUrl))
            throw new ArgumentException("URL de YouTube inválida");
        
        // Extraer subtitles
        var transcript = await ExtractTranscriptAsync(videoUrl);
        
        progress?.Report(new TranscriptionProgress(50, "Procesando transcripción..."));
        
        // Generar módulos educativos
        var modules = await GenerateModulesAsync(transcript);
        
        progress?.Report(new TranscriptionProgress(100, "Completado"));
        
        return new TranscriptionResult
        {
            VideoUrl = videoUrl,
            Transcript = transcript,
            Modules = modules
        };
    }
}
```

### 5.3 EncryptionService (AES-256-GCM)

```csharp
public class EncryptionService
{
    private readonly byte[] _key;
    
    public EncryptionService(string masterKey)
    {
        _key = DeriveKey(masterKey);
    }
    
    public string Encrypt(string plainText)
    {
        using var aes = new AesGcm(_key, 16);
        var nonce = new byte[12];
        RandomNumberGenerator.Fill(nonce);
        
        var plaintextBytes = Encoding.UTF8.GetBytes(plainText);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[16];
        
        aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);
        
        return Convert.ToBase64String(nonce.Concat(tag).Concat(ciphertext).ToArray());
    }
    
    public string Decrypt(string encryptedText)
    {
        // Descrifrado inverso...
    }
}
```

---

## 6. Interfaz de Usuario

### 6.1 Estructura de Vistas

```
Views/
├── MainWindow.xaml          # Ventana principal con navegación
├── DashboardView.xaml       # Panel de control
├── TransactionsView.xaml    # Gestión de transacciones
├── YouTubeQueueView.xaml    # Cola de transcripciones (F-02, F-03)
├── KnowledgeBaseView.xaml   # Base de conocimientos
├── SettingsView.xaml        # Configuración
└── Components/
    ├── DragDropZone.xaml    # Zona de Drag & Drop
    ├── ProcessingQueue.xaml # Cola de procesamiento
    └── ToastNotification.xaml # Notificaciones
```

### 6.2 Drag & Drop con Clipboard Fallback (F-02)

```csharp
private async void OnPreviewKeyDown(object sender, KeyEventArgs e)
{
    if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
    {
        e.Handled = true;
        
        if (Clipboard.ContainsText())
        {
            var clipboardText = Clipboard.GetText();
            if (IsValidUrlOrFile(clipboardText))
            {
                await _viewModel.ProcessDroppedUrlAsync(clipboardText);
            }
        }
    }
}
```

---

## 7. Módulos de Negocio

### Módulo 3: Risk Assessment
```csharp
public class RiskAssessmentService
{
    public RiskProfile AssessRisk(List<Transaction> transactions)
    {
        var score = CalculateRiskScore(transactions);
        var biases = DetectBehavioralBiases(transactions);
        
        return new RiskProfile
        {
            RiskToleranceScore = score,
            RiskCategory = CategorizeRisk(score),
            DetectedBiases = biases,
            TimeHorizon = DetermineTimeHorizon(transactions),
            Recommendations = GenerateRecommendations(score, biases)
        };
    }
}
```

### Módulo 7: Asset Allocation
```csharp
public class AssetAllocationService
{
    public AllocationResult CalculateOptimalAllocation(Portfolio portfolio)
    {
        // Algoritmo de asignación de activos
        // Diversificación por tipo (ETF, Acciones, Bonos, Materias Primas)
        // Rebalanceo automático
    }
}
```

### Módulo 10: Tax Optimization
```csharp
public class TaxOptimizationService
{
    public TaxPlan OptimizeTaxes(TaxProfile profile, List<Transaction> transactions)
    {
        // Cálculo de impuestos
        // Deducciones disponibles
        // Estrategias de optimización
    }
}
```

---

## 8. APIs y Contratos

### 8.1 YouTube Transcript API
```csharp
public interface IYouTubeTranscriptProvider
{
    Task<Transcript> GetTranscriptAsync(string videoId);
    Task<List<Transcript>> GetAllTranscriptsAsync(IEnumerable<string> videoIds);
    bool IsVideoTranscribable(string videoId);
}
```

### 8.2 AI Module Generation
```csharp
public interface IModuleGenerationService
{
    Task<ModuleGenerationResult> GenerateModulesAsync(
        string transcript, 
        ModuleGenerationConfig config);
}
```

---

## 9. Seguridad

### 9.1 Cifrado de Datos
- **Algoritmo**: AES-256-GCM
- **Almacenamiento de claves**: Windows Credential Manager
- **Datos cifrados**: Configuración sensible, tokens API

### 9.2 Validación de Entrada
```csharp
public static class InputValidation
{
    public static bool IsValidYouTubeUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               (uri.Host.Contains("youtube.com") || 
                uri.Host.Contains("youtu.be"));
    }
    
    public static bool IsValidAmount(decimal amount)
    {
        return amount >= 0 && amount <= 999999999;
    }
}
```

---

## 10. Rendimiento y Optimización

### 10.1 Métricas Objetivo
| Operación | Objetivo | Verificación |
|-----------|----------|--------------|
| Procesamiento 10k palabras | <45s (i5/16GB) | E2E Test |
| Deduplicación | 0% falsos positivos | Integration Test |
| Memoria | <500MB bajo carga | Stress Test |
| Offline start | <3s | Performance Test |

### 10.2 Estrategias de Optimización
- **SQLite WAL Mode**: Mejor concurrencia
- **Busy Timeout dinámico**: 500ms SSD / 5000ms HDD
- **EPPlus en hilo secundario**: UI nunca se bloquea (R-01)
- **Cache de transcripciones**: Evitar re-procesamiento
- **Índices de base de datos**: Búsquedas rápidas

---

## 11. Testing

### 11.1 Estructura de Tests
```
Tests/
├── Unit/                    # Tests unitarios
│   ├── Services/
│   ├── ViewModels/
│   └── Utilities/
├── Integration/             # Tests de integración
├── EndToEnd/                # Tests E2E
│   ├── Data/               # Dataset de pruebas
│   ├── Flow/               # Flujos completos
│   └── Performance/        # Carga y estrés
└── Offline/                 # Tests sin conexión
```

### 11.2 Coverage Requerido
- **Core Services**: >85%
- **ViewModels**: >75%
- **Data Layer**: >90%
- **Critical Paths**: 100%

---

## 12. Despliegue y Distribución

### 12.1 Opciones de Empaquetado
- **MSI Installer**: InstallAware o WiX Toolset
- **MSIX**: Para Microsoft Store
- **Portable**: ZIP autoextraíble

### 12.2 Scripts de Instalación
```powershell
# install-offline.ps1
# - Verifica .NET Runtime
# - Crea estructura de directorios
# - Configura SQLite
# - Aplica migraciones
# - Registra extensiones de archivo
```

---

## 13. Mantenimiento y Evolución

### 13.1 Versiones de Esquema
| Version | Cambios | Fecha |
|---------|---------|-------|
| 1.0 | Schema inicial | - |
| 2.5 | Módulos 3, 7, 10 | - |
| 3.0 | Índices + Optimizaciones | Actual |

### 13.2 Migraciones
```sql
-- migration_sqlite_v2_5_to_v3_0.sql
-- - Añade tablas PortfolioAssets, TaxProfiles, RiskProfiles
-- - Crea índices de rendimiento
-- - Añade vistas para queries comunes
-- - Registra versión en SchemaVersions
```

---

## 14. Licencias de Dependencias

| Paquete | Licencia | Uso |
|---------|----------|-----|
| EPPlus | Apache 2.0 | Excel export/import |
| CommunityToolkit.Mvvm | MIT | MVVM infrastructure |
| Microsoft.Data.Sqlite | MIT | SQLite access |
| xUnit | Apache 2.0 | Testing |
| FluentResults | MIT | Error handling |

---

*Documento generado para FinanzPersonal v3.0*
*Última actualización: Febrero 2026*
