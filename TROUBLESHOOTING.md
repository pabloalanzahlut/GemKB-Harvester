# 🔧 Guía de Solución de Problemas (Troubleshooting)

Esta guía está diseñada para ayudar a resolver los problemas más comunes encontrados en **Windows Gaming Focus**.

## 🔴 Problemas Críticos (La aplicación no funciona)

### 1. La aplicación no inicia o se cierra inmediatamente
**Síntoma**: Al hacer doble clic en el ejecutable o script, aparece una ventana brevemente y luego nada.
**Causa Probable**: Falta de privilegios de administrador o política de ejecución de scripts restrictiva.
**Solución**:
1. Ejecute el script de validación: `.\validate_env.ps1` como Administrador.
2. Asegúrese de haber ejecutado `Set-ExecutionPolicy Bypass -Scope Process` en PowerShell.

---

## 🟡 Problemas de Funcionalidad

### 3. El script muestra errores de "Hash Mismatch"
**Síntoma**: Al intentar descargar herramientas (como 7-Zip), aparece un error rojo indicando que el hash no coincide.
**Causa**: La versión online del archivo ha cambiado o la descarga fue corrupta.
**Solución**:
1. Verifique su conexión a internet.
2. Actualice el archivo `config/config.json` con la URL y Hash SHA256 más recientes de la herramienta fallida.

### 4. No se detecta la GPU NVIDIA
**Síntoma**: El log muestra "No se detectó una GPU NVIDIA. Saltando optimizaciones." aunque tenga una tarjeta NVIDIA.
**Solución**:
1. Verifique que los drivers de NVIDIA estén instalados y actualizados.
2. Asegúrese de que WMI/CIM esté funcionando correctamente en su sistema.

### 5. Error al crear Punto de Restauración
**Síntoma**: El script advierte que no se pudo crear el punto de restauración.
**Solución**:
1. Verifique que tenga al menos 5GB de espacio libre en el disco del sistema.
2. Asegúrese de que la protección del sistema esté habilitada para la unidad C:.

### 6. La interfaz gráfica (WinUI) no compila
**Síntoma**: Errores de MSBuild al intentar generar el ejecutable.
**Solución**:
1. Ejecute el script de reparación de estructura: `.\fix_project_structure.ps1`.
2. Asegúrese de tener instalado el SDK de .NET 6.0 o superior.

---

---

## 📞 Canal de Soporte

Si el problema persiste después de intentar estos pasos:

1. Recopile los siguientes archivos:
   - `C:\GamingFocus_Log_*.txt` (Log de ejecución)
   - Captura de pantalla del error.

2. Abra un **Issue** en el repositorio del proyecto con los detalles.

---
**Tip Pro**: El script de emergencia `rollback_emergency.ps1` puede revertir cambios críticos de red y servicios si su sistema se vuelve inestable. Úselo antes de intentar reparaciones mayores.