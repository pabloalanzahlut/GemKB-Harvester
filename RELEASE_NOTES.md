# 🚀 Finanzas Personal AI v2.1.0 - "Enterprise Local"

**Fecha:** 12 de Enero, 2026  
**Estado:** Producción Estable (Stable)

Esta versión marca un hito importante en la evolución de la plataforma, introduciendo capacidades de visualización avanzada, reportes profesionales y una gestión de fuentes de datos robusta, manteniendo nuestro compromiso de **privacidad 100% local**.

---

## ✨ Novedades Destacadas

### 📊 Visualización de Datos
- **Gráficos Interactivos**: Nuevos gráficos de tendencias (Ingresos vs Gastos) y distribución por categorías utilizando *LiveCharts2*.
- **Dashboard Renovado**: Tarjetas de KPI actualizadas y tabla de transacciones recientes optimizada.

### 📄 Reportes Profesionales
- **Exportación PDF**: Generación de informes mensuales con calidad ejecutiva, incluyendo gráficos embebidos y resumen de salud financiera (vía *iText7*).
- **Plantillas Excel**: Descarga y carga de plantillas estandarizadas para importación masiva de datos.

### 🧠 Gestión de Conocimiento (RAG)
- **Búsqueda Global**: Motor de búsqueda *full-text* capaz de indexar y recuperar información de toda la base de conocimiento y archivos de contexto.
- **Gestión de Fuentes**: Nueva interfaz para administrar carpetas locales y URLs como orígenes de datos persistentes.
- **Queue Manager**: Sistema de cola para procesamiento por lotes de transcripciones de YouTube.

### ⚙️ Configuración y UX
- **Panel de Settings**: Configuración centralizada para IA (Ollama), parámetros financieros, rutas y apariencia.
- **Validación Robusta**: Sistema de validación en tiempo real para formularios y archivos, con feedback visual mediante *Toast Notifications*.
- **Modo Oscuro**: Refinamiento del tema visual para reducir la fatiga visual.

---

## 🛠️ Cambios Técnicos
- **Arquitectura MVVM**: Refactorización completa de las vistas principales (`Dashboard`, `Transactions`) para seguir patrones de diseño limpios.
- **Resiliencia**: Aumento del timeout para consultas a Ollama (5 min) y mejora en la lógica de reintentos.
- **Seguridad**: Validación de integridad de archivos y sanitización de inputs mejorada.

---

## 📦 Instalación
1. Descargue el archivo `FinanzasPersonalAI_Setup_v2.1.0.msi` o la versión portable `.zip`.
2. Si actualiza desde v1.0, la base de datos se migrará automáticamente.
3. **Requisito**: Se recomienda tener Ollama instalado para las funciones de IA, aunque el sistema funciona en modo *fallback* con reglas locales.

---
*Desarrollado con ❤️ y privacidad por Alan Henselane.*