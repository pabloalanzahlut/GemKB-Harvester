# Changelog

Todos los cambios notables en este proyecto serán documentados en este archivo.

El formato está basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.0.0/),
y este proyecto adhiere a [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.1.0] - 2026-01-12
### Added
- **Gráficos Interactivos**: Implementación de LiveCharts2 para tendencias de ingresos/gastos y distribución por categorías.
- **Reportes PDF**: Generación de informes mensuales profesionales con gráficos embebidos usando iText7.
- **Búsqueda Global**: Motor de búsqueda full-text para Knowledge Base y archivos de contexto.
- **Gestión de Fuentes**: Nueva interfaz para administrar carpetas y URLs de origen de datos.
- **Queue Manager**: Sistema de cola persistente para procesamiento por lotes de videos de YouTube.
- **Configuración Avanzada**: Panel de Settings con pestañas (IA, Finanzas, UI, Rutas).
- **Validación Robusta**: Sistema de validación para transacciones y archivos con feedback visual.
- **Notificaciones Toast**: Sistema de alertas no intrusivas para mejorar la UX.

### Changed
- Refactorización a MVVM en vistas principales (`DashboardViewModel`, `TransactionsViewModel`).
- Mejora en el manejo de timeouts para consultas a Ollama (aumentado a 5 min).

## [1.0.0] - 2026-01-12
### Added
- Lanzamiento inicial de GemKB Harvester (Finanzas Personal AI).
- Integración de Base de Datos SQL Server LocalDB con encriptación.
- Asesor IA Offline (Ollama) y Motor Heurístico de respaldo.
- Dashboard con resumen financiero (Balance, Ingresos, Gastos).
- Gestión de Transacciones (Agregar, Listar).
- Gestor de Contexto para ingesta de archivos (PDF, CSV, TXT).
- Integración de transcripciones de YouTube.
- Sistema de Backup y Botón de Pánico.

### Security
- Encriptación AES-256 para datos sensibles en BD.
- Sanitización de prompts para eliminar PII antes de enviar a la IA.

### Infrastructure
- Script de validación de entorno (`Validate-Finanzas.ps1`).