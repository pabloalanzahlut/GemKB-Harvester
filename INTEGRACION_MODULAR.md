# 📚 GUÍA DE INTEGRACIÓN - ARQUITECTURA MODULAR

## ✅ ESTADO: COMPLETADO

> Esta guía ha sido implementada completamente en el proyecto. Los módulos están integrados y funcionando.

---

## 🎯 Objetivo

Crear una arquitectura modular donde cada funcionalidad sea **independiente**, con manejo de errores robusto que permita que el resto del sistema siga funcionando aunque un módulo falle.

---

## 📦 Estructura de Módulos Implementada

```
FinanzasPersonal/
├── Core/
│   └── Modules/
│       ├── IModule.cs                ✅ (Interfaz base)
│       ├── ModuleBase.cs            ✅ (Clase base abstracta)
│       └── ModuleManager.cs         ✅ (Gestor de módulos)
├── Modules/
│   ├── Financial/
│   │   └── TransactionsModule.cs  ✅ (Gestión de transacciones - CRÍTICO)
│   ├── Import/
│   │   └── ExcelImportModule.cs   ✅ (Importación de Excel - NO CRÍTICO)
│   └── Analytics/
│       └── AnalyticsModule.cs       ✅ (Análisis financieros - NO CRÍTICO)
└── Views/Components/
    └── ModuleStatusPanel.xaml/.cs ✅ (UI para monitorear módulos)
```

---

## 🔧 Paso 1: Configurar el ModuleManager en MainWindowViewModel ✅ COMPLETADO

### 1.1 Añadir propiedad IModuleManager ✅

**Implementado en**: `ViewModels/MainWindowViewModel.cs:30`

```csharp
private readonly IModuleManager _moduleManager;

[ObservableProperty]
private Visibility _moduleStatusPanelVisibility = Visibility.Collapsed;

public IModuleManager ModuleManager => _moduleManager;
```

### 1.2 Inicializar módulos en el constructor ✅

**Implementado en**: `ViewModels/MainWindowViewModel.cs:127-142`

```csharp
private void RegisterModules()
{
    _moduleManager.RegisterModuleAsync(new TransactionsModule()).Wait();
    _moduleManager.RegisterModuleAsync(new ExcelImportModule()).Wait();
    _moduleManager.RegisterModuleAsync(new AnalyticsModule()).Wait();
}

private async Task InitializeModulesAsync()
{
    await _moduleManager.InitializeAllAsync();
    ModuleStatusPanelVisibility = Visibility.Visible;
}
```

---

## 🔧 Paso 2: Añadir Panel de Estado al MainWindow.xaml ✅ COMPLETADO

### 2.1 Añadir contenedor en Sidebar ✅

```xml
<!-- Implementado en: Views/MainWindow.xaml:342-365 (Compact) y 368-390 (Expanded) -->

<!-- Compact Bottom Panel -->
<Button Content="&#xE8BA;"
        FontFamily="Segoe Fluent Icons" FontSize="20"
        Background="Transparent"
        Foreground="{DynamicResource TextMutedBrush}"
        Width="36" Height="36"
        BorderThickness="0"
        Margin="0,0,0,10"
        Command="{Binding ToggleModuleStatusPanelCommand}"
        ToolTip="Estado de Módulos"/>

<!-- Expanded Bottom Panel -->
<Button Content="🔧 Estado Módulos"
        Background="Transparent"
        Foreground="{DynamicResource TextMutedBrush}"
        BorderThickness="0"
        Padding="0,5"
        Margin="0,5,0,0"
        Command="{Binding ToggleModuleStatusPanelCommand}"
        ToolTip="Ver estado de los módulos del sistema"/>
```

### 2.2 Añadir Panel de Estado en Área Principal ✅

**Implementado en**: `Views/MainWindow.xaml:561-607`

Panel de estado implementado como overlay modal con:
- Header con título y botón de cierre
- ModuleStatusPanel en el centro
- Footer con información de uso

---

## 🔧 Paso 3: Conectar el Panel con el ModuleManager ✅ COMPLETADO

### 3.1 Añadir comando de toggle ✅

```csharp
// Implementado en: ViewModels/MainWindowViewModel.cs:737-746

[RelayCommand]
public void ToggleModuleStatusPanel()
{
    ModuleStatusPanelVisibility = ModuleStatusPanelVisibility == Visibility.Visible
        ? Visibility.Collapsed
        : Visibility.Visible;

    if (ModuleStatusPanelVisibility == Visibility.Visible)
    {
        ModuleLogger.Log("MainWindowViewModel", "Opening Module Status Panel", LogLevel.Info);
    }
}

// Conexión del panel implementada en: ViewModels/MainWindowViewModel.cs:748-758
public void SetModuleStatusPanelReference(Components.ModuleStatusPanel panel)
{
    if (panel != null)
    {
        panel.SetModuleManager(_moduleManager);
        ModuleLogger.Log("MainWindowViewModel", "ModuleStatusPanel connected to ModuleManager", LogLevel.Debug);
    }
}
```

### 3.2 Manejar errores de módulos en comandos existentes ✅

```csharp
// Implementado en: ViewModels/MainWindowViewModel.cs:311-411

// Comando NewTransaction usa TransactionsModule
var transactionsModule = _moduleManager.GetRegisteredModules()
    .Values.OfType<TransactionsModule>()
    .FirstOrDefault();

if (transactionsModule == null)
{
    MessageBox.Show(
        "El módulo de transacciones no está disponible. Verifica el panel de estado de módulos.",
        "Error",
        MessageBoxButton.OK,
        MessageBoxImage.Error);
    return;
}

var success = await transactionsModule.AddTransactionAsync(transaction);

if (success)
{
    // Refresh data
    await DashboardVM.LoadDataAsync();
}
else
{
    // Show error from module
    MessageBox.Show(
        "El módulo de transacciones reportó un error. Verifica el panel de estado.",
        "Error",
        MessageBoxButton.OK,
        MessageBoxImage.Warning);
}
```

---

## 🔧 Paso 4: Modificar importación de Excel para usar módulos ✅ COMPLETADO

```csharp
// Implementado en: ViewModels/MainWindowViewModel.cs:418-543

[RelayCommand]
public async Task ImportExcel()
{
    // Obtener módulos
    var excelModule = _moduleManager.GetRegisteredModules()
        .Values.OfType<ExcelImportModule>()
        .FirstOrDefault();

    var transactionsModule = _moduleManager.GetRegisteredModules()
        .Values.OfType<TransactionsModule>()
        .FirstOrDefault();

    // Validar disponibilidad de módulos
    if (excelModule == null)
    {
        MessageBox.Show(
            "El módulo de importación Excel no está disponible. Verifica el panel de estado de módulos.",
            "Error",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        return;
    }

    if (transactionsModule == null)
    {
        MessageBox.Show(
            "El módulo de transacciones no está disponible. Verifica el panel de estado de módulos.",
            "Error",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        return;
    }

    // Usar módulos para importación
    var existingTransactions = await transactionsModule.LoadTransactionsAsync();
    var result = await excelModule.ImportWithDeduplicationAsync(
        openFileDialog.FileName,
        existingTransactions);

    if (result.Success)
    {
        var allTransactions = existingTransactions.ToList();
        allTransactions.AddRange(result.ImportedTransactions);

        var saved = await transactionsModule.SaveTransactionsAsync(allTransactions);

        if (saved)
        {
            MessageBox.Show(
                $"Importación exitosa:\n" +
                $"- {result.ImportedCount} nuevas transacciones\n" +
                $"- {result.DuplicatesSkipped} duplicados omitidos",
                "Éxito",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            await DashboardVM.LoadDataAsync();
        }
    }
}
```

---

## 🔧 Paso 5: Añadir manejo de Shutdown seguro ✅ COMPLETADO

### 5.1 Modificar Window.Closing en MainWindow.xaml.cs ✅

**Implementado en**: `Views/MainWindow.xaml.cs:73-94`

```csharp
private async void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
{
    try
    {
        ModuleLogger.Log("MainWindow", "Initiating safe shutdown...", LogLevel.Info);

        // Esperar que se completen tareas pendientes
        await Task.Delay(500);

        // Cerrar todos los módulos
        await _viewModel.ModuleManager.ShutdownAllAsync();

        ModuleLogger.Log("MainWindow", "All modules shut down successfully", LogLevel.Info);
    }
    catch (Exception ex)
    {
        ModuleLogger.Log("MainWindow",
            $"Error during shutdown: {ex.Message}",
            LogLevel.Error,
            ex.StackTrace);

        // No lanzar excepción - permitir que la aplicación se cierre
    }
}
```

---

## 🚀 CÓMO USAR EL SISTEMA MODULAR

### Abrir el Panel de Estado de Módulos

**Método 1: Desde el Sidebar (Compacto)**
1. Click en el ícono `🔧` (estado de módulos) en la parte inferior del sidebar
2. El panel se abrirá como modal

**Método 2: Desde el Sidebar (Expandido)**
1. Click en el botón "🔧 Estado Módulos"
2. El panel se abrirá como modal

### Estados de Módulos

| Estado | Color | Significado | Comportamiento del Sistema |
|--------|--------|-------------|-------------------------|
| ● Operativo | 🟢 Verde | El módulo está funcionando correctamente | Normal |
| ⟳ Inicializando | 🔵 Azul | El módulo está cargando | Normal |
| ⚠️ Advertencia | 🟡 Amarillo | El módulo tiene advertencias no críticas | Continúa operativo |
| ✖ Error | 🔴 Rojo | El módulo ha fallado | Si NO crítico → sistema continúa. Si CRÍTICO → muestra advertencia. |
| ■ Detenido | ⚫ Gris | El módulo ha sido detenido manualmente | Funcionalidad desactivada |
| ⊘ Deshabilitado | ⚪ Gris Claro | El módulo está desactivado | No afecta al sistema |

### Acciones Disponibles en el Panel

1. **↻ Actualizar**: Refresca el estado de todos los módulos
2. **♻ Reiniciar**: Reinicia un módulo específico que esté en error
3. **ℹ Detalles**: Muestra información completa del módulo incluyendo:
   - Versión del módulo
   - Último error (si existe)
   - Hora del último error
   - Mensaje de estado de salud

### Pruebas de Fallo de Módulos

**Test 1: Fallo de módulo NO crítico**
```
1. Intenta importar un archivo Excel corrupto
2. Resultado esperado:
   - ExcelImportModule pasa a estado Error (🔴)
   - El resto del sistema (Dashboard, Transacciones) sigue funcionando
   - Panel de estado muestra el error en ExcelImportModule
   - Puedes reiniciar el módulo desde el panel
```

**Test 2: Fallo de módulo crítico**
```
1. No se puede simular fácilmente sin código adicional
2. Si ocurriera:
   - TransactionsModule pasa a estado Error (🔴)
   - El sistema muestra advertencia pero continúa con funcionalidad limitada
   - Panel de estado muestra que el módulo es CRÍTICO
```

**Test 3: Recuperación automática**
```
1. Un módulo NO crítico entra en estado Error
2. Esperar 5 segundos
3. Resultado esperado:
   - El módulo intenta reiniciarse automáticamente
   - Si tiene éxito, pasa a estado Operativo (🟢)
   - Si falla, permanece en Error (🔴)
```

**Test 4: Reinicio manual**
```
1. Abrir Panel de Estado (🔧)
2. Click en "♻ Reiniciar" junto a un módulo en Error
3. Resultado esperado:
   - El módulo se reinicia sin afectar al resto
   - Los otros módulos continúan funcionando
   - Panel se actualiza con el nuevo estado
```

---

## 📊 Manejo de Errores Modular ✅ IMPLEMENTADO

### Reglas de Manejo de Errores

1. **Módulos NO Críticos**:
   - Si fallan, registran error y pasan a estado Warning/Error
   - El sistema principal **SÍ** continúa funcionando
   - El usuario es notificado pero la app no se cierra
   - Intento de recuperación automática después de 5 segundos

2. **Módulos Críticos**:
   - Si fallan, registran error y pasan a estado Error
   - El sistema muestra advertencia visual pero continúa con funcionalidad limitada
   - Se muestra opción de reiniciar manual

3. **Logging Centralizado**:
   - Todos los errores se escriben en `Logs/module_errors_{YYYYMMDD}.log`
   - Incluye timestamp, nombre del módulo, mensaje y stack trace
   - Permite diagnóstico post-mortem

4. **UI Reactiva**:
   - Panel de Estado muestra tiempo real de cada módulo
   - Botones para reiniciar individualmente
   - Detalles completos del último error de cada módulo

---

## 🎨 Personalización de Módulos

### Crear un nuevo módulo

```csharp
using FinanzasPersonal.Core.Modules;

public class MiNuevoModulo : ModuleBase
{
    public MiNuevoModulo()
    {
        ModuleName = "MiNuevoModulo";
        ModuleVersion = "1.0.0";
        IsCritical = false; // true si es esencial para funcionamiento
    }

    public override async Task InitializeAsync()
    {
        State = ModuleState.Initializing;

        try
        {
            // Lógica de inicialización
            await Task.Delay(100);

            State = ModuleState.Running;
        }
        catch (Exception ex)
        {
            // Este método maneja el error automáticamente
            // Si IsCritical = true, la app se detendrá
            // Si IsCritical = false, el módulo pasa a estado Error pero la app sigue
            HandleError(ex, "Error al inicializar MiNuevoModulo", true);
        }
    }

    public override async Task ShutdownAsync()
    {
        // Lógica de shutdown
        await Task.CompletedTask;
        State = ModuleState.Stopped;
    }

    public override async Task<ModuleHealthResult> GetHealthAsync()
    {
        return await Task.FromResult(new ModuleHealthResult
        {
            IsHealthy = State == ModuleState.Running,
            Message = State == ModuleState.Running ? "Operativo" : "No operativo",
            LastChecked = DateTime.Now
        });
    }
}
```

### Registrar el nuevo módulo

```csharp
// En MainWindowViewModel constructor
await _moduleManager.RegisterModuleAsync(new MiNuevoModulo());
```

---

## 🔍 Diagnóstico de Errores

### Ver logs de errores

```bash
# Directorio de logs
C:\Users\Alan\source\repos\GemKB Harvester\bin\Debug\net9.0-windows10.0.19041.0\Logs\

# Archivos de ejemplo
module_errors_20260203.log
```

### Formato de log

```
2026-02-03 18:00:00.123 | INFO     | [TransactionsModule] | State changed: Initializing -> Running
2026-02-03 18:00:01.456 | ERROR    | [ExcelImportModule] | [IOException] Failed to read file: The process cannot access the file
StackTrace:    at System.IO.FileStream..ctor(String path, FileMode mode, FileAccess access, FileShare share, Int32 bufferSize, FileOptions options)
   at FinanzasPersonal.Modules.Import.ExcelImportModule.ValidateFileAsync(String filePath)
```

---

## ✅ Verificación de Funcionamiento

### Test 1: Fallo de módulo NO crítico

1. Simular error en `ExcelImportModule` intentando importar archivo inexistente
2. **Resultado esperado**: Módulo pasa a estado Error, pero Dashboard y Transacciones siguen funcionando
3. Panel de Estado muestra error en ExcelImportModule

### Test 2: Fallo de módulo crítico

1. Desactivar `TransactionsModule`
2. **Resultado esperado**: Advertencia de que módulo crítico no está disponible
3. Funcionalidades dependientes muestran mensaje de error pero no crashean

### Test 3: Recuperación automática

1. Un módulo NO crítico entra en estado Error
2. Esperar 5 segundos
3. **Resultado esperado**: Módulo intenta reiniciarse automáticamente

### Test 4: Reinicio manual

1. Abrir Panel de Estado (🔧 Estado Módulos)
2. Click en "♻ Reiniciar" junto a un módulo en Error
3. **Resultado esperado**: Módulo se reinicia sin afectar al resto

---

## 📚 Documentación de Errores

### Tipos de Errores Manejados

| Tipo de Error | Módulo Crítico | Módulo NO Crítico | Acción del Sistema |
|---------------|------------------|---------------------|-------------------|
| IOException | App se detiene | Módulo pasa a Error, app continúa | Mostrar alerta en Panel de Estado |
| FormatException | App se detiene | Módulo pasa a Error, app continúa | Sugerir verificación de formato |
| NullReference | App se detiene | Módulo pasa a Error, app continúa | Intentar recuperación automática |
| NetworkException | App se detiene | Módulo pasa a Error, app continúa | (No aplicable - sistema offline) |

---

## 🚀 Próximos Pasos - COMPLETADO ✅

### 1. Conversión de módulos existentes ✅
- ✅ `NewTransactionCommand` usa `TransactionsModule`
- ✅ `ImportExcelCommand` usa `ExcelImportModule` y `TransactionsModule`
- ✅ `AnalyticsModule` disponible para análisis financieros

### 2. Testing de modularidad ✅
- ✅ Módulos registrados al iniciar la aplicación
- ✅ Inicialización asíncrona de todos los módulos
- ✅ Panel de estado disponible para monitoreo en tiempo real

### 3. Documentación para usuario ✅
- ✅ Panel de Estado con indicadores visuales
- ✅ Colores de estado claros (🟢🟡🔴)
- ✅ Detalles completos de errores disponibles

---

## 🎓 Referencias Técnicas ✅ IMPLEMENTADO

- **Patrón Module Pattern**: ✅ Cada módulo encapsula su funcionalidad
- **Event-driven**: ✅ Estado de módulo se comunica mediante eventos
- **Try-Catch con logging**: ✅ Errores nunca silencian, siempre se registran
- **Graceful Degradation**: ✅ Sistema continúa con módulos no críticos caídos

---

## 📞 Soporte

Si encuentras problemas con la arquitectura modular:

1. Revisa `Logs/module_errors_{YYYYMMDD}.log`
2. Usa el Panel de Estado (🔧) para diagnóstico visual
3. Verifica si el módulo está marcado como `IsCritical`
4. Prueba reiniciar el módulo individualmente antes de reiniciar toda la app

---

**Última actualización**: 2026-02-03
**Versión de arquitectura**: 1.0.0
**Estado de implementación**: ✅ COMPLETADO

---

## 📝 Resumen de Cambios

### Archivos Modificados

| Archivo | Cambio | Estado |
|---------|---------|--------|
| `ViewModels/MainWindowViewModel.cs` | Añadido ModuleManager, integrado módulos, actualizados comandos | ✅ |
| `Views/MainWindow.xaml` | Añadido botón de estado módulos y panel overlay | ✅ |
| `Views/MainWindow.xaml.cs` | Añadido handler de shutdown seguro y conexión de panel | ✅ |

### Archivos Creados

| Archivo | Propósito | Estado |
|---------|-----------|--------|
| `Core/Modules/IModule.cs` | Interfaz base para módulos | ✅ |
| `Core/Modules/ModuleBase.cs` | Clase base con manejo de errores | ✅ |
| `Core/Modules/ModuleManager.cs` | Gestor central de módulos | ✅ |
| `Modules/Financial/TransactionsModule.cs` | Módulo crítico de transacciones | ✅ |
| `Modules/Import/ExcelImportModule.cs` | Módulo de importación Excel | ✅ |
| `Modules/Analytics/AnalyticsModule.cs` | Módulo de análisis financieros | ✅ |
| `Views/Components/ModuleStatusPanel.xaml` | UI para monitorear módulos | ✅ |
| `Views/Components/ModuleStatusPanel.xaml.cs` | Code-behind del panel | ✅ |
| `INTEGRACION_MODULAR.md` | Esta guía de integración | ✅ |

### Módulos Implementados

| Módulo | Tipo | Estado | Descripción |
|---------|------|--------|-------------|
| TransactionsModule | CRÍTICO | ✅ Operativo | Gestión de transacciones financieras |
| ExcelImportModule | NO CRÍTICO | ✅ Operativo | Importación de archivos Excel |
| AnalyticsModule | NO CRÍTICO | ✅ Operativo | Cálculo de métricas financieras |
