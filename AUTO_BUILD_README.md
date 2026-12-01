# 🔧 AUTO-BUILD SISTEMA - Instrucciones de Uso

## 📁 Archivos Disponibles

| Archivo | Descripción | Cuándo usar |
|---------|-------------|-------------|
| `AUTO_BUILD.bat` | Watch mode mejorado (batch) | Para desarrollo continuo con recarga automática |
| `AUTO_BUILD.ps1` | Watch mode mejorado (PowerShell) | Recomendado: Más robusto y maneja errores mejor |
| `QUICK_RESTART.bat` | Reinicio rápido | Cuando solo necesitas recargar después de cambios |
| `AUTO_WATCH.bat` | Watch mode simple | Método alternativo (sin matar proceso) |

---

## 🚀 Opciones de Uso

### Opción 1: AUTO_BUILD.ps1 (RECOMENDADO) ✅

**Características:**
- ✅ Detecta y cierra instancias en ejecución automáticamente
- ✅ Espera 2 segundos antes de iniciar para asegurar liberación de archivos
- ✅ Mensajes de estado claros en color
- ✅ Manejo de errores robusto
- ✅ Compila automáticamente cada vez que guardas cambios

**Uso:**
```
1. Click derecho en AUTO_BUILD.ps1
2. Click en "Ejecutar con PowerShell"
```

---

### Opción 2: AUTO_BUILD.bat (MEJORADO)

**Características:**
- ✅ Detecta y cierra instancias en ejecución
- ✅ Espera antes de iniciar
- ✅ Compila automáticamente con hot reload

**Uso:**
```
1. Doble click en AUTO_BUILD.bat
```

---

### Opción 3: QUICK_RESTART.bat (RÁPIDO)

**Características:**
- ✅ Compilación limpia (--no-incremental)
- ✅ Cierra y reinicia la aplicación
- ✅ Muy rápido para cambios pequeños

**Uso:**
```
1. Haz tus cambios al código
2. Guarda (Ctrl+S)
3. Doble click en QUICK_RESTART.bat
```

---

### Opción 4: AUTO_WATCH.bat (SIMPLE)

**Características:**
- ⚠️ No cierra instancias en ejecución
- ✅ Hot reload activado
- ⚠️ Puede dar error de archivo bloqueado

**Uso:**
```
1. Cierra la aplicación manualmente
2. Doble click en AUTO_WATCH.bat
```

---

## 🎯 Flujo de Trabajo Recomendado

### Para desarrollo continuo:
```
1. Abre AUTO_BUILD.ps1 (recomendado) o AUTO_BUILD.bat
2. Deja la ventana abierta mientras desarrollas
3. Haz cambios al código
4. Guarda (Ctrl+S)
5. La app se recompila y recarga automáticamente
```

### Para cambios rápidos:
```
1. Haz tu cambio
2. Guarda (Ctrl+S)
3. Doble click en QUICK_RESTART.bat
4. App se reinicia con el nuevo código
```

---

## ⚠️ Solución de Problemas

### Problema: "The process cannot access the file because it is being used by another process"

**Causa:** La aplicación está en ejecución y tiene bloqueado el archivo .exe

**Soluciones:**

1. **Cierra manualmente:**
   ```
   1. Cierra la aplicación Finanzas Personal
   2. Ejecuta de nuevo AUTO_BUILD.bat
   ```

2. **Usa AUTO_BUILD.ps1 (automático):**
   ```
   1. Click derecho en AUTO_BUILD.ps1
   2. Click en "Ejecutar con PowerShell"
   ```

3. **Usa QUICK_RESTART.bat:**
   ```
   1. Doble click en QUICK_RESTART.bat
   ```

---

### Problema: "Hot reload is not enabled"

**Causa:** dotnet watch no puede conectar a la aplicación en ejecución

**Solución:**
```
1. Cierra completamente la aplicación
2. Usa AUTO_BUILD.ps1 en lugar de AUTO_BUILD.bat
3. PowerShell maneja mejor las conexiones
```

---

### Problema: "No se puede copiar el archivo"

**Causa:** El archivo .exe está bloqueado por el proceso en ejecución

**Solución:**
```
1. Ejecuta este comando en el terminal:
   taskkill /F /IM FinanzasPersonal.exe
2. Espera 2 segundos
3. Ejecuta de nuevo AUTO_BUILD.bat
```

---

## 🔧 Configuración de PowerShell

### Si AUTO_BUILD.ps1 no se ejecuta por restricción de ejecución:

1. Abre PowerShell como Administrador
2. Ejecuta:
   ```powershell
   Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
   ```
3. Responde "S" cuando pregunte
4. Intenta ejecutar AUTO_BUILD.ps1 de nuevo

---

## 💡 Consejos

1. **Cierra la app antes de hacer cambios grandes** para evitar conflictos
2. **Usa PowerShell (AUTO_BUILD.ps1)** para mejor manejo de errores
3. **Usa QUICK_RESTART.bat** para cambios rápidos (más rápido que watch)
4. **Mantén la ventana de watch abierta** en el fondo mientras desarrollas
5. **Si hay error**, lee el mensaje de error en la ventana de watch

---

## 📊 Comparación de Scripts

| Script | Auto-kill | Hot Reload | Robustez | Velocidad |
|--------|-----------|------------|----------|----------|
| AUTO_BUILD.ps1 | ✅ | ✅ | ⭐⭐⭐⭐⭐ | Media |
| AUTO_BUILD.bat | ✅ | ✅ | ⭐⭐⭐⭐ | Media |
| QUICK_RESTART.bat | ✅ | ❌ | ⭐⭐⭐ | Muy Rápida |
| AUTO_WATCH.bat | ❌ | ✅ | ⭐⭐ | Media |

---

## 🎓 Comandos Manuales Alternativos

### Si prefieres usar el terminal directamente:

**Watch mode (PowerShell):**
```powershell
cd "C:\Users\Alan\source\repos\GemKB Harvester"
dotnet watch --project "FinanzasPersonal.csproj" run
```

**Watch mode (CMD):**
```cmd
cd "C:\Users\Alan\source\repos\GemKB Harvester"
dotnet watch --project "FinanzasPersonal.csproj" run
```

**Build manual + run:**
```cmd
cd "C:\Users\Alan\source\repos\GemKB Harvester"
dotnet build --no-incremental
cd "bin\Debug\net9.0-windows10.0.19041.0"
start FinanzasPersonal.exe
```

---

## ❓ Preguntas Frecuentes

**Q: ¿Cuál script debo usar?**
A: Usa AUTO_BUILD.ps1 para desarrollo continuo. Es el más robusto.

**Q: ¿Por qué no se actualiza mi app?**
A: La app está en ejecución y bloqueada. Usa QUICK_RESTART.bat para cerrar y reiniciar.

**Q: ¿Puedo tener múltiples instancias de watch?**
A: No. Solo una instancia de watch debe estar activa a la vez.

**Q: ¿Qué pasa si cierro la ventana de watch?**
A: La app continuará ejecutándose, pero ya no se recompilará automáticamente.

---

## 📞 Ayuda

Si encuentras problemas:

1. Cierra TODAS las ventanas de FinanzasPersonal y watch
2. Ejecuta QUICK_RESTART.bat para iniciar limpio
3. Si persiste el problema, revisa el error en la ventana de watch

---

**Última actualización:** 2026-02-03
**Versión:** 2.0
