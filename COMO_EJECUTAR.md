# Guía de Ejecución - Finanzas Personal AI

## 🚀 Ejecutar la Aplicación

### Opción 1: Ejecutar desde Visual Studio / VS Code

1. Abre la solución en Visual Studio o VS Code
2. Selecciona el proyecto `FinanzasPersonal` como proyecto de inicio
3. Presiona **F5** o **Ctrl+F5** para ejecutar

### Opción 2: Ejecutar desde Línea de Comandos

```bash
# Navegar al directorio del proyecto
cd C:\Users\Alan\source\repos\GemKB Harvester

# Restaurar paquetes NuGet
dotnet restore FinanzasPersonal.csproj

# Compilar
dotnet build FinanzasPersonal.csproj --configuration Release

# Ejecutar
dotnet run --project FinanzasPersonal.csproj
```

### Opción 3: Ejecutar el archivo compilado

```bash
# Después de compilar, ejecutar directamente el .exe
cd bin\Release\net9.0-windows10.0.19041.0
.\FinanzasPersonal.exe
```

---

## 📋 Requisitos Previos

- **.NET 9.0 SDK** o superior instalado
- **Windows 10** (versión 19041) o superior
- **Visual Studio 2022** (opcional, pero recomendado)

### Verificar instalación de .NET

```bash
dotnet --version
# Debe mostrar: 9.0.x
```

---

## 🔧 Configuración de Inicio

### Cómo funciona el inicio (App.xaml.cs)

```csharp
protected override void OnStartup(StartupEventArgs e)
{
    // 1. Configura logging
    Log.Logger = new LoggerConfiguration()...;
    
    // 2. Configura Dependency Injection
    var services = new ServiceCollection();
    services.ConfigureServices(); // Registra todos los servicios
    
    // 3. Registra MainWindow
    services.AddSingleton<MainWindow>();
    
    // 4. Construye el contenedor
    _serviceProvider = services.BuildServiceProvider();
    
    // 5. Inicializa ServiceLocator
    ServiceLocator.Initialize(_serviceProvider);
    
    // 6. Muestra la ventana principal
    var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
    mainWindow.Show();
}
```

### Ciclo de Vida de Servicios

| Tipo | Ciclo | Uso |
|------|-------|-----|
| **Singleton** | Una instancia por aplicación | ThemeService, AlertService, Cache |
| **Scoped** | Una instancia por scope/ventana | Data services, Business services |
| **Transient** | Nueva instancia cada vez | ViewModels |

---

## 🧪 Verificar que todo funciona

### 1. Compilar sin errores

```bash
dotnet build FinanzasPersonal.csproj
```

**Resultado esperado:** `0 errores, 0 advertencias críticas`

### 2. Verificar DI funciona

Si la aplicación inicia sin excepciones, el DI está funcionando correctamente.

### 3. Logs de inicio

Los logs se guardan en: `logs/app-YYYY-MM-DD.log`

Deberías ver:
```
[INFO] Iniciando Finanzas Personales
[INFO] Aplicación iniciada correctamente
```

---

## 🐛 Solución de Problemas Comunes

### Error: "No se puede encontrar el SDK de .NET"

**Solución:**
```bash
# Descargar e instalar .NET 9 SDK desde:
# https://dotnet.microsoft.com/download/dotnet/9.0

# Verificar instalación
dotnet --version
```

### Error: "Microsoft.Data.Sqlite no encontrado"

**Solución:**
```bash
dotnet restore FinanzasPersonal.csproj --force
```

### Error: "ServiceLocator has not been initialized"

**Causa:** Se está intentando usar ServiceLocator antes de que App.xaml.cs lo inicialice.

**Solución:** Asegúrate de que el código que usa ServiceLocator se ejecute después de `OnStartup`.

### Error: "Service of type X is not registered"

**Causa:** Un servicio no está registrado en el contenedor DI.

**Solución:** 
1. Verifica que el servicio esté registrado en `ServiceRegistration.cs`
2. Verifica que esté usando la interfaz correcta

Ejemplo de registro:
```csharp
// En ServiceRegistration.cs
services.AddSingleton<IMiServicio, MiServicio>();
```

### Error: "Circular dependency detected"

**Causa:** Dependencias circulares entre servicios.

**Solución:** 
- Revisa la jerarquía de dependencias en `DependencyHierarchy.cs`
- Rompe el ciclo usando una interfaz adicional o refactorizando

---

## 📦 Usar Dependency Injection en tu código

### En ViewModels (Recomendado)

```csharp
public partial class MiViewModel : ObservableObject
{
    private readonly ITransactionService _dataService;
    private readonly IFinancialDataService _financialService;

    // Constructor para DI
    public MiViewModel(ITransactionService dataService, 
                       IFinancialDataService financialService)
    {
        _dataService = dataService;
        _financialService = financialService;
    }
    
    // Constructor por defecto para XAML
    public MiViewModel() : this(
        new SqliteDataService(),
        new FinancialDataService(new SqliteDataService()))
    {
    }
}
```

### En Code-behind (cuando no hay DI directo)

```csharp
public partial class MiVentana : Window
{
    public MiVentana()
    {
        InitializeComponent();
        
        // Obtener servicios del ServiceLocator
        var dataService = ServiceLocator.GetService<ITransactionService>();
        var viewModel = new MiViewModel(dataService);
        DataContext = viewModel;
    }
}
```

### Usar Factory Pattern

```csharp
// Obtener factory
var moduleFactory = ServiceLocator.GetService<IModuleFactory>();

// Registrar módulo
moduleFactory.RegisterModule<TransactionsModule>("transactions");

// Crear instancia
var module = moduleFactory.CreateModule("transactions");
await module.InitializeAsync();
```

---

## 🔄 Comandos Útiles

### Desarrollo

```bash
# Compilar y ejecutar
dotnet run --project FinanzasPersonal.csproj

# Compilar en modo Debug
dotnet build FinanzasPersonal.csproj

# Compilar en modo Release
dotnet build FinanzasPersonal.csproj --configuration Release

# Limpiar compilaciones anteriores
dotnet clean FinanzasPersonal.csproj
```

### Testing

```bash
# Ejecutar todos los tests
dotnet test FinanzasPersonal.Tests.csproj

# Ejecutar tests de integración
dotnet test --filter "FullyQualifiedName~Integration"

# Ejecutar tests con cobertura
dotnet test --collect:"XPlat Code Coverage"
```

### Publicación

```bash
# Publicar aplicación completa
dotnet publish FinanzasPersonal.csproj --configuration Release --self-contained true

# Publicar versión portable
dotnet publish FinanzasPersonal.csproj --configuration Release --self-contained false
```

---

## 📝 Notas Importantes

### ⚠️ ServiceLocator
- Úsalo **solo cuando sea necesario** (code-behind de views, XAML)
- **Prefiere** inyección de dependencias directa en constructores
- Siempre verifica que esté inicializado antes de usarlo

### 🎯 Patrones implementados
- ✅ **Dependency Injection** - Microsoft.Extensions.DependencyInjection
- ✅ **Factory Pattern** - Para creación dinámica de módulos
- ✅ **Service Locator** - Acceso global a servicios
- ✅ **Command Pattern** - Para operaciones con Undo/Redo
- ✅ **Observer Pattern** - EventAggregator para pub/sub

### 📊 Arquitectura
```
┌─────────────────┐
│   MainWindow    │
│   (WPF View)    │
└────────┬────────┘
         │
┌────────▼────────┐
│  MainWindowVM   │
│  (ViewModel)    │
└────────┬────────┘
         │ Inyección de Dependencias
┌────────▼────────┐
│   Servicios     │
│  (Business)     │
└────────┬────────┘
         │
┌────────▼────────┐
│  SqliteDataSvc  │
│   (Data Access) │
└─────────────────┘
```

---

## ✅ Checklist para Ejecutar

Antes de ejecutar, verifica:

- [ ] .NET 9 SDK instalado
- [ ] Paquetes NuGet restaurados (`dotnet restore`)
- [ ] Proyecto compila sin errores (`dotnet build`)
- [ ] Tests pasan (`dotnet test`)
- [ ] Carpeta `logs/` existe o puede crearse
- [ ] Permisos de escritura en el directorio de la aplicación

---

## 🆘 Soporte

Si encuentras problemas:

1. Revisa los logs en `logs/app-YYYY-MM-DD.log`
2. Verifica que todos los servicios estén registrados en `ServiceRegistration.cs`
3. Revisa que no haya dependencias circulares
4. Ejecuta los tests de integración para validar el DI

---

**¡Listo! Ahora puedes ejecutar la aplicación.** 🚀
