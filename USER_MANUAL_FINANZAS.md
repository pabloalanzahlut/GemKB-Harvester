# 📖 Manual de Usuario - Finanzas Personal AI v2.2

## 🚀 Inicio Rápido

### Primera Ejecución
1. Ejecute `FinanzasPersonal.exe`
2. La aplicación creará automáticamente la estructura de carpetas necesaria en `%LocalAppData%\FinanzasPersonal`.
3. Verá el **Dashboard** con estadísticas en cero

## 🏠 Navegación Principal

La aplicación tiene un **sidebar lateral** con 8 secciones:

### 🏠 Dashboard (NUEVO - Enriquecido al 100%)
- **Vista principal** con **Breadcrumbs interactivos** (Inicio > Dashboard) y resumen de finanzas.
- **Tarjetas de estadísticas**: Balance Total, Ingresos Mensuales, Gastos Mensuales, **Proyecciones a 6M/12M**
- **Tabla de transacciones recientes**: Últimas 10 operaciones
- **Panel de contexto activo**: Archivos cargados
- **Estados Vacíos Inteligentes**: Indicaciones claras cuando no hay datos ("⚠ Sin datos registrados", "🔍 Carga tus transacciones").
- **AI Insight**: Sugerencias automáticas basadas en tus patrones y **tendencias**
- **Gráficos Interactivos**: Tendencias de ingresos/gastos y distribución por categorías
- **Estado del Sistema**: Indicadores de salud de IA

#### 🆕 Nuevas Secciones del Dashboard (v2.2):

##### 📈 Proyecciones Financieras
- **Proyección 6 Meses**: Muestra tu balance proyectado en 6 meses considerando inflación (3%) y retorno (7%)
- **Proyección 12 Meses**: Vista extendida a un año con crecimiento compuesto
- **Proyección FIRE**: Años estimados para alcanzar la independencia financiera
- **Gráfico de Proyección Mensual**: Evolución mes a mes del balance proyectado

##### 📊 Análisis de Tendencias
- **Tendencias de Ingresos**: Cambio porcentual a 3, 6 y 12 meses
- **Tendencias de Gastos**: Evolución de gastos con indicador de dirección (↗️ Creciendo, ↘️ Decayendo, ➡️ Estable)
- **Tendencias de Ahorro**: Seguimiento de mejoramiento/empeoramiento
- **Volatilidad**: Medida de estabilidad de ingresos y gastos
- **Consistencia de Ahorro**: % de meses con ahorro positivo

##### 📉 Análisis Comparativo
- **Month-over-Month (MoM)**: Comparación mes actual vs mes anterior
- **Year-over-Year (YoY)**: Comparación vs mismo mes del año pasado
- **Comparación vs Promedios**: Desviación de promedios móviles (3M, 6M, 12M)
- **Rankings**: Posición de este mes entre todos los meses históricos
  - "Mes #3 de ingresos de 15 meses"
  - "Mes #1 de ahorro de 15 meses" (mejor mes)

##### 🎯 Métricas Avanzadas Wealth OS
- **Net Worth**: Patrimonio neto calculado
- **Debt-to-Income Ratio**: Ratio deuda/ingresos
- **Financial Independence Ratio**: % completado hacia FIRE
- **Data Quality Score**: % de transacciones categorizadas
- **Gap to FIRE Target**: Diferencia entre tasa de ahorro actual y objetivo (50%)

##### ✨ Recomendaciones Interactivas (Wealth OS)
- **Botones de Acción**: Cada recomendación incluye un botón contextual (ej: `[ ▶ Ejecutar Diagnóstico ]`) que te lleva directamente a la sección relevante para tomar acción.
- **Indicador de Progreso de Módulos**: Visualiza tu avance en el sistema Wealth OS con un indicador de estado: `[1] ● Pendiente | [2] ⏳ Bloqueado`.
- **Tooltips Educativos**: Pasa el mouse sobre el ícono `?` junto a métricas clave (ej: "Ratio Deuda/Patrimonio") para obtener una explicación clara de su significado y valores ideales.

##### 🚀 Componentes del Dashboard Interactivo (v2.3)
- **Panel de Resumen de Métricas**: Visualiza 4 indicadores clave de tu salud financiera (Ahorro, Cash Flow, Deuda, Health Score) y recibe un consejo contextual dinámico para mejorar.
- **Widget de Objetivos Financieros**: Define una meta (ej. "Fondo de Emergencia") y sigue tu progreso con una barra visual, un contador de tiempo restante y un estado claro ("On Track" / "Behind").
- **Acciones Rápidas**: Una barra de botones centralizada para las operaciones más comunes: `+ Transacción`, `Importar CSV`, `Exportar Datos` y `Ver Reporte`.
- **Panel de Notificaciones Persistentes**: Un área de alertas dentro de la app te notificará sobre eventos importantes (ej. "5 transacciones sin categorizar", "Meta de ahorro alcanzada") que requieren tu atención.

### 💳 Transactions
- Listado completo de todas tus transacciones
- **Filtros Avanzados**: Utiliza el panel superior para filtrar por descripción, categoría, rango de fechas y tipo de transacción (Ingreso/Gasto).
- Edición y eliminación de registros

### 📊 Budgets (Nuevo v2.4)
- **Gestión de Presupuestos**: Define límites de gasto mensuales por categoría.
- **Seguimiento Visual**: Observa tu progreso con barras de colores que indican cuánto has gastado de tu presupuesto.
- **Alertas Implícitas**: Identifica rápidamente las categorías donde te estás acercando o has excedido el límite.

### 📁 Context Manager
- **Drag & Drop**: Arrastra archivos PDF, CSV o TXT
- **Listado de archivos**: Ver todos los documentos cargados
- **Checksums**: Verificación de integridad automática
    
### 🎥 YouTube Transcription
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
- **🆕 Nuevo**: El asesor ahora incluye información de tendencias y proyecciones en sus recomendaciones

### ⚙️ Settings (Configuración)
- Acceso rápido a preferencias de IA, Rutas y Apariencia.

## 💰 Gestión de Transacciones

### Agregar un Nuevo Gasto
1. Haz clic en el botón **"+ New Transaction"** (esquina superior izquierda, botón primario)
2. Ingresa el **monto** del gasto (debe ser un valor positivo; el sistema no admite montos negativos).
3. Ingresa una **descripción** (ej: "Compra de supermercado")
4. La transacción se guardará automáticamente en el archivo local de transacciones.

### 📋 Categorías de Transacciones
Al crear una nueva transacción, puedes seleccionar una categoría de la lista desplegable.
- **Al pasar el mouse**, la categoría resalta en gris claro.
- **Al seleccionarla**, resalta en azul para mayor claridad.

> **Nota sobre Transferencias**: Si seleccionas la categoría "Transferencia", el monto **no se contabilizará** en tus Ingresos ni Gastos del Dashboard. Esto evita duplicar movimientos de dinero entre tus propias cuentas.

*Para navegar con teclado, usa las flechas arriba/abajo y presiona Enter para confirmar.*

### Importación y Exportación Masiva (Excel)
- **Importar**: Utiliza el botón **"📥 Importar Excel"** para cargar múltiples transacciones desde una plantilla `.xlsx`. El sistema detectará fechas, montos y categorías automáticamente.
  - *Nota*: El importador omitirá automáticamente filas con errores de fórmula o celdas vacías para proteger la integridad de tus datos.
- **Exportar**: Utiliza **"📤 Exportar Excel"** para generar una copia de seguridad legible de todas tus transacciones para análisis externo o respaldo.

### Ver Transacciones Recientes
- En el Dashboard, la tabla muestra las últimas operaciones
- Haz clic en **"View All"** para ver el historial completo

## 📈 Entendiendo las Métricas del Dashboard

### 🔮 Proyecciones (NUEVO)
**¿Qué son?**
Las proyecciones estiman tu situación financiera futura basándose en tus patrones históricos actuales.

**¿Cómo se calculan?**
- Se analizan tus últimos 6 meses de datos
- Se asume inflación del 3% anual en gastos
- Se asume retorno del 7% anual en inversiones
- Se proyecta mes a mes acumulando ahorros + retornos

**Cómo interpretar:**
- **Proyección 6M**: "En 6 meses tendrás €X si mantienes este ritmo"
- **Proyección FIRE**: "Faltan X años para tu independencia financiera"

### 📊 Tendencias (NUEVO)
**¿Qué son?**
Indicadores de dirección que muestran si tus finanzas están mejorando o empeorando.

**Indicadores:**
- **↗️ Creciendo**: +5% o más (positivo para ingresos/ahorro, negativo para gastos)
- **↘️ Decayendo**: -5% o más
- **➡️ Estable**: Entre -5% y +5%

**Cómo interpretar:**
- Ingresos ↗️: Tus ingresos están aumentando - ¡excelente!
- Gastos ↗️: Tus gastos están aumentando - revisa categorías
- Ahorro ↗️: Estás ahorrando más cada mes - ¡sigue así!

### 📉 Comparativos (NUEVO)
**Month-over-Month (MoM):**
Compara este mes vs el mes anterior.
- +10% en ingresos: "Ganaste 10% más que el mes pasado"
- -5% en gastos: "Gastaste 5% menos que el mes pasado"

**Year-over-Year (YoY):**
Compara vs el mismo mes del año pasado.
- Útil para ver crecimiento anual real
- Elimina estacionalidad

**Rankings:**
- "Mes #3 de ingresos de 15 meses" = Este es tu tercer mejor mes de ingresos
- "Mes #1 de ahorro" = ¡Este es tu mejor mes de ahorro histórico!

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

Este contexto se guarda localmente y permite que el Asesor Local te ofrezca **pronósticos y recomendaciones basadas en tus datos reales**.

### Registro de Actividad (Logs)
En la parte inferior de la ventana principal, encontrarás un panel desplegable con el **Registro de Actividad**.
- Muestra eventos en tiempo real: inicios de proceso, errores, advertencias de espacio en disco, etc.
- **Niveles**: INFO (azul), WARNING (amarillo), ERROR (rojo).
- **Limpieza**: Usa el botón "🧹 Limpiar Registro" para vaciar la vista actual (no borra el archivo de log histórico).

Este panel es vital para monitorear operaciones largas sin interrumpir tu trabajo.

## 🧠 Asesor Local

### 🧠 Asesor Local con Pronóstico
Cuando has cargado tu contexto desde un archivo Excel, el Asesor Local se vuelve mucho más poderoso. Al hacer clic en **"Analizar"**, el asesor:
- **Evalúa tu situación actual** usando tu historial real.
- **Identifica riesgos y oportunidades** basándose en tus métricas.
- **Pronostica tendencias** a 6 meses si mantienes el ritmo actual.
- **Recomienda acciones concretas** y personalizadas (ej: "Reduce gastos en suscripciones en €30/mes").
- **Compara modelos de negocio** que has evaluado para sugerir cuál tiene mayor potencial para ti.
- **🆕 NUEVO**: Analiza tendencias y proyecciones para darte recomendaciones de Wealth OS

### Ejemplos de Consultas Mejoradas (v2.2)
- "¿Cómo van mis tendencias de ahorro?"
- "¿Cuándo alcanzaré FIRE según mis proyecciones?"
- "¿Estoy mejorando o empeorando financieramente?"
- "¿Cómo me comparo con el mes pasado?"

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
   - **🆕 Tus datos financieros reales** (tendencias, proyecciones, comparativos)

### 📂 Base de Conocimiento (Knowledge Base)
El sistema utiliza una arquitectura RAG (Retrieval-Augmented Generation) local.
- **Fuente 1**: Archivos cargados en Context Manager.
- **Fuente 2**: Transcripciones de YouTube procesadas.
- **Fuente 3**: Archivos JSON/TXT manuales en la carpeta `knowledge/`.
- **🆕 Fuente 4**: Tus propios datos financieros históricos y proyecciones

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

*Para acceder, haz clic en el botón "⚙️" en la barra superior de la aplicación.*

### ⚙️ Menú Superior
La barra superior ha sido reorganizada para mayor eficiencia:
- **Izquierda**: Botón **"+ Nueva Transacción"**.
- **Centro**: Acceso directo a **"Diagnóstico Inicial"** (destacado si está pendiente).
- **Derecha**: Menú **"⋮ Herramientas"** que agrupa:
  - Exportar, Configuración, Manual de Usuario, Verificar Salud, Botón de Pánico.

### BOTÓN DE PÁNICO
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

### Las proyecciones no aparecen (NUEVO v2.2)
1. Necesitas al menos 2 meses de datos históricos
2. Verifica que tengas transacciones categorizadas
3. Consulta el panel de actividad para errores de cálculo

## 📞 Soporte

Para más información técnica, consulte:
- `TECHNICAL_FINANZAS.md`: Documentación técnica completa con detalles de implementación
- `GUIA_TRANSCRIPCIONES.md`: Cómo crear bases de conocimiento
- `ANALISIS_EXPERTOS.md`: Análisis de calidad y mejoras futuras

---

**Versión**: 2.2.0  
**Última actualización**: 2026-01-31
**Novedades v2.2**: Proyecciones, Tendencias y Análisis Comparativos al 100%

## ❓ FAQ

### Generales
- **¿Puedo usarlo sin internet?** Sí, el programa está diseñado para ser 100% offline.
- **¿Qué pasa si no tengo Ollama?** El asesor usará reglas financieras predefinidas y tus datos históricos.

### Sobre Proyecciones (NUEVO v2.2)
- **¿Las proyecciones son garantías?** No, son estimaciones basadas en datos históricos. El mercado y tu situación pueden cambiar.
- **¿Con qué frecuencia se actualizan?** Cada vez que cargas el Dashboard o agregas nuevas transacciones.
- **¿Qué datos necesito?** Mínimo 2 meses de transacciones para tendencias, 6+ meses para proyecciones más precisas.

### Sobre Tendencias (NUEVO v2.2)
- **¿Qué significa "Estable"?** Cambios entre -5% y +5% se consideran estables (variación normal).
- **¿Por qué mis tendencias son negativas?** Pueden ser temporales o indicar necesidad de ajustar gastos. Revisa las recomendaciones del asesor.

### Sobre Comparativos (NUEVO v2.2)
- **¿Qué es MoM vs YoY?** MoM compara con el mes pasado, YoY con el mismo mes del año pasado. YoY es mejor para ver crecimiento real.
- **¿Cómo se calculan los rankings?** Se ordenan todos los meses históricos por la métrica y se indica la posición del mes actual.
