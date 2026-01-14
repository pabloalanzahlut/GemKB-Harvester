# ⚙️ Manual de Operaciones - Finanzas Personal AI v2.0

## 1. Requisitos del Sistema
- **Sistema Operativo**: Windows 10 versión 1903 o superior, Windows 11 (x64).
- **Runtime**: .NET 9.0 Desktop Runtime.
- **IA Local (Opcional)**: Ollama v0.1.20+ ejecutándose en puerto 11434.
- **Hardware**: Mínimo 8GB RAM (16GB recomendado para IA local), 500MB espacio en disco + almacenamiento para KB.

## 2. Instalación y Despliegue
1. **Despliegue**: Extraiga el paquete `v2.0.0_GemKBHarvester_Portable.zip` en una ubicación segura (ej: `C:\Apps\FinanzasAI`).
2. **Verificación**: Ejecute el script `Validate-Finanzas.ps1` en PowerShell como administrador para confirmar permisos y dependencias.
3. **Inicialización**: Ejecute `GemKB Harvester.exe`. El sistema aplicará migraciones de EF Core automáticamente en el primer inicio.

## 3. Gestión de Configuración (`settings.json`)

| Sección | Parámetro | Descripción | Valor por Defecto |
|---------|-----------|-------------|-------------------|
| `general` | `backupEnabled` | Habilita copias de seguridad automáticas al cerrar. | `true` |
| `general` | `autoBackupPath` | Ruta absoluta para almacenar archivos ZIP de respaldo. | `Backups/` |
| `ai` | `ollamaUrl` | Endpoint API de Ollama. | `http://localhost:11434/api/generate` |
| `financial` | `criticalDebtThresholdPercent` | % de deuda sobre ingreso anual para alerta roja. | `50` |
| `financial` | `minSavingsRatePercent` | % mínimo de ahorro mensual recomendado. | `10` |
| `financial` | `autoTrackMonthly` | Activa el seguimiento automático de métricas mensuales. | `true` |
| `ui` | `darkMode` | Activa el tema oscuro de la interfaz. | `true` |
| `processing` | `diskSpaceWarningThresholdGb` | Umbral de advertencia de espacio en disco (GB). | `10` |
| `processing` | `diskSpaceCriticalThresholdGb` | Umbral crítico de espacio en disco (GB). | `5` |

## 4. Procedimientos de Mantenimiento

### 4.1 Respaldo y Recuperación (Disaster Recovery)
**Respaldo (Backup):**
- **Automático**: Se genera en `autoBackupPath` si está habilitado.
- **Manual (Pánico)**: Activado desde la interfaz (Botón Rojo). Genera un snapshot completo inmediato.

**Restauración:**
1. Detenga la aplicación.
2. Localice el archivo ZIP más reciente en la carpeta de backups.
3. Extraiga el contenido sobre la carpeta de instalación.

### 4.2 Rotación de Logs
- **Ubicación**: Carpeta `logs/`.
- **Política**:
  - `app.log`: Rotación diaria automática (RollingFile). Se recomienda purga manual de archivos > 90 días.

### 4.5 Monitoreo de Recursos
- **Indicadores**: Barra inferior muestra archivos pendientes y espacio en disco.
- **Alertas**:
  - 🟡 **Amarillo**: Espacio < `diskSpaceWarningThresholdGb`. Planificar limpieza.
  - 🔴 **Rojo**: Espacio < `diskSpaceCriticalThresholdGb`. El procesamiento batch podría detenerse.

## 5. Solución de Problemas (Troubleshooting)

### Incidente: "IA Offline / Fallback Mode"
- **Síntoma**: El asesor responde con reglas genéricas en lugar de análisis profundo.
- **Diagnóstico**: Verifique si `http://localhost:11434` es accesible.
- **Solución**: Inicie Ollama (`ollama serve`). Asegúrese de haber descargado el modelo configurado (`ollama pull llama3`).

## 6. Auditoría y Seguridad
- **Integridad de Archivos**: El sistema verifica checksums SHA256 de archivos críticos al inicio. Si falla, reinstale el ejecutable.
- **Sanitización**: El sistema rechaza automáticamente inputs con patrones de inyección SQL/XSS. Revise logs para intentos de ataque bloqueados.

---
**Soporte Técnico**: Contactar al equipo de desarrollo interno o consultar la Wiki del repositorio.