# 📘 Documentación Técnica - Finanzas Personal AI v2.1

## 🏗️ Arquitectura
La aplicación sigue una arquitectura en capas (Clean Architecture simplificada) orientada a la privacidad local y la seguridad.

- **Presentation Layer**: WPF con patrón MVVM (CommunityToolkit.Mvvm).
- **Application Layer**: Servicios de dominio (`FinancialAdvisor`, `YouTubeTranscriptionService`) e interfaces.
- **Infrastructure Layer**: Implementación de repositorios, acceso a datos (EF Core), servicios externos (Ollama, FileSystem).
- **Core Layer**: Entidades de dominio, interfaces de repositorio, especificaciones y lógica de seguridad.

### Stack Tecnológico
- **Runtime**: .NET 9.0
- **ORM**: Entity Framework Core con SQL Server LocalDB.
- **IA**: Integración con Ollama (API REST) y Motor Heurístico local.
- **Logging**: Serilog (Structured Logging).
- **DI**: Microsoft.Extensions.DependencyInjection.
- **Excel**: EPPlus (LicenseContext.NonCommercial).
- **PDF**: iText7.
- **Gráficos**: LiveChartsCore (SkiaSharp).
- **Testing**: xUnit, Moq.

## 📁 Estructura del Proyecto
- `Core/`: Interfaces y lógica de negocio
- `Models/`: Modelos de datos (Transaction, ContextFile, LocalKnowledgeEntry)
- `Services/`: Audit, AI Client, ExcelService, PdfReportService, SearchService, QueueManagerService, SourcesService, ChartService
- `Views/`: XAML Moderno, UserControls (YouTubeView), Dashboard
- `Data/`: DbContext, Migrations, Factories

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
