# 🧪 Guía de Testing e Integración - Finanzas Personal AI v2.1

Esta guía describe los procedimientos para validar la integración de los nuevos módulos (Fuentes, Búsqueda, Settings) y las mejoras de UX.

## 1. Pruebas de Integración (End-to-End)

### Escenario A: Flujo de Conocimiento Externo
**Objetivo**: Verificar que una fuente externa se indexa y es buscable.

1. **Configurar Fuente**:
   - Ir a `📡 Fuentes`.
   - Agregar una nueva fuente tipo "Folder".
   - Seleccionar una carpeta que contenga archivos `.txt` o `.pdf`.
   - Verificar que el estado sea "✅ Activo".

2. **Verificar Indexación**:
   - Ir a `📁 Context Manager`.
   - Arrastrar un archivo nuevo a la zona de carga.
   - Confirmar notificación Toast "✅ Archivo guardado".

3. **Búsqueda Global**:
   - Ir a `🔍 Búsqueda`.
   - Escribir una palabra clave contenida en el archivo del paso 1.
   - **Resultado Esperado**: El archivo debe aparecer en la lista de resultados con un snippet de texto correcto.
   - Probar el botón "📂 Abrir" para verificar que abre el archivo original.

### Escenario B: Configuración y Persistencia
**Objetivo**: Asegurar que los cambios en Settings afectan a la aplicación.

1. **Cambiar Configuración**:
   - Ir a `⚙️ Configuración` -> Pestaña `UI`.
   - Cambiar "Idioma" o togglear "Sonido al completar".
   - Clic en "💾 Guardar".

2. **Validar Persistencia**:
   - Cerrar la aplicación completamente.
   - Volver a abrir.
   - Ir a `⚙️ Configuración` y verificar que los cambios se mantuvieron.

## 2. Pruebas de UX (Experiencia de Usuario)

### Notificaciones Toast
- **Acción**: Agregar una transacción válida.
- **Esperado**: Aparece una notificación verde flotante en la esquina superior derecha que se desvanece automáticamente tras 3 segundos. No debe bloquear la UI.

- **Acción**: Intentar importar un Excel corrupto.
- **Esperado**: Aparece un `MessageBox` de error (los errores críticos siguen siendo modales para asegurar lectura) o un Toast rojo si es un error menor.

### Navegación
- Clic rápido entre pestañas del sidebar (`Dashboard` -> `YouTube` -> `Fuentes`).
- **Esperado**: La transición es instantánea, el título del encabezado cambia correctamente y el estado de las vistas se mantiene (ej. texto en cajas de búsqueda).

## 3. Validación de Performance

### Carga de Dashboard
- Con >1000 transacciones en base de datos.
- **Esperado**: El Dashboard debe cargar en <1 segundo. Los gráficos se renderizan en hilo secundario sin congelar la ventana.

### Búsqueda Full-Text
- Búsqueda con término común (ej. "dinero") en base de datos de 50MB.
- **Esperado**: Resultados en <500ms.

---

## 📝 Reporte de Bugs
Si encuentras fallos durante estas pruebas, regístralos en `Docs/KNOWN_ISSUES.md` con el prefijo `[INT-FAIL]`.

**Estado de Validación**: 🟡 Pendiente de ejecución manual.