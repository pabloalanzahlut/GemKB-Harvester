# 📋 Product Backlog - Finanzas Personal AI

Este documento rastrea las historias de usuario, mejoras técnicas y bugs conocidos, priorizados por valor de negocio.

## 🟢 Sprint Actual (En Progreso)
| ID | Tipo | Título | Prioridad | Estimación | Estado |
|----|------|--------|-----------|------------|--------|
| US-001 | Feature | Validación robusta de inputs en formularios de transacción | Alta | 3 pts | 🚧 In Progress |
| US-002 | UX | Implementar Loading Spinners para operaciones asíncronas | Alta | 2 pts | 🚧 In Progress |
| US-003 | Security | Migrar almacenamiento de claves a Windows DPAPI | Crítica | 5 pts | 📅 To Do |

## 🟡 Next Up (Próximo Sprint)
| ID | Tipo | Título | Historia de Usuario | Prioridad |
|----|------|--------|---------------------|-----------|
| US-004 | Feature | Gestión de Presupuestos | *Como usuario, quiero definir límites de gasto por categoría para recibir alertas visuales.* | Alta |
| US-005 | Feature | Transacciones Recurrentes | *Como usuario, quiero configurar gastos fijos (alquiler, internet) para que se generen solos.* | Alta |
| US-006 | Tech | Refactorización a MVVM Puro | *Como desarrollador, quiero mover toda la lógica de UI a ViewModels para facilitar el testing.* | Media |
| US-007 | Feature | Gráficos Interactivos | *Como usuario, quiero ver un gráfico de torta de mis gastos para entender mi distribución.* | Media |

## 🔵 Backlog General (Futuro)

### Épica: Conectividad y Datos
- [ ] **Importación Bancaria (OFX/QIF)**: Soporte para importar extractos directamente desde el banco.
- [ ] **Exportación Avanzada**: Generar reportes en PDF y Excel con tablas dinámicas.
- [ ] **Sincronización Móvil (Local)**: Sincronización vía WiFi con una app compañera (futura).

### Épica: Inteligencia Artificial Avanzada
- [ ] **Análisis de Sentimiento de Mercado**: Usar IA para analizar noticias financieras descargadas.
- [ ] **Simulación de Escenarios (Monte Carlo)**: Proyectar patrimonio a 10/20 años basado en inflación y retorno.
- [ ] **Chat de Voz**: Integración con Whisper para hablar con el asesor.

### Épica: Gamificación y Hábitos
- [ ] **Sistema de Logros**: Medallas por alcanzar hitos de ahorro (ej: "Primer 1k", "Fondo de Emergencia").
- [ ] **Modo Monje**: Bloqueo de interfaz para revisión profunda de finanzas sin distracciones.

## 🔴 Deuda Técnica y Bugs
- [ ] **Bug**: El scroll en la lista de transacciones se siente lento con >1000 registros (Necesita virtualización).
- [ ] **Tech**: Actualizar a .NET 10 (cuando esté estable).
- [ ] **Tech**: Implementar pruebas unitarias para `FinancialDataService`.

---
**Criterios de Priorización (MoSCoW):**
- **Must Have**: Funcionalidad crítica, seguridad, integridad de datos.
- **Should Have**: Presupuestos, reportes básicos.
- **Could Have**: Temas personalizados, gamificación.
- **Won't Have**: Nube pública, suscripciones, publicidad.