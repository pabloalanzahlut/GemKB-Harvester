# 📋 Technical Design Document (TDD)
## GEM C.A.P. Élite - Consejo de Administración Personal

**Versión:** 1.0  
**Fecha:** 2026-02-05  
**Autor:** Equipo de Desarrollo GemKB Harvester

---

## 📌 Resumen Ejecutivo

El **GEM C.A.P. Élite** es un sistema de asesoramiento financiero automatizado que simula un Consejo de Administración Personal compuesto por 5 expertos financieros. El sistema guía al usuario a través de los **12 módulos del Wealth OS** para generar documentos clave como el **Investment Policy Statement (IPS)** y el **One-Page Plan financiero**.

---

## 🏗️ Arquitectura General

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           GEM C.A.P. ÉLITE                                   │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                    CAP DASHBOARD (View)                               │   │
│  │  ┌────────────────┐  ┌────────────────────────────────────────────┐  │   │
│  │  │ Sidebar        │  │ Conversation Panel                         │  │   │
│  │  │ - Módulos      │  │ - Expert Messages                         │  │   │
│  │  │ - Acciones     │  │ - User Input                              │  │   │
│  │  │ - Progreso     │  │ - Deliverables                            │  │   │
│  │  └────────────────┘  └────────────────────────────────────────────┘  │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                              │                                             │
│                              ▼                                             │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                 GEMDashboardViewModel                                 │   │
│  │  - Session Management                                                 │   │
│  │  - Message Processing                                                │   │
│  │  - Command Binding                                                   │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                              │                                             │
│                              ▼                                             │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                 GEMSessionManager (Service)                           │   │
│  │  - CurrentSession                                                    │   │
│  │  - Module Progress                                                   │   │
│  │  - Conversation History                                              │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                              │                                             │
│              ┌───────────────┼───────────────┐                            │
│              ▼               ▼               ▼                            │
│  ┌──────────────────┐ ┌──────────────────┐ ┌──────────────────────────┐   │
│  │ ModuleExecutors  │ │ ExpertAdvisors   │ │ Generator Services       │   │
│  │ (12 módulos)     │ │ (5 expertos)     │ │ - IPS Generator         │   │
│  │                  │ │                  │ │ - OnePagePlan Generator │   │
│  └──────────────────┘ └──────────────────┘ └──────────────────────────┘   │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 👥 Los 5 Expertos del C.A.P.

| Experto | Rol | Especialización | Principios Clave |
|---------|-----|-----------------|-------------------|
| **Arquitecto Financiero FIRE** | FinancialArchitect | Guardián de la Disciplina | Margen de seguridad, Interés compuesto |
| **Contador Experto** | TaxExpert | Optimización Fiscal | Optimización legal, Compliance |
| **Financista Experto** | FinancialExpert | Valoración y Riesgo | Análisis fundamental, Sharpe Ratio |
| **Economista Experto** | EconomistExpert | Análisis Macro | Ciclos económicos, Política monetaria |
| **Experto en Finanzas Personales** | PersonalFinanceExpert | Psicología y Hábitos | Coaching conductual, Hábitos millonarios |

---

## 📚 Los 12 Módulos del Wealth OS

| Módulo | Título | Expertos Principales |
|--------|--------|---------------------|
| 1 | Diagnóstico Inicial | Arquitecto Financiero, Financista |
| 2 | Cash Flow y Automatización | Finanzas Personales, Arquitecto |
| 3 | Perfil de Riesgo y Psicología | Financista, Finanzas Personales |
| 4 | Hábitos y Conductas | Finanzas Personales, Arquitecto |
| 5 | Estrategias de Inversión Fundamental | Financista, Arquitecto |
| 6 | Vehículos FIRE | Arquitecto, Contador |
| 7 | Asignación de Activos | Financista, Economista |
| 8 | Rebalanceo y Monitoreo | Arquitecto, Financista |
| 9 | Resiliencia Financiera | Financista, Economista |
| 10 | Marco Legal y Fiscal | Contador, Arquitecto |
| 11 | Seguimiento y KPIs | Arquitecto, Financista |
| 12 | Legado Patrimonial | Contador, Arquitecto |

---

## 📄 Entregables Principales

### 1. Investment Policy Statement (IPS)

**Propósito:** Documento formal que establece las políticas de inversión del usuario.

**Estructura YAML:**
```yaml
investment_policy_statement:
  version: "1.0"
  objectives:
    primary_goal: string
    secondary_goals: string
    target_return: percentage
    time_horizon_years: int
  risk_parameters:
    risk_tolerance: 1-10
    max_drawdown: percentage
    stress_tests: [base, adverse, catastrophic]
  asset_allocation_policy:
    targets: {stocks, bonds, real_estate, gold, cash}
    allowable_deviations: ±5%
  investment_guidelines:
    strategy: string
    principles: [list]
  tax_strategy:
    jurisdiction: string
    optimization: [list]
```

### 2. One-Page Plan

**Propósito:** Resumen ejecutivo visual del plan financiero personal.

**Secciones:**
- Resumen Ejecutivo
- Snapshot Financiero (métricas clave)
- Metas (corto/mediano/largo plazo)
- Estrategia de Inversión
- Plan de Acción (semana/mes/trimestre)
- Riesgos y Mitigación
- Próxima Revisión

---

## 🗂️ Estructura de Archivos

```
FinanzasPersonal/
├── Models/
│   └── GEM/
│       ├── ExpertRole.cs          # Enum de los 5 expertos
│       ├── WealthOSModule.cs      # Enum de los 12 módulos
│       ├── GEMSession.cs          # Modelo de sesión
│       ├── UserFinancialData.cs   # Datos financieros del usuario
│       └── Deliverables.cs        # IPS y OnePagePlan
├── Services/
│   └── GEM/
│       ├── IGEMSessionManager.cs # Interfaz del manager
│       ├── IExpertAdvisor.cs      # Interfaz de expertos
│       ├── IModuleExecutor.cs     # Interfaz de módulos
│       ├── IIPSGenerator.cs       # Interfaz IPS
│       ├── IOnePagePlanGenerator.cs
│       ├── GEMSessionManager.cs   # Implementación principal
│       ├── IPSGenerator.cs        # Generador IPS (YAML)
│       ├── OnePagePlanGenerator.cs
│       └── Modules/
│           ├── Module01Diagnostico.cs
│           ├── Module02CashFlow.cs
│           ├── Module03PerfilRiesgo.cs
│           └── ... (módulos 4-12)
├── ViewModels/
│   └── GEM/
│       └── GEMDashboardViewModel.cs
└── Views/
    └── GEM/
        ├── GEMDashboardView.xaml
        └── GEMDashboardView.xaml.cs
```

---

## 🔧 Dependencias Requeridas

- **YamlDotNet** - Serialización YAML para IPS
- **CommunityToolkit.Mvvm** - ObservableObject, RelayCommand
- **Serilog** - Logging estructurado

```xml
<PackageReference Include="YamlDotNet" Version="15.1.0" />
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.2.0" />
```

---

## 🎯 Principios de Referentes Aplicados

| Referente | Principio | Aplicación en GEM |
|-----------|-----------|-------------------|
| Benjamin Graham | Margen de seguridad | Módulo 5: Estrategias |
| John Bogle | Costos bajos + tiempo | Módulo 2: Automatización DCA |
| Warren Buffett | Invierte en lo que entiendes | Módulo 3: Perfil de riesgo |
| Charlie Munger | Latticework | Multi-experto en cada decisión |
| Harry Markowitz | Diversificación | Módulo 7: Asignación de activos |
| William Sharpe | Retorno ajustado al riesgo | Módulo 11: KPIs |
| Ray Dalio | Antifragilidad | Módulo 9: Stress testing |
| Nassim Taleb | Protección cisnes negros | Límite crypto ≤5% |

---

## 🔄 Flujo de Usuario Típico

```
1. INICIO
   └─> Usuario abre GEM Dashboard
   └─> Sistema muestra mensaje de bienvenida del C.A.P.

2. RECOLECCIÓN DE DATOS
   └─> Usuario responde preguntas del sistema
   └─> Datos guardados en UserFinancialData
   └─> Session actualizada

3. NAVEGACIÓN POR MÓDULOS
   └─> Usuario selecciona módulo (o sistema guía)
   └─> Módulo ejecutado → Resultados calculados
   └─> Recomendaciones generadas por expertos

4. GENERACIÓN DE ENTREGABLES
   └─> Usuario solicita IPS → GenerateIPS()
   └─> Usuario solicita Plan → GenerateOnePagePlan()
   └─> Documentos guardados en formato YAML/MD

5. REVISIÓN
   └─> Usuario revisa documentos
   └─> Ajustes si necesario
   └─> Próxima sesión programada
```

---

## ✅ Métricas de Progreso

| KPI | Descripción | Meta |
|-----|-------------|------|
| Módulos Completados | Número de módulos finalizados | 12/12 |
| Tasa de Ahorro | % de ingresos ahorrados | ≥50% |
| Ratio Deuda/Patrimonio | Endeudamiento total | <50% |
| Fondo Emergencia | Meses de gastos cubiertos | ≥12 |
| Health Score | Puntuación financiera general | ≥70/100 |

---

## 📝 Historial de Versiones

| Versión | Fecha | Cambios |
|---------|-------|---------|
| 1.0 | 2026-02-05 | Versión inicial del TDD |

---

## 🔐 Notas de Seguridad

- **Disclaimer Legal:** Para fiscalidad y herencias, incluir aviso de consulta a profesional.
- **Datos Sensibles:** No almacenar credenciales ni información bancaria.
- **Privacidad:** Cumplimiento GDPR conceptual.

---

## 📞 Integración con n8n (Futuro)

```yaml
variables_requeridas:
  - MODULO_ACTUAL
  - ENTREGABLE_OBJETIVO
  - DATOS_USUARIO

workflow_gem:
  trigger: usuario_modulo
  actions:
    - ejecutar_modulo
    - generar_recomendacion
    - actualizar_progreso
```

---

**Documento preparado para implementación incremental por módulos.**
