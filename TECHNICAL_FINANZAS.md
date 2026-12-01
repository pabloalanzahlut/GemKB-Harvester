# 📘 Documentación Técnica - Finanzas Personal AI v2.2

## 🏗️ Arquitectura
La aplicación sigue una arquitectura en capas (Clean Architecture simplificada) orientada a la privacidad local y la seguridad.

- **Presentation Layer**: WPF con patrón MVVM (CommunityToolkit.Mvvm).
- **Application Layer**: Servicios de dominio (`FinancialAdvisor`, `YouTubeTranscriptionService`) e interfaces.
- **Infrastructure Layer**: Implementación de repositorios, acceso a datos (SQLite), servicios externos (Ollama, FileSystem).
- **Core Layer**: Entidades de dominio, interfaces de repositorio, especificaciones y lógica de seguridad.

### Stack Tecnológico
- **Runtime**: .NET 9.0
- **Base de Datos**: SQLite (System.Data.SQLite)
- **IA**: Integración con Ollama (API REST) y Motor Heurístico local.
- **Logging**: Serilog (Structured Logging).
- **DI**: Microsoft.Extensions.DependencyInjection.
- **Excel**: EPPlus (LicenseContext.NonCommercial).
- **PDF**: iText7.
- **Gráficos**: LiveChartsCore (SkiaSharp).
- **Testing**: xUnit, Moq.

## 📁 Estructura del Proyecto
- `Core/`: Interfaces y lógica de negocio (`IFinancialDataService`, `IAnalyticsService`)
- `Models/`: Modelos de datos enriquecidos con proyecciones, tendencias y análisis comparativos
- `Services/`: 
  - `FinancialDataService`: Motor financiero completo con análisis avanzado
  - `AnalyticsService`: Métricas de Wealth OS y análisis de tendencias
  - `ChartService`: Visualización de datos financieros
- `Views/`: XAML Moderno, Dashboard con todas las métricas
- `ViewModels/`: `DashboardViewModel` enriquecido con proyecciones y comparativos

## 🎯 NUEVO: Sistema de Análisis Financiero Avanzado (v2.2 - 100%)

### 📊 FinancialSummary Enriquecido
El modelo `FinancialSummary` ha sido expandido del 80% al 100% con las siguientes capacidades:

#### 1. PROYECCIONES FINANCIERAS
- **Proyección a 6 meses**: Balance, ingresos, gastos y ahorro proyectados
- **Proyección a 12 meses**: Proyección extendida con crecimiento compuesto
- **Proyección FIRE**: Años hasta independencia financiera con regla del 4%
- **Cálculo**: Basado en tendencias históricas con inflación 3% y retorno 7%

#### 2. ANÁLISIS DE TENDENCIAS
- **Tendencias de ingresos**: Cambio % a 3, 6 y 12 meses
- **Tendencias de gastos**: Análisis de evolución de gastos
- **Tendencias de ahorro**: Mejoramiento o empeoramiento del ahorro
- **Indicadores de dirección**: Creciendo, Decayendo o Estable
- **Volatilidad**: Coeficiente de variación para medir estabilidad
- **Consistencia de ahorro**: % de meses con ahorro positivo

#### 3. ANÁLISIS COMPARATIVOS
- **Month-over-Month (MoM)**: Comparación mes actual vs anterior
- **Year-over-Year (YoY)**: Comparación vs mismo mes año anterior
- **Comparación vs promedios**: Desviación de promedios móviles (3M, 6M, 12M)
- **Rankings históricos**: Posición del mes actual entre todos los meses

### 🔧 Servicios Implementados

#### FinancialDataService (Ampliado)
```csharp
// Proyecciones
Task<FinancialProjection> GetFinancialProjectionAsync(int months);
Task<List<MonthlyProjection>> GetMonthlyProjectionsAsync(int months);

// Tendencias
Task<TrendAnalysis> GetTrendAnalysisAsync(int months);

// Análisis Comparativo
Task<ComparativeAnalysis> GetComparativeAnalysisAsync();

// Resumen Completo
Task<FinancialSummary> GetCompleteFinancialSummaryAsync();
```

#### AnalyticsService (Ampliado)
```csharp
// Tendencias
Task<TrendAnalysis> GetTrendAnalysisAsync(int months);
Task<double> GetIncomeTrendAsync(int months);
Task<double> GetExpenseTrendAsync(int months);

// Proyecciones
Task<FinancialProjection> GetFinancialProjectionAsync(int months);
Task<double> GetProjectedTimeToFireAsync();

// Análisis Comparativo
Task<ComparativeAnalysis> GetComparativeAnalysisAsync();
Task<double> GetMonthOverMonthChangeAsync(string metric);

// Resumen Completo
Task<FinancialSummary> GetCompleteFinancialSummaryAsync();
```

## 🧮 Modelos de Datos

### FinancialSummary (100% Completo)
```
├── BÁSICOS (80% - Pre-existente)
│   ├── MonthlyIncome
│   ├── MonthlyExpenses
│   ├── MonthlySavings
│   ├── TotalBalance
│   └── TransactionCount
│
├── PROYECCIONES (NUEVO)
│   ├── ProjectedBalance6M / 12M
│   ├── ProjectedIncome6M / 12M
│   ├── ProjectedExpenses6M / 12M
│   ├── FireTargetAmount
│   ├── FireProjectedYears
│   └── FireProjectedDate
│
├── TENDENCIAS (NUEVO)
│   ├── IncomeTrend3M / 6M / 12M
│   ├── ExpenseTrend3M / 6M / 12M
│   ├── SavingsTrend3M / 6M / 12M
│   ├── TrendDirections
│   ├── Volatilidades
│   └── SavingsConsistency
│
├── ANÁLISIS COMPARATIVO (NUEVO)
│   ├── IncomeChangeMoM / YoY
│   ├── ExpenseChangeMoM / YoY
│   ├── Comparación vs Averages
│   └── Rankings históricos
│
└── WEALTH OS AVANZADO
    ├── NetWorth
    ├── DebtToIncomeRatio
    ├── FinancialIndependenceRatio
    └── DataQualityScore
```

## 🎨 Sistema de Diseño
- **Colores Primarios**: 
  - Púrpura (#6C63FF) - Acciones principales
  - Gris Oscuro (#1A1A2E) - Fondo principal
  - Gris Medio (#2D2D44) - Tarjetas y superficies
- **Tipografía**: Segoe UI, Roboto (fallback)
- **Componentes**: Gradientes, CornerRadius=8-12px, Sombras sutiles

## 🧠 Motor de Conocimiento Local (Offline RAG-Lite)
El sistema indexa automáticamente las carpetas `knowledge/negocios`, `knowledge/inversiones` y `knowledge/finanzas`. 
- **Formato admitido**: JSON exportado desde *GemKB Harvester* o scripts de transcripción
- **Algoritmo**: Scoring de relevancia basado en frecuencia de términos (TF) local
- **Categorización**: Automática por palabras clave en el contenido

### 📡 Gestor de Fuentes
- **Implementación**: `SourcesService` gestiona orígenes de datos heterogéneos.
- **Persistencia**: Tabla `Sources` en SQLite.
- **Funcionalidad**: Monitoreo activo de carpetas y URLs para ingesta automática.

### 🔍 Motor de Búsqueda Global
- **Implementación**: `SearchService` realiza un escaneo no bloqueante sobre archivos de texto.
- **Características**: Búsqueda insensible a mayúsculas, extracción de snippets con contexto (50 caracteres), soporte de cancelación (`CancellationToken`).
- **Optimización**: Lectura asíncrona de archivos y filtrado preliminar `Contains` antes de Regex.

## 🔐 Seguridad y Privacidad
El sistema implementa un enfoque de "Security by Design" para entornos locales sensibles.

### 1. Encriptación de Datos (At Rest)
- **Algoritmo**: AES-256 (Advanced Encryption Standard).
- **Implementación**: `EncryptionService` utiliza `System.Security.Cryptography`.
- **Gestión de Claves**: La clave maestra reside en `settings.json` y se combina con entropía del usuario (DPAPI) donde es posible.
- **Alcance**: Descripciones de transacciones, montos y contenido extraído de archivos sensibles.

### 2. Sanitización de Entrada
- **Clase**: `InputSanitizer`.
- **Protección**:
  - **XSS**: Eliminación de etiquetas HTML/Script en campos de texto.
  - **SQLi**: Filtrado de patrones comunes de inyección antes de llegar a EF Core (defensa en profundidad).
  - **Validación**: Reglas de negocio estrictas para montos y categorías.

### 3. Auditoría (Audit Trail)
- **Servicio**: `AuditLogger`.
- **Registro**: Eventos críticos (Login, Pánico, Modificación de Datos, Errores de Seguridad) se escriben en `logs/audit.log`. Este archivo está separado del log de aplicación para facilitar la revisión forense.

## 📈 Módulos Wealth OS Implementados

### ✅ Módulo 1: Diagnóstico Inicial (100%)
- Net Worth calculation
- Debt-to-Income Ratio
- Financial Health Score
- Emergency Fund estimation

### ✅ Módulo 2: Cash Flow & Automatización (100%)
- Cash flow analysis (6M/12M)
- Savings rate tracking
- Trend analysis (3M/6M/12M)
- Expense categorization

### ✅ Módulo 6: Vehículos FIRE (100%)
- FIRE progress tracking
- Years to FIRE calculation
- Monthly passive income projection
- Target net worth estimation

### ✅ Módulo 9: Resiliencia Financiera (100%)
- Stress testing scenarios
- Data quality scoring
- Uncategorized transaction alerts
- Consistency metrics

### ✅ Módulo 11: Seguimiento y KPIs (100%)
- Month-over-month comparisons
- Year-over-year comparisons
- Historical rankings
- Moving averages (3M/6M/12M)

## 🔄 Cambios en Versiones

### v2.2 (2026-01-31) - NUEVO
- **FinancialSummary 100%**: Implementadas proyecciones, tendencias y análisis comparativos
- **DashboardViewModel enriquecido**: Nuevas propiedades para todas las métricas
- **Servicios ampliados**: FinancialDataService y AnalyticsService con métodos completos
- **Documentación actualizada**: Manual de usuario y documentación técnica alineados

### v2.1 (Pre-existente)
- Dashboard básico con Wealth OS Metrics
- Transacciones y categorización
- FIRE progress básico
- Context manager y Knowledge Base
