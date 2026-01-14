# 📖 Manual de Usuario - Finanzas Personal AI v2.1

## 🚀 Inicio Rápido

### Primera Ejecución
1. Ejecute `FinanzasPersonal.exe`
2. La aplicación creará automáticamente la estructura de carpetas necesaria en `%LocalAppData%\FinanzasPersonal`.
3. Verá el **Dashboard** con estadísticas en cero

## 🏠 Navegación Principal

La aplicación tiene un **sidebar lateral** con 8 secciones:

### 🏠 Dashboard
- **Vista principal** con resumen de finanzas
- **Tarjetas de estadísticas**: Balance Total, Ingresos Mensuales, Gastos Mensuales
- **Tabla de transacciones recientes**: Últimas 10 operaciones
- **Panel de contexto activo**: Archivos cargados
- **AI Insight**: Sugerencias automáticas basadas en tus patrones
- **Gráficos Interactivos**: Tendencias de ingresos/gastos y distribución por categorías.
- **Estado del Sistema**: Indicadores de salud de IA

### 💳 Transactions
- Listado completo de todas tus transacciones
- Filtros por fecha, categoría, monto
- Edición y eliminación de registros

### 📁 Context Manager
- **Drag & Drop**: Arrastra archivos PDF, CSV o TXT
- **Listado de archivos**: Ver todos los documentos cargados
- **Checksums**: Verificación de integridad automática
    
### 🎥 YouTube Transcription (Nuevo)
- **Importación**: Pegar URL de videos financieros
- **Procesamiento**: Extracción automática de transcripciones
- **SynthLearn**: Conversión de video a módulo de aprendizaje estructurado

### 📡 Fuentes
- **Gestión de Fuentes**: Activa/desactiva carpetas, URLs o canales para el procesamiento.
- **Importar/Exportar**: Guarda y carga la configuración de tus fuentes en formato CSV.
- **Reporte de Selección**: Genera un archivo de texto con los archivos procesados de las fuentes activas.

### 🔍 Búsqueda Global
- **Búsqueda por palabra clave**: Encuentra información en toda tu Base de Conocimiento.
- **Resultados contextuales**: Muestra fragmentos de texto con el término buscado resaltado.
- **Filtros**: Filtrado por fecha, dominio (Finanzas, Inversiones, etc.) y tipo de fuente.

### 🤖 AI Advisor
- **Selector de Dominio**: Elige entre Finanzas, Inversiones o Negocios
- **Chat interactivo**: Haz preguntas sobre tus finanzas
- **Modo offline**: Si Ollama no está disponible, usa la base de conocimiento local

### ⚙️ Settings (Configuración)
- Acceso rápido a preferencias de IA, Rutas y Apariencia.

## 💰 Gestión de Transacciones

### Agregar un Nuevo Gasto
1. Haz clic en el botón **"+ New Transaction"** (esquina superior derecha)
2. Ingresa el **monto** del gasto
3. Ingresa una **descripción** (ej: "Compra de supermercado")
4. La transacción se guardará automáticamente en el archivo local de transacciones.

### 📋 Categorías de Transacciones
Al crear una nueva transacción, puedes seleccionar una categoría de la lista desplegable.
- **Al pasar el mouse**, la categoría resalta en gris claro.
- **Al seleccionarla**, resalta en azul para mayor claridad.

*Para navegar con teclado, usa las flechas arriba/abajo y presiona Enter para confirmar.*

### Importación y Exportación Masiva (Excel)
- **Importar**: Utiliza el botón **"📥 Importar Excel"** para cargar múltiples transacciones desde una plantilla `.xlsx`. El sistema detectará fechas, montos y categorías automáticamente.
- **Exportar**: Utiliza **"📤 Exportar Excel"** para generar una copia de seguridad legible de todas tus transacciones para análisis externo o respaldo.

### Ver Transacciones Recientes
- En el Dashboard, la tabla muestra las últimas operaciones
- Haz clic en **"View All"** para ver el historial completo

## 📁 Gestión de Contexto

### Cargar Archivos de Contexto
1. Ve a **Context Manager** desde el sidebar
2. **Arrastra archivos** a la zona de "Drag files here"
3. Los archivos se procesarán automáticamente
4. El texto extraído se guardará como JSON en la carpeta de contexto local.

### Tipos de Archivo Soportados
- **PDF**: Extractos bancarios, facturas
- **CSV**: Exportaciones de bancos
- **TXT**: Notas, presupuestos

### Procesamiento de Videos (YouTube)
1. Navegue a la sección **YouTube Transcription**.
2. Pegue la URL del video (ej: `https://www.youtube.com/watch?v=...`).
3. Haga clic en **"Fetch Transcript"**.
4. Una vez obtenido el texto, use **"Process with SynthLearn"** para que la IA estructure el contenido.
5. Finalmente, guarde el resultado en la Base de Conocimiento (KB) con **"Save to KB"**.

> **Nota**: Esta función alimenta automáticamente al Asesor IA con nuevo conocimiento sobre inversiones o estrategias financieras extraídas de los videos.

### Configuración de Procesamiento
Dentro de la pestaña de **YouTube Transcription**, encontrarás una sección para configurar las carpetas de trabajo:
- **Carpeta de entrada**: Directorio donde colocas las transcripciones crudas para ser procesadas en lote (función futura).
- **Carpeta de salida**: Directorio donde se guardarán los archivos de conocimiento (`.txt`) generados.

Puedes abrir estas carpetas directamente desde la aplicación y guardar tus rutas preferidas. La configuración se mantiene entre sesiones.

### Opciones de Procesamiento
- **Modo Seguro**: Cuando está activado, normaliza los nombres de los archivos para evitar caracteres problemáticos y asegurar compatibilidad entre sistemas.
- **Optimizar (Solo Texto Útil)**: Aplica un protocolo de limpieza estricto al contenido de las transcripciones, eliminando "filler words", timestamps y otro ruido para mejorar la calidad de la Knowledge Base.

### Gestor de Cola (Batch Processing)
Debajo de la configuración de procesamiento, encontrarás el **Gestor de Cola**. Este te permite procesar múltiples archivos de transcripción en lote.

- **➕ Añadir a Cola**: Selecciona uno o varios archivos `.txt` de tu `Carpeta de entrada` para agregarlos a la lista de procesamiento.
- **▶️ Iniciar Proceso**: Comienza a procesar todos los archivos en estado "Pending" o "Paused". El estado de cada archivo se actualizará en tiempo real.
- **⏸️ Pausar**: Detiene el procesamiento después de que el archivo actual finalice. Puedes reanudarlo más tarde con "Iniciar Proceso".
- **🧹 Limpiar Todo**: Elimina todos los archivos de la cola (no borra los archivos físicos).
- **🗑️**: Elimina un archivo específico de la cola.

La cola se guarda automáticamente, por lo que puedes cerrar la aplicación y continuar el procesamiento más tarde.

### 📊 Carga de Contexto Financiero (Excel)
Al importar un archivo Excel (ej. `Presupuesto anual.xlsx`), el sistema no solo carga las transacciones, sino que también extrae un contexto financiero profundo para potenciar al Asesor de IA.

**Datos Extraídos Automáticamente:**
- **Historial Financiero**: Ingresos, gastos y ahorro mes a mes.
- **Modelos de Negocio**: Desde la hoja "GUIA INVERSIONES (Entrada o Salida)", se extraen todos los tipos de inversión y negocio que has evaluado.
- **Métricas Clave**: El sistema calcula tu tasa de ahorro, ratios de deuda y genera alertas de salud financiera.

Este contexto se guarda localmente y permite que el Asesor Local te ofrezca pronósticos y recomendaciones basadas en **tus datos reales y tus propias ideas de inversión**.

### Registro de Actividad (Logs)
En la parte inferior de la ventana principal, encontrarás un panel desplegable con el **Registro de Actividad**.
- Muestra eventos en tiempo real: inicios de proceso, errores, advertencias de espacio en disco, etc.
- **Niveles**: INFO (azul), WARNING (amarillo), ERROR (rojo).
- **Limpieza**: Usa el botón "🧹 Limpiar Registro" para vaciar la vista actual (no borra el archivo de log histórico).

Este panel es vital para monitorear operaciones largas sin interrumpir tu trabajo.

## 🧠 Asesor Local

### 🧠 Asesor Local con Pronóstico
Cuando has cargado tu contexto desde un archivo Excel, el Asesor Local se vuelve mucho más poderoso. Al hacer clic en **“Analizar”**, el asesor:
- **Evalúa tu situación actual** usando tu historial real.
- **Identifica riesgos y oportunidades** basándose en tus métricas.
- **Pronostica tendencias** a 6 meses si mantienes el ritmo actual.
- **Recomienda acciones concretas** y personalizadas (ej: “Reduce gastos en suscripciones en €30/mes”).
- **Compara modelos de negocio** que has evaluado para sugerir cuál tiene mayor potencial para ti.

### Hacer una Consulta
1. Ve a **AI Advisor** desde el sidebar
2. Selecciona el **Dominio** de conocimiento:
   - 💰 **Finanzas Personales**: Ahorro, presupuestos, deudas
   - 📈 **Inversiones**: Bolsa, dividendos, ETFs
   - 💼 **Negocios Digitales**: Emprendimiento, marketing
3. Escribe tu pregunta en el cuadro de texto
4. Haz clic en **"🧠 Analyze"**
5. El asesor responderá usando:
   - **Ollama** (si está online)
   - **Knowledge Engine** (si está offline, usando tus transcripciones)

### Ejemplos de Preguntas
- "¿Cómo puedo reducir mis gastos mensuales?"
- "¿Cuál es la mejor estrategia para invertir en dividendos?"
- "¿Qué es un embudo de ventas digital?"

### 📂 Base de Conocimiento (Knowledge Base)
El sistema utiliza una arquitectura RAG (Retrieval-Augmented Generation) local.
- **Fuente 1**: Archivos cargados en Context Manager.
- **Fuente 2**: Transcripciones de YouTube procesadas.
- **Fuente 3**: Archivos JSON/TXT manuales en la carpeta `knowledge/`.

El motor reindexa automáticamente el contenido nuevo para que esté disponible en sus consultas al Asesor.

## ⚙️ Menú de Herramientas

### 🏥 Verificar Salud
- Comprueba el estado del sistema
- Verifica conectividad con la base de datos
- **Mantenimiento**: Ejecuta optimización de base de datos (Shrink) si es necesario

### 🔧 Settings
Abre la ventana de configuración donde puedes ajustar:
- **🧠 IA**: Modelo (phi3/llama3), URL del servidor, Timeout y Fallback.
- **💰 Finanzas**: Umbrales de alerta de deuda, tasa de ahorro objetivo y categorías personalizadas.
- **🎨 UI**: Tema oscuro/claro, notificaciones y sonido.
- **📂 Rutas**: Carpetas de entrada/salida y ubicación de backups.

*Para acceder, haz clic en el botón “⚙️” en la barra superior de la aplicación.*

### ⚙️ Menú Superior
Al hacer clic en **“Archivo”**, **“Herramientas”** o **“Ayuda”**, se despliega un submenu con opciones clave:
- **Archivo**: Salir
- **Herramientas**: Verificar Salud, Botón de Pánico, Reparar Integridad
- **Ayuda**: Manual de Usuario, Acerca de

*Para acceder, haz clic en el menú correspondiente en la barra superior.*

### � BOTÓN DE PÁNICO
- **Ubicación**: Sidebar inferior (botón rojo)
- **Función**: Crea un respaldo inmediato de todos tus datos
- **Archivo generado**: `backups/panic_YYYYMMDD_HHMMSS.zip`
- **Uso**: Solo en emergencias (cambio de PC, reinstalación, etc.)

### 📊 Reportes y Feedback
- **Exportar Reporte PDF**: Genera un documento profesional con resumen ejecutivo, gráficos de tendencias y tablas de transacciones.
- **Feedback / Soporte**: Usa el botón **📧** en la barra superior para enviar reportes de error o sugerencias directamente al equipo de desarrollo (simulado localmente).
- **Ayuda**: El botón **❓** abre esta guía de solución de problemas.

## 🔒 Privacidad y Seguridad

### ✅ Garantías de Privacidad
- **100% Local**: Ningún dato sale de tu computadora
- **Sin Internet**: La aplicación funciona completamente offline
- **Auditoría**: Todas las operaciones críticas se registran en el panel de actividad.

### 🔐 Protección de Datos
- Los datos se almacenan localmente en tu perfil de usuario.
- **Backup**: Utiliza el Botón de Pánico para crear copias de seguridad periódicas.

## 🆘 Solución de Problemas

### La aplicación no inicia
1. Verificar que .NET Runtime esté instalado.
2. Ejecutar `Validate-Finanzas.ps1` para diagnóstico.

### El asesor no responde
1. Verificar que Ollama esté ejecutándose (si se usa modo online)
2. Verificar que existan archivos JSON en `knowledge/`
3. Revisar que el dominio seleccionado tenga datos
4. Consultar `logs/app.log` para errores de conexión HTTP

### Error al agregar transacción
1. Verificar que el monto sea un número válido
2. Consultar el panel de actividad para detalles.

## 📞 Soporte

Para más información técnica, consulte:
- `TECHNICAL_FINANZAS.md`: Documentación técnica completa
- `GUIA_TRANSCRIPCIONES.md`: Cómo crear bases de conocimiento
- `ANALISIS_EXPERTOS.md`: Análisis de calidad y mejoras futuras

---

**Versión**: 2.1.0  
**Última actualización**: 2026-01-12

## ❓ FAQ
- **¿Puedo usarlo sin internet?** Sí, el programa está diseñado para ser 100% offline.
- **¿Qué pasa si no tengo Ollama?** El asesor usará reglas financieras predefinidas (p. ej., ratios de deuda).
