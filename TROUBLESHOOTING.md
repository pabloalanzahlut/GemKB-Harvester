# 🔧 Guía de Solución de Problemas (Troubleshooting)

Esta guía está diseñada para ayudar a resolver los problemas más comunes encontrados en **Finanzas Personal AI**.

## 🔴 Problemas Críticos (La aplicación no funciona)

### 1. La aplicación no inicia o se cierra inmediatamente
**Síntoma**: Al hacer doble clic en el ejecutable, aparece un spinner brevemente y luego nada.
**Causa Probable**: Falta el Runtime de .NET 9.0.
**Solución**:
1. Ejecute el script de validación: `.\Validate-Finanzas.ps1`.

---

## 🟡 Problemas de Funcionalidad

### 3. El Asesor IA responde "Ollama Offline"
**Síntoma**: El chat funciona pero las respuestas son genéricas o indican que se usa el motor de respaldo.
**Causa**: El servicio Ollama no está corriendo o no es accesible.
**Solución**:
1. Asegúrese de tener Ollama instalado.
2. Abra una terminal y ejecute: `ollama serve`.
3. Verifique que el modelo esté descargado: `ollama list`. Debería ver `llama3`.
4. Si usa otro modelo, actualice `settings.json` -> `ai` -> `model`.

### 4. No se pueden procesar videos de YouTube
**Síntoma**: Error al hacer clic en "Fetch Transcript".
**Solución**:
1. Verifique su conexión a internet (necesaria solo para esta función).
2. Asegúrese de que la URL sea válida (formato `https://www.youtube.com/watch?v=...`).
3. Algunos videos tienen subtítulos desactivados o restringidos; intente con otro video.

### 5. Error en Protocolo SynthLearn
**Síntoma**: El procesamiento de IA falla o devuelve texto vacío.
**Solución**:
1. Verifique que Ollama esté corriendo y tenga el modelo `phi3` o `llama3` cargado.
2. Revise si la transcripción original es demasiado corta o irrelevante (score bajo).

### 6. Los archivos PDF no se importan en Context Manager
**Síntoma**: Arrastrar un archivo no hace nada o muestra error.
**Solución**:
1. Verifique que el archivo no esté protegido con contraseña.
2. Asegúrese de que el archivo sea texto seleccionable (no imagen escaneada).
3. El tamaño máximo por archivo es 50MB.

---

---

## 📞 Canal de Soporte

Si el problema persiste después de intentar estos pasos:

1. Recopile los siguientes archivos:
   - `logs/app.log` (Log de aplicación)
   - Captura de pantalla del error.

2. Envíe un reporte mediante la función **Feedback** en la aplicación (Icono de sobre en la barra superior).

3. O contacte al equipo de Customer Success: `support@finanzaspersonal.ai`

---
**Tip Pro**: El "Botón de Pánico" (rojo) en la barra lateral crea un backup completo del estado actual. Úselo antes de intentar reparaciones mayores.