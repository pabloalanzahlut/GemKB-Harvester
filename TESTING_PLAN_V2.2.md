# 🧪 Plan de Pruebas y Validación v2.2

Este documento describe la estrategia y los procedimientos de prueba para garantizar la calidad, rendimiento, accesibilidad y seguridad de Finanzas Personal AI.

---

### 1. Pruebas Unitarias (Motor de Cálculo)
- **Framework**: xUnit
- **Librerías**: Moq, FluentAssertions
- **Objetivo**: `DashboardViewModel`, `FinancialEngine` y otros servicios core.
- **Cobertura Mínima**: **≥90%** en lógica de negocio crítica (cálculo de métricas).
- **Verificación**: Se valida el cálculo correcto de Cash Flow, Ratios de Deuda, Health Score, etc., con datos simulados y casos límite.

### 2. Test de Integración y Rendimiento (Carga de Datos)
- **Objetivo**: Validar el rendimiento del Dashboard con un volumen de datos realista.
- **Setup**:
    1. Base de datos (LocalDB/SQLite) poblada con **10,000 transacciones** generadas mediante script.
    2. Entorno de ejecución limpio, sin otras aplicaciones consumiendo recursos significativos.
- **Procedimiento**:
    1. Iniciar la aplicación con un cronómetro.
    2. Medir el tiempo desde el inicio hasta que el Dashboard es completamente interactivo (gráficos y tarjetas renderizadas).
- **Criterio de Aceptación (5.2)**:
    - **Tiempo de carga < 2 segundos**.

### 3. Test de Concurrencia (Aislamiento de Estado)
- **Objetivo**: Asegurar que múltiples instancias de ViewModels o servicios no comparten estado mutable, previniendo condiciones de carrera.
- **Procedimiento (5.3)**:
    1. Se ejecuta una prueba (ver `DashboardViewModelTests.cs`) que instancia dos `DashboardViewModel` en paralelo.
    2. Cada instancia se alimenta con un conjunto de datos diferente a través de mocks.
    3. Se ejecutan sus métodos de carga (`LoadDataAsync`) simultáneamente usando `Task.WhenAll`.
- **Criterio de Aceptación**:
    - Los valores de las métricas calculadas en cada ViewModel deben ser independientes y corresponder a sus respectivos conjuntos de datos. No debe haber contaminación cruzada.

### 4. Auditoría de Accesibilidad (WCAG 2.1 AA)
- **Objetivo**: Garantizar que la aplicación es usable por personas con discapacidades visuales o motoras.
- **Herramientas**:
    - **Accessibility Insights for Windows**: Para análisis automático y guiado.
    - **Narrador de Windows**: Para pruebas de lector de pantalla.
- **Checklist de Verificación (5.4)**:
    - **Contraste**: Todo el texto y componentes UI deben tener un ratio de contraste de color **≥4.5:1**.
    - **Navegación por Teclado**: Se debe poder acceder y operar todos los elementos interactivos usando solo el teclado (Tab, Shift+Tab, Enter, Espacio, Flechas). El foco debe ser siempre visible.
    - **Soporte para Lector de Pantalla**: Todos los controles deben tener nombres accesibles (propiedades de UI Automation). El lector de pantalla debe anunciar correctamente el propósito y estado de cada control.

### 5. Test de Aislamiento de Red (Air-Gapped)
- **Objetivo**: Verificar que la aplicación cumple su promesa de ser 100% offline y no realiza ninguna comunicación de red.
- **Procedimiento (5.5)**:
    1. **Preparar Entorno**:
        - Desactivar el adaptador de red físico/WiFi del sistema operativo.
        - Configurar el Firewall de Windows para bloquear todas las conexiones salientes para `FinanzasPersonal.exe`, incluyendo el tráfico de loopback (127.0.0.1).
    2. **Ejecutar la Aplicación**:
        - Iniciar la aplicación y navegar por todas sus funcionalidades (Dashboard, Transacciones, Importación, AI Advisor en modo offline).
    3. **Monitorear y Verificar**:
        - Usar el Monitor de Recursos de Windows (Pestaña Red) para confirmar que no hay actividad de red asociada al proceso.
        - Usar Process Explorer (Sysinternals) para verificar que el módulo `System.Net.Http.dll` (o similares) no está cargado en el proceso.
- **Criterio de Aceptación**:
    - La aplicación debe ser **100% funcional** en su modo offline.
    - **Cero excepciones** relacionadas con la red (`HttpRequestException`, `SocketException`, etc.).
    - **Cero intentos** de resolución DNS.
    - **Ningún módulo de red** de alto nivel cargado en el proceso.