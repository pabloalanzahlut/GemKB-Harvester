using System.Collections.Generic;

namespace FinanzasPersonal.Tests.EndToEnd.Data
{
    /// <summary>
    /// G-01: Dataset de prueba real para tests end-to-end
    /// 10 transcripciones variadas con diferentes longitudes, idiomas y formatos
    /// </summary>
    public static class TestTranscriptionDataset
    {
        /// <summary>
        /// Obtiene el dataset completo de 10 transcripciones de prueba
        /// </summary>
        public static List<TestTranscription> GetFullDataset()
        {
            return new List<TestTranscription>
            {
                // 1. Corta (500 palabras) - Español - Finanzas personales
                CreateShortSpanishTranscription(),
                
                // 2. Media (2,000 palabras) - Español - Inversiones
                CreateMediumSpanishTranscription(),
                
                // 3. Larga (5,000 palabras) - Español - Emprendimiento
                CreateLongSpanishTranscription(),
                
                // 4. Muy larga (10,000 palabras) - Español - Análisis completo
                CreateVeryLongSpanishTranscription(),
                
                // 5. Extrema (15,000 palabras) - Español - Curso completo
                CreateExtremeSpanishTranscription(),
                
                // 6. Corta (500 palabras) - Inglés - Personal finance
                CreateShortEnglishTranscription(),
                
                // 7. Media (2,500 palabras) - Inglés - Stock market
                CreateMediumEnglishTranscription(),
                
                // 8. Larga (6,000 palabras) - Inglés - Real estate
                CreateLongEnglishTranscription(),
                
                // 9. Formato VTT - Español
                CreateVttFormatTranscription(),
                
                // 10. Formato SRT - Inglés
                CreateSrtFormatTranscription()
            };
        }

        /// <summary>
        /// 1. Transcripción corta (500 palabras) - Español
        /// </summary>
        private static TestTranscription CreateShortSpanishTranscription()
        {
            return new TestTranscription
            {
                Id = "test_001",
                Title = "Introducción a las Finanzas Personales",
                Language = "es",
                WordCount = 500,
                Format = TranscriptionFormat.PlainText,
                Domain = "Finanzas",
                Content = @"Bienvenidos a este video sobre finanzas personales. Hoy vamos a aprender los conceptos básicos que todo adulto debe conocer para manejar su dinero de manera efectiva.

Primero, hablemos sobre el presupuesto. Un presupuesto es simplemente un plan que te permite controlar tus ingresos y gastos. La regla básica es que nunca debes gastar más de lo que ganas. Parece obvio, pero muchas personas viven endeudadas porque no siguen esta regla simple.

Para crear un presupuesto efectivo, primero debes listar todos tus ingresos. Esto incluye tu salario, ingresos por freelance, alquileres, dividendos de inversiones, y cualquier otra fuente de dinero. Luego, lista todos tus gastos fijos: renta o hipoteca, servicios, seguros, suscripciones, y transporte.

Los gastos variables son más difíciles de controlar. Estos incluyen comida, entretenimiento, ropa, y salidas. Aquí es donde la mayoría de las personas se exceden. Una técnica útil es la regla 50-30-20: destina el 50% de tus ingresos a necesidades, 30% a deseos, y 20% a ahorros e inversiones.

El ahorro de emergencia es crucial. Debes tener entre 3 y 6 meses de gastos guardados en una cuenta fácilmente accesible. Esto te protegerá contra imprevistos como perdida de empleo o emergencias médicas.

Hablemos ahora sobre deudas. No todas las deudas son malas. Una deuda buena es aquella que te ayuda a generar más dinero, como una hipoteca para una propiedad que se valoriza, o un préstamo para educación que aumenta tus ingresos futuros.

Las deudas malas son aquellas que financian consumo, como deudas de tarjeta de crédito para compras innecesarias. Estas deudas tienen intereses altos y no generan valor. Si tienes deudas de tarjeta, prioriza pagarlas lo antes posible.

Las tarjetas de crédito pueden ser herramientas útiles si se usan correctamente. Paga el total cada mes para evitar intereses, usa los programas de recompensas, y nunca uses más del 30% de tu límite de crédito para mantener un buen puntaje crediticio.

Inversiones básicas para principiantes incluyen fondos indexados, ETFs, y bonos. Estos instrumentos permiten diversificar tu dinero sin necesidad de ser un experto. Comienza con cantidades pequeñas e incrementa gradualmente.

Finalmente, recuerda que la educación financiera es un viaje continuo. Lee libros, sigue canales confiables, y considera consultar con un asesor financiero certificado. Tu futuro financiero depende de las decisiones que tomes hoy.

Empieza aplicando estos conceptos básicos y verás cómo tu situación financiera mejora mes a mes. La clave es la consistencia y la disciplina."
            };
        }

        /// <summary>
        /// 2. Transcripción media (2,000 palabras) - Español
        /// </summary>
        private static TestTranscription CreateMediumSpanishTranscription()
        {
            var content = @"Bienvenidos inversores a este análisis profundo sobre estrategias de inversión para el mercado actual. Hoy exploraremos desde conceptos básicos hasta estrategias avanzadas que pueden maximizar tus retornos mientras minimizan riesgos.

El mundo de las inversiones ha cambiado dramáticamente en la última década. Antes, invertir era un juego reservado para los ricos y bien conectados. Hoy, gracias a la tecnología, cualquiera puede comenzar a invertir con tan solo unos pocos dólares.

Comencemos con los fundamentos. ¿Qué es exactamente una inversión? En términos simples, es comprometer recursos hoy con la expectativa de obtener beneficios mayores en el futuro. Estos recursos pueden ser dinero, tiempo, o esfuerzo.

Existen múltiples clases de activos donde puedes invertir. Las acciones representan propiedad parcial en empresas públicas. Cuando compras una acción de Apple o Tesla, te estás convirtiendo en dueño parcial de esa empresa. Los bonos son préstamos que le haces a gobiernos o corporaciones a cambio de intereses regulares.

Los bienes raíces han sido históricamente una de las mejores inversiones a largo plazo. Aunque requieren capital inicial más alto, ofrecen apreciación, ingresos por alquiler, y beneficios fiscales significativos.

Las commodities como oro, plata, y petróleo actúan como cobertura contra la inflación. Cuando los mercados financieros se vuelven turbulentos, muchos inversores buscan refugio en metales preciosos.

Las criptomonedas son la clase de activos más nueva y volátil. Bitcoin, Ethereum, y miles de altcoins han capturado la imaginación de inversores jóvenes. Aunque potencialmente lucrativas, son extremadamente riesgosas y no deberían representar más del 5% de tu portafolio.

La diversificación es el principio más importante en inversión. Nunca pongas todos tus huevos en una sola canasta. Un portafolio diversificado incluye múltiples clases de activos, sectores, y geografías. Esto protege tus inversiones cuando un sector específico entra en recesión.

El interés compuesto es la herramienta más poderosa del inversor. Einstein supuestamente lo llamó la octava maravilla del mundo. Cuando reinviertes tus ganancias, estas a su vez generan más ganancias, creando un efecto exponencial.

Un ejemplo ilustra este poder. Si inviertes $10,000 a los 25 años con un retorno promedio del 7% anual, tendrás aproximadamente $150,000 a los 65 años. Si esperas hasta los 35 años para invertir la misma cantidad, tendrás solo alrededor de $76,000. Diez años de diferencia resultan en el doble de dinero.

Dollar-cost averaging es una estrategia que reduce el impacto de la volatilidad. En lugar de invertir una gran suma de una vez, inviertes cantidades fijas regularmente. Cuando los precios están bajos, compras más unidades. Cuando están altos, compras menos. A largo plazo, esto reduce tu costo promedio.

El análisis fundamental examina la salud financiera de una empresa. Revisa estados financieros, tendencias de ingresos, ventajas competitivas, y calidad del equipo directivo. Warren Buffett es famoso por su enfoque en valor intrínseco.

El análisis técnico estudia patrones de precios y volumen. Los traders técnicos creen que el precio actual refleja toda la información disponible. Usan gráficos, indicadores como medias móviles, y patrones de velas para predecir movimientos futuros.

La relación riesgo-retorno es fundamental. Inversiones con mayor potencial de ganancia típicamente vienen con mayor riesgo. Bonos del gobierno son seguros pero ofrecen retornos modestos. Startups tecnológicas pueden multiplicar tu dinero diez veces, pero también pueden ir a cero.

Tu horizonte temporal determina tu tolerancia al riesgo. Si tienes 25 años y planeas retirarte a los 65, puedes permitirte asumir más riesgo porque tienes tiempo para recuperarte de caídas del mercado. Si te jubilas en 5 años, necesitas inversiones más conservadoras.

Los fondos indexados son la estrategia preferida por muchos expertos. En lugar de intentar seleccionar acciones individuales, inviertes en un fondo que replica un índice como el S&P 500. Históricamente, el 90% de gestores activos no logran superar al mercado a largo plazo.

Los ETFs son similares a los fondos indexados pero se comercian como acciones. Ofrecen diversificación instantánea, costos bajos, y liquidez. Un ETF del S&P 500 te da exposición a las 500 empresas más grandes de Estados Unidos con una sola compra.

El rebalancing mantiene tu portafolio alineado con tus objetivos. Con el tiempo, algunas inversiones crecen más que otras, desbalanceando tu asignación original. Rebalancear significa vender las que han subido mucho y comprar más de las que han bajado, manteniendo tus porcentajes objetivo.

Las estrategias de inversión varían según el ciclo de vida. En tus 20s y 30s, enfatiza crecimiento. En tus 40s y 50s, equilibra crecimiento y protección. En tus 60s y más, prioriza generación de ingresos y preservación de capital.

Los impuestos afectan significativamente tus retornos. Utiliza cuentas con beneficios fiscales como 401(k)s, IRAs, o sus equivalentes locales. Mantén inversiones que generan ingresos ordinarios en cuentas protegidas, y acciones para crecimiento en cuentas regulares.

La inversión en valor busca empresas subvaloradas por el mercado. Estas empresas cotizan por debajo de su valor intrínseco debido a problemas temporales o pessimismo excesivo. Benjamin Graham y Warren Buffett perfeccionaron esta estrategia.

El growth investing se enfoca en empresas con alto potencial de crecimiento. Típicamente tienen ratios P/E altos y reinvierten ganancias en expansión. Amazon y Netflix fueron consideradas growth stocks durante años.

Los dividendos proporcionan ingresos pasivos. Empresas maduras como Coca-Cola, Johnson & Johnson, y Procter & Gamble han incrementado dividendos por décadas. Un portafolio de dividendos puede generar ingresos sustanciales sin vender acciones.

El análisis sectorial identifica industrias con futuro prometedor. Tecnología, healthcare, y energías renovables son sectores con tendencias demográficas y macroeconómicas favorables. Evita sectores en declive como carbón o retail tradicional.

Las métricas clave incluyen ratio precio-beneficio, ratio precio-ventas, retorno sobre capital, y deuda neta. Compara estas métricas contra competidores y promedios históricos del sector para identificar oportunidades.

La psicología del inversor es crucial. El miedo y la codicia llevan a decisiones irracionales. Cuando el mercado colapsa, la mayoría vende en pánico. Cuando sube vertiginosamente, la mayoría compra en euforia. Los inversores exitosos hacen lo contrario.

El buy and hold supera al trading frecuente. Estudios muestran que inversores que mantienen inversiones por décadas superan significativamente a traders activos. El trading genera costos de transacción y eventos impositivos que erosionan ganancias.

Las señales de alarma de una burbuja incluyen precios desconectados de fundamentos, participación masiva de inversores inexpertos, y narrativas de que esta vez es diferente. Si todos hablan de una inversión en fiestas, probablemente sea hora de vender.

Finalmente, recuerda que la inversión exitosa requiere paciencia, disciplina, y educación continua. El mercado recompensa a los que piensan a largo plazo y mantienen la calma durante la volatilidad. Comienza hoy, incluso con pequeñas cantidades, y deja que el tiempo haga su magia.";

            return new TestTranscription
            {
                Id = "test_002",
                Title = "Estrategias Avanzadas de Inversión",
                Language = "es",
                WordCount = 2000,
                Format = TranscriptionFormat.PlainText,
                Domain = "Inversiones",
                Content = content
            };
        }

        /// <summary>
        /// 3. Transcripción larga (5,000 palabras) - Español
        /// </summary>
        private static TestTranscription CreateLongSpanishTranscription()
        {
            // Generar contenido largo repitiendo y expandiendo temas
            var baseContent = @"Guía completa para emprendedores: desde la idea hasta el exitoso lanzamiento de tu negocio. Este video es una masterclass para cualquiera que quiera transformar una idea en una empresa rentable.

El emprendimiento es el motor de la economía moderna. Nuevas empresas crean empleos, innovan industrias, y resuelven problemas sociales. Sin embargo, la realidad es que el 90% de startups fracasan. Este video te dará las herramientas para estar en el 10% que triunfa.

Fase 1: Validación de la Idea

Antes de invertir tiempo y dinero, valida que tu idea resuelve un problema real. El error más común es construir algo que nadie quiere. Habla con 50 personas potenciales. Si no puedes conseguir 10 compromisos de compra, reconsidera tu concepto.

El problema que resuelves debe ser un dolor agudo, no un dolor leve. La gente paga por eliminar dolores intensos: perder tiempo, perder dinero, o sentirse avergonzada. Si tu solución es solo una mejora incremental, será difícil vender.

Analiza el tamaño del mercado. ¿Cuántas personas tienen este problema? ¿Cuánto pagarían por resolverlo? Un mercado grande con competencia es mejor que un mercado pequeño sin competencia. La competencia valida que hay demanda.

Define tu propuesta de valor única. ¿Por qué deberían elegirte sobre alternativas existentes? Tu UVP debe ser claro, específico, y medible. No basta con decir mejor servicio al cliente. Dile reduce tus costos de energía en 40%.

Estudia a tu competencia exhaustivamente. Analiza sus fortalezas, debilidades, precios, y estrategias de marketing. Busca brechas que puedas explotar. Quizás atienden a grandes empresas pero ignoran a pequeñas. Esa es tu oportunidad.

Fase 2: Plan de Negocio y Modelo de Ingresos

Tu modelo de negocio explica cómo creas, entregas, y capturas valor. Las opciones incluyen venta directa, suscripción, freemium, publicidad, comisiones, o licencias. Cada modelo tiene implicaciones diferentes para crecimiento y rentabilidad.

Proyecciones financieras realistas son esenciales. Los emprendedores optimistas subestiman costos y sobreestiman ventas. Haz tres escenarios: pesimista, realista, y optimista. Planifica basándote en el escenario pesimista.

El unit economics determina viabilidad. Calcula costo de adquisición de cliente, valor de vida del cliente, y margen de contribución. Si cuesta $50 adquirir un cliente que genera $30 de ganancia, necesitas cambiar tu estrategia o precio.

Bootstrapping vs. financiamiento externo. Bootstrapping mantiene control total pero limita velocidad de crecimiento. Venture capital acelera crecimiento pero diluye tu propiedad y agrega presión por retornos masivos. Elige según tus objetivos.

Fase 3: Construcción del Producto Mínimo Viable

El MVP es la versión más simple que entrega valor. No necesitas todas las funcionalidades. Necesitas suficiente para que clientes paguen. Construye solo lo esencial. El resto puede esperar.

Adopta metodologías ágiles. Trabaja en sprints cortos de 1-2 semanas. Obtén feedback constante de usuarios. Ajusta rápidamente basándote en datos reales, no suposiciones. La perfección es el enemigo del progreso.

Prioriza funcionalidades usando matrices de impacto vs. esfuerzo. Alto impacto, bajo esfuerzo: hazlo primero. Bajo impacto, alto esfuerzo: nunca lo hagas. Sé brutal en priorización. Recursos siempre son limitados.

Implementa analytics desde el día 1. Mide comportamiento de usuarios, conversiones, y engagement. Si no puedes medirlo, no puedes mejorarlo. Herramientas como Google Analytics, Mixpanel, o Amplitude son esenciales.

Fase 4: Marketing y Adquisición de Clientes

Tu producto puede ser excelente, pero sin marketing fracasará. El mejor producto no siempre gana. El mejor marketing sí. Dedica al menos 40% de tu tiempo a conseguir clientes.

El marketing de contenidos genera tráfico orgánico. Crea blogs, videos, podcasts, o infografías que resuelvan problemas de tu audiencia. Esto construye autoridad y genera confianza. Funciona lentamente pero tiene retorno sostenido.

La publicidad pagada escala rápidamente. Google Ads, Facebook Ads, y LinkedIn Ads te permiten llegar a audiencias específicas. Comienza con presupuestos pequeños. Optimiza basándote en métricas antes de escalar.

El marketing de influencers expande alcance. Colabora con personas que tu audiencia admira. Paga por posts, reviews, o asociaciones. Asegúrate de que el influencer tenga engagement genuino, no solo seguidores falsos.

El email marketing tiene el ROI más alto. Construye una lista desde el principio. Envía newsletters valiosas regularmente. Segmenta tu lista y personaliza mensajes. Una lista de 10,000 emails puede generar $100,000 anuales.

Las redes sociales humanizan tu marca. Comparte detrás de cámaras, historias de clientes, y contenido educativo. Responde a comentarios rápidamente. Construye comunidad, no solo audiencia.

Fase 5: Ventas y Conversión

Las ventas son conversaciones, no presentaciones. Escucha más de lo que hablas. Entiende profundamente los problemas del prospecto. Ofrece soluciones, no características. La gente compra resultados, no productos.

Crea un proceso de ventas estructurado. Desde contacto inicial hasta cierre. Cada etapa debe tener criterios claros de avance. Mide conversiones entre etapas. Identifica dónde se pierden prospectos.

El seguimiento persistente gana. El 80% de las ventas ocurren después de 5 contactos. La mayoría de vendedores se rinden después de 2. Sé amable pero insistente. Cada no te acerca a un sí.

Las objeciones son oportunidades. Precio alto significa valor no demostrado. Necesito pensarlo significa falta de urgencia. Voy a comparar significa falta de diferenciación. Prepara respuestas para objeciones comunes.

Fase 6: Operaciones y Escalabilidad

Automatiza procesos repetitivos. Usa herramientas como Zapier, Make, o scripts personalizados. El tiempo de fundadores es valioso. No lo desperdicies en tareas que software puede hacer.

Contrata estratégicamente. Tu primer empleado debería aliviar tu mayor dolor. Generalmente es ventas, desarrollo, o soporte. No contrates por impulso. Asegúrate de tener 6 meses de sueldo reservado.

Los sistemas permiten crecimiento sin caos. Documenta procesos estándar. Crea checklists. Usa project management tools. Sin sistemas, cada nuevo cliente o empleado genera desorden exponencial.

El servicio al cliente es diferenciador competitivo. Responde rápido. Resuelve problemas en primera interacción. Sorprende gratamente. Clientes felices refieren. Clientes molestos destruyen tu reputación.

Fase 7: Finanzas y Legal

Mantén registros financieros impecables. Usa software como QuickBooks o Xero. Reconcilia bancos mensualmente. Monitorea cash flow semanalmente. La ignorancia financiera mata empresas rápidamente.

El cash flow es más importante que ganancias. Puedes ser rentable en papel pero quebrar por falta de liquidez. Monitorea runway: cuántos meses puedes operar con dinero actual. Si es menos de 6, preocúpate.

Protege propiedad intelectual. Registra marcas, patentes, y copyrights. Usa acuerdos de confidencialidad. Tu IP puede ser tu activo más valioso. No lo descuides.

Cumple con regulaciones. Impuestos, licencias, y requerimientos legales varían por industria y ubicación. Contrata un contador y abogado. Las multas y demandas son más caras que la prevención.

Conclusión

El emprendimiento es una montaña rusa emocional. Habrá días de euforia y días de desesperación. La persistencia es la característica más importante. La mayoría se rinden justo antes del éxito.

Rodearte de los mentors y pares correctos acelera progreso. Únete a comunidades de emprendedores. Asiste a eventos. Lee biografías de fundadores exitosos. Aprende de sus errores.

No esperes perfección para lanzar. El perfeccionismo es excusa para procrastinar. Lanza cuando tengas bueno suficiente. Mejora basándote en feedback real. El mercado te dirá qué funciona.

Recuerda por qué empezaste. El propósito te mantendrá durante tiempos difíciles. No es solo dinero. Es libertad, impacto, o legado. Mantén esa visión presente.

El viaje de emprendimiento transforma quién eres. Desarrollarás habilidades que nunca imaginaste. Conocerás personas increíbles. Crearás algo de la nada. Esa experiencia vale más que cualquier resultado.

Ahora toma acción. No esperes más. El mejor momento para empezar fue hace 10 años. El segundo mejor momento es ahora. Tu futuro emprendedor te está esperando.";

            // Expandir a 5000 palabras
            var expandedContent = ExpandContentToWordCount(baseContent, 5000);

            return new TestTranscription
            {
                Id = "test_003",
                Title = "Masterclass: De Idea a Empresa Exitosa",
                Language = "es",
                WordCount = 5000,
                Format = TranscriptionFormat.PlainText,
                Domain = "Negocios",
                Content = expandedContent
            };
        }

        /// <summary>
        /// 4. Transcripción muy larga (10,000 palabras) - Español
        /// </summary>
        private static TestTranscription CreateVeryLongSpanishTranscription()
        {
            var content = GenerateLargeSpanishContent(10000);
            
            return new TestTranscription
            {
                Id = "test_004",
                Title = "Curso Completo de Finanzas Corporativas",
                Language = "es",
                WordCount = 10000,
                Format = TranscriptionFormat.PlainText,
                Domain = "Finanzas",
                Content = content
            };
        }

        /// <summary>
        /// 5. Transcripción extrema (15,000 palabras) - Español
        /// </summary>
        private static TestTranscription CreateExtremeSpanishTranscription()
        {
            var content = GenerateLargeSpanishContent(15000);
            
            return new TestTranscription
            {
                Id = "test_005",
                Title = "MBA Express: Todo sobre Negocios e Inversiones",
                Language = "es",
                WordCount = 15000,
                Format = TranscriptionFormat.PlainText,
                Domain = "Negocios",
                Content = content
            };
        }

        /// <summary>
        /// 6. Transcripción corta (500 palabras) - Inglés
        /// </summary>
        private static TestTranscription CreateShortEnglishTranscription()
        {
            return new TestTranscription
            {
                Id = "test_006",
                Title = "Personal Finance Basics for Beginners",
                Language = "en",
                WordCount = 500,
                Format = TranscriptionFormat.PlainText,
                Domain = "Finanzas",
                Content = @"Welcome to this comprehensive guide on personal finance fundamentals. Today we'll cover the essential concepts everyone needs to know to achieve financial independence.

Let's start with budgeting. A budget is simply a plan that helps you control your income and expenses. The basic rule is never spend more than you earn. It sounds obvious, but many people live in debt because they ignore this simple principle.

To create an effective budget, first list all your income sources. This includes your salary, freelance earnings, rental income, investment dividends, and any other money sources. Then list all fixed expenses: rent or mortgage, utilities, insurance, subscriptions, and transportation.

Variable expenses are harder to control. These include food, entertainment, clothing, and dining out. This is where most people overspend. A useful technique is the 50-30-20 rule: allocate 50% to needs, 30% to wants, and 20% to savings and investments.

Emergency savings are crucial. You should have 3 to 6 months of expenses saved in an easily accessible account. This protects you against unexpected events like job loss or medical emergencies.

Now let's discuss debt. Not all debt is bad. Good debt helps you generate more money, like a mortgage for an appreciating property or a loan for education that increases your future earnings.

Bad debt finances consumption, like credit card debt for unnecessary purchases. This debt has high interest and creates no value. If you have credit card debt, prioritize paying it off as soon as possible.

Credit cards can be useful tools if used correctly. Pay the full balance each month to avoid interest, use reward programs, and never use more than 30% of your credit limit to maintain a good credit score.

Basic investments for beginners include index funds, ETFs, and bonds. These instruments allow you to diversify your money without being an expert. Start with small amounts and increase gradually.

Finally, remember that financial education is a continuous journey. Read books, follow reliable channels, and consider consulting with a certified financial advisor. Your financial future depends on the decisions you make today.

Start applying these basic concepts and you'll see your financial situation improve month by month. The key is consistency and discipline."
            };
        }

        /// <summary>
        /// 7. Transcripción media (2,500 palabras) - Inglés
        /// </summary>
        private static TestTranscription CreateMediumEnglishTranscription()
        {
            var content = @"Welcome investors to this in-depth analysis of stock market strategies for today's market conditions. Today we'll explore everything from basic concepts to advanced strategies that can maximize your returns while minimizing risks.

The investment world has changed dramatically over the past decade. Previously, investing was a game reserved for the wealthy and well-connected. Today, thanks to technology, anyone can start investing with just a few dollars.

Let's begin with fundamentals. What exactly is an investment? In simple terms, it's committing resources today with the expectation of obtaining greater benefits in the future. These resources can be money, time, or effort.

There are multiple asset classes where you can invest. Stocks represent partial ownership in public companies. When you buy Apple or Tesla stock, you're becoming a partial owner of that company. Bonds are loans you make to governments or corporations in exchange for regular interest payments.

Real estate has historically been one of the best long-term investments. Although they require higher initial capital, they offer appreciation, rental income, and significant tax benefits.

Commodities like gold, silver, and oil act as hedges against inflation. When financial markets become turbulent, many investors seek refuge in precious metals.

Cryptocurrencies are the newest and most volatile asset class. Bitcoin, Ethereum, and thousands of altcoins have captured the imagination of young investors. Although potentially lucrative, they're extremely risky and shouldn't represent more than 5% of your portfolio.

Diversification is the most important principle in investing. Never put all your eggs in one basket. A diversified portfolio includes multiple asset classes, sectors, and geographies. This protects your investments when a specific sector enters recession.

Compound interest is the investor's most powerful tool. Einstein supposedly called it the eighth wonder of the world. When you reinvest your gains, they in turn generate more gains, creating an exponential effect.

Dollar-cost averaging is a strategy that reduces the impact of volatility. Instead of investing a large sum at once, you invest fixed amounts regularly. When prices are low, you buy more units. When they're high, you buy less. Long term, this reduces your average cost.

Fundamental analysis examines a company's financial health. Review financial statements, revenue trends, competitive advantages, and management team quality. Warren Buffett is famous for his focus on intrinsic value.

Your time horizon determines your risk tolerance. If you're 25 years old and plan to retire at 65, you can afford to take more risk because you have time to recover from market downturns. If you retire in 5 years, you need more conservative investments.

Index funds are the preferred strategy for many experts. Instead of trying to pick individual stocks, you invest in a fund that replicates an index like the S&P 500. Historically, 90% of active managers fail to beat the market long term.

Rebalancing keeps your portfolio aligned with your objectives. Over time, some investments grow more than others, unbalancing your original allocation. Rebalancing means selling those that have risen a lot and buying more of those that have fallen, keeping your target percentages.

Tax strategies significantly affect your returns. Use tax-advantaged accounts like 401(k)s, IRAs, or local equivalents. Keep investments generating ordinary income in protected accounts, and growth stocks in regular accounts.

Growth investing focuses on companies with high growth potential. They typically have high P/E ratios and reinvest earnings in expansion. Amazon and Netflix were considered growth stocks for years.

Dividends provide passive income. Mature companies like Coca-Cola, Johnson & Johnson, and Procter & Gamble have increased dividends for decades. A dividend portfolio can generate substantial income without selling stocks.

The psychology of the investor is crucial. Fear and greed lead to irrational decisions. When the market collapses, most sell in panic. When it rises steeply, most buy in euphoria. Successful investors do the opposite.

Buy and hold beats frequent trading. Studies show investors who hold investments for decades significantly outperform active traders. Trading generates transaction costs and tax events that erode gains.

Finally, remember that successful investing requires patience, discipline, and continuous education. The market rewards those who think long term and stay calm during volatility. Start today, even with small amounts, and let time work its magic.";

            var expandedContent = ExpandContentToWordCount(content, 2500);

            return new TestTranscription
            {
                Id = "test_007",
                Title = "Advanced Stock Market Investment Strategies",
                Language = "en",
                WordCount = 2500,
                Format = TranscriptionFormat.PlainText,
                Domain = "Inversiones",
                Content = expandedContent
            };
        }

        /// <summary>
        /// 8. Transcripción larga (6,000 palabras) - Inglés
        /// </summary>
        private static TestTranscription CreateLongEnglishTranscription()
        {
            var content = GenerateLargeEnglishContent(6000);
            
            return new TestTranscription
            {
                Id = "test_008",
                Title = "Complete Real Estate Investment Guide",
                Language = "en",
                WordCount = 6000,
                Format = TranscriptionFormat.PlainText,
                Domain = "Inversiones",
                Content = content
            };
        }

        /// <summary>
        /// 9. Formato VTT - Español
        /// </summary>
        private static TestTranscription CreateVttFormatTranscription()
        {
            var vttContent = @"WEBVTT

1
00:00:00.000 --> 00:00:05.000
<v Roberto> Bienvenidos a este webinar sobre estrategias de ahorro inteligente.

2
00:00:05.000 --> 00:00:12.000
<v Roberto> Hoy vamos a explorar técnicas prácticas que pueden ayudarte
<v Roberto> a incrementar tu capacidad de ahorro sin sacrificar tu calidad de vida.

3
00:00:12.000 --> 00:00:18.000
<v Ana> Uno de los primeros pasos es automatizar tus ahorros.
<v Ana> Configura una transferencia automática el día de pago.

4
00:00:18.000 --> 00:00:25.000
<v Ana> Así te aseguras de pagarte a ti mismo primero antes de gastar.
<v Roberto> Exactamente. La regla es: paga tus deudas y ahorra primero.

5
00:00:25.000 --> 00:00:32.000
<v Roberto> Luego vive con lo que queda. No al revés.
<v Ana> Otra estrategia poderosa es el desafío de las 52 semanas.

6
00:00:32.000 --> 00:00:40.000
<v Ana> Ahorra $1 la primera semana, $2 la segunda, y así sucesivamente.
<v Ana> Al final del año tendrás $1,378 guardados.

7
00:00:40.000 --> 00:00:48.000
<v Roberto> También podemos usar apps que redondean tus compras.
<v Roberto> Compras un café por $3.50? La app redondea a $4.00 y ahorra $0.50.

8
00:00:48.000 --> 00:00:55.000
<v Ana> Esos pequeños montos se acumulan sorprendentemente rápido.
<v Roberto> El ahorro invisible es muy efectivo para quienes encuentran difícil ahorrar.

9
00:00:55.000 --> 00:01:05.000
<v Ana> Hablemos de la regla del 24 horas para compras grandes.
<v Ana> Espera un día antes de comprar algo costoso. Evita compras impulsivas.

10
00:01:05.000 --> 00:01:15.000
<v Roberto> Esto te da tiempo para evaluar si realmente lo necesitas.
<v Roberto> Muchas veces la urgencia desaparece al día siguiente.

11
00:01:15.000 --> 00:01:25.000
<v Ana> Para gastos variables como comida, usa la estrategia de envelope.
<v Ana> Retira efectivo para la semana. Cuando se acaba, se acabó.

12
00:01:25.000 --> 00:01:35.000
<v Roberto> El dinero físico es más difícil de gastar que el digital.
<v Roberto> Te hace más consciente de cada compra.

13
00:01:35.000 --> 00:01:45.000
<v Ana> Revisa tus suscripciones mensualmente. Cancela las que no uses.
<v Ana> Esos $10-$20 mensuales son $120-$240 anuales.

14
00:01:45.000 --> 00:01:55.000
<v Roberto> Negocia tus facturas. Llama a proveedores de internet, cable, seguros.
<v Roberto> Pregunta por descuentos o promociones. Funciona más de lo que crees.

15
00:01:55.000 --> 00:02:05.000
<v Ana> Compra al por mayor cuando haya ofertas. No desperdicies.
<v Ana> Organiza tu despensa para evitar que se echen a perder alimentos.

16
00:02:05.000 --> 00:02:15.000
<v Roberto> Prepárate comidas en casa. Comer fuera es caro.
<v Roberto> Un almuerzo de $10 diario son $200 mensuales.

17
00:02:15.000 --> 00:02:25.000
<v Ana> Usa listas de compras y adhiérete a ellas. Evita comprar por hambre.
<v Ana> Comprar con hambre lleva a comprar más y peor.

18
00:02:25.000 --> 00:02:35.000
<v Roberto> Aprovecha programas de recompensas y cashback.
<v Roberto> Pero solo si puedes pagar el total mensual.

19
00:02:35.000 --> 00:02:45.000
<v Ana> El interés de tarjeta de crédito anula cualquier recompensa.
<v Ana> Sé inteligente con el crédito.

20
00:02:45.000 --> 00:03:00.000
<v Roberto> Finalmente, establece metas de ahorro específicas.
<v Roberto> Quieres $5,000 para vacaciones? Divide por meses y ahorra sistemáticamente.

21
00:03:00.000 --> 00:03:10.000
<v Ana> Metas claras motivan más que ahorrar por ahorrar.
<v Ana> Visualiza lo que lograrás con ese dinero.

22
00:03:10.000 --> 00:03:20.000
<v Roberto> Gracias por unirte. Comienza hoy con una pequeña acción.
<v Roberto> El ahorro es un hábito, no un evento único.

23
00:03:20.000 --> 00:03:30.000
<v Ana> Cada pequeño ahorro te acerca a la libertad financiera.
<v Ana> Nos vemos en el próximo webinar.";

            return new TestTranscription
            {
                Id = "test_009",
                Title = "Estrategias Prácticas de Ahorro (WebVTT)",
                Language = "es",
                WordCount = 800,
                Format = TranscriptionFormat.VTT,
                Domain = "Finanzas",
                Content = vttContent
            };
        }

        /// <summary>
        /// 10. Formato SRT - Inglés
        /// </summary>
        private static TestTranscription CreateSrtFormatTranscription()
        {
            var srtContent = @"1
00:00:00,000 --> 00:00:08,000
Welcome to this masterclass on building passive income streams.
Today we'll explore multiple strategies to generate money while you sleep.

2
00:00:08,000 --> 00:00:16,000
Passive income is the holy grail of personal finance.
It means earning money with minimal ongoing effort.

3
00:00:16,000 --> 00:00:25,000
Dividend investing is one of the most reliable methods.
Companies like Coca-Cola and Johnson & Johnson
have increased dividends for over 50 consecutive years.

4
00:00:25,000 --> 00:00:35,000
A portfolio of $100,000 in dividend stocks
yielding 4% generates $4,000 annually in passive income.
That's $333 monthly without selling any shares.

5
00:00:35,000 --> 00:00:45,000
Rental properties offer both cash flow and appreciation.
A well-located property can generate positive monthly cash flow
while increasing in value over time.

6
00:00:45,000 --> 00:00:55,000
However, real estate requires more upfront capital and management.
Consider REITs if you want real estate exposure without the headaches.

7
00:00:55,000 --> 00:01:05,000
Creating digital products is highly scalable.
Online courses, ebooks, and templates can be sold infinitely
without additional production costs.

8
00:01:05,000 --> 00:01:15,000
A $99 course selling 100 copies generates $9,900.
Create it once, sell it forever.

9
00:01:15,000 --> 00:01:25,000
Affiliate marketing earns commissions promoting other companies' products.
Bloggers and YouTubers make thousands monthly recommending tools they use.

10
00:01:25,000 --> 00:01:35,000
The key is promoting products you genuinely believe in.
Your reputation is worth more than any commission.

11
00:01:35,000 --> 00:01:45,000
Peer-to-peer lending platforms allow you to lend money to others
and earn interest. Returns range from 5% to 12% annually.

12
00:01:45,000 --> 00:01:55,000
However, there's default risk. Diversify across hundreds of loans
to minimize impact of any single default.

13
00:01:55,000 --> 00:02:05,000
Creating a YouTube channel or blog can generate ad revenue.
It requires upfront work but can pay dividends for years.

14
00:02:05,000 --> 00:02:15,000
Some YouTubers earn six figures from videos created years ago.
The content continues generating views and income passively.

15
00:02:15,000 --> 00:02:25,000
Royalties from intellectual property are pure passive income.
Books, music, patents, and software licenses generate ongoing payments.

16
00:02:25,000 --> 00:02:35,000
A bestselling book can generate royalties for decades.
One successful book can fund your entire retirement.

17
00:02:35,000 --> 00:02:45,000
Building passive income requires upfront investment.
Either money, time, or both. There's no true get-rich-quick scheme.

18
00:02:45,000 --> 00:02:55,000
Start with one stream. Master it. Then add another.
Diversification applies to income sources too.

19
00:02:55,000 --> 00:03:05,000
Your goal should be building multiple income streams
that collectively exceed your living expenses.
That's financial independence.

20
00:03:05,000 --> 00:03:15,000
Thanks for watching. Choose one strategy that resonates with you
and take action this week. Your future self will thank you.";

            return new TestTranscription
            {
                Id = "test_010",
                Title = "Building Passive Income Streams (SRT)",
                Language = "en",
                WordCount = 650,
                Format = TranscriptionFormat.SRT,
                Domain = "Finanzas",
                Content = srtContent
            };
        }

        // ==================== Helper Methods ====================

        private static string ExpandContentToWordCount(string baseContent, int targetWordCount)
        {
            var words = baseContent.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            var currentWordCount = words.Length;
            
            if (currentWordCount >= targetWordCount)
                return baseContent;

            var sb = new System.Text.StringBuilder(baseContent);
            
            while (currentWordCount < targetWordCount)
            {
                sb.AppendLine();
                sb.AppendLine();
                sb.AppendLine(@"[Contenido adicional para alcanzar el conteo de palabras objetivo]

Este es contenido de expansión que agrega profundidad y detalle adicional al tema.
Incluye información complementaria, ejemplos extendidos, y análisis más profundo.

Los detalles adicionales ayudan a crear transcripciones más completas y realistas.
Esto permite pruebas más exhaustivas del sistema de procesamiento de transcripciones.

El sistema debe ser capaz de manejar contenido extenso sin degradación de rendimiento.
Cada palabra adicional prueba la capacidad del motor de procesamiento de texto.");
                
                currentWordCount = sb.ToString().Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
            }
            
            return sb.ToString();
        }

        private static string GenerateLargeSpanishContent(int wordCount)
        {
            var topics = new[]
            {
                "Análisis fundamental de estados financieros",
                "Evaluación de métricas empresariales clave",
                "Proyecciones financieras y valoración",
                "Gestión de riesgos financieros corporativos",
                "Estrategias de financiamiento óptimo",
                "Planificación fiscal empresarial",
                "Fusiones y adquisiciones",
                "Restructuración financiera",
                "Relaciones con inversionistas",
                "Cumplimiento regulatorio financiero"
            };

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Curso completo de finanzas corporativas - {wordCount} palabras de contenido profesional");
            sb.AppendLine();

            foreach (var topic in topics)
            {
                sb.AppendLine($"=== {topic} ===");
                sb.AppendLine();
                
                // Generate substantial content for each topic
                for (int i = 0; i < 3; i++)
                {
                    sb.AppendLine($"Sección {i + 1}: Aspectos fundamentales de {topic.ToLower()}.");
                    sb.AppendLine();
                    sb.AppendLine(@"En el ámbito financiero moderno, comprender los principios fundamentales es esencial
para la toma de decisiones estratégicas. Las empresas exitosas desarrollan capacidades
analíticas robustas que permiten navegar en mercados complejos y volátiles.

Los profesionales financieros deben dominar herramientas cuantitativas y cualitativas.
El análisis financiero requiere precisión matemática y juicio empresarial agudo.
Combinar estos elementos distingue a los analistas excepcionales de los promedio.

Las metodologías han evolucionado significativamente en la última década.
La integración de inteligencia artificial transforma cómo analizamos datos financieros.
Sin embargo, los principios fundamentales permanecen relevantes y aplicables.

La ética profesional guía todas las decisiones financieras responsables.
La transparencia y honestidad construyen confianza con stakeholders clave.
Esta confianza es el activo más valioso de cualquier organización financiera.");
                    sb.AppendLine();
                }
            }

            // Ensure we hit the word count
            var currentCount = sb.ToString().Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
            while (currentCount < wordCount)
            {
                sb.AppendLine(@"[Material adicional de expansión para alcanzar el conteo exacto de palabras requerido.
Este contenido adicional mantiene la coherencia temática mientras proporciona volumen
suficiente para pruebas exhaustivas de procesamiento de grandes transcripciones.]");
                currentCount = sb.ToString().Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
            }

            return sb.ToString();
        }

        private static string GenerateLargeEnglishContent(int wordCount)
        {
            var topics = new[]
            {
                "Real Estate Market Analysis",
                "Property Valuation Methods",
                "Financing Strategies",
                "Cash Flow Optimization",
                "Tax Benefits and Strategies",
                "Property Management Essentials",
                "Market Timing and Cycles",
                "Risk Management",
                "Portfolio Diversification",
                "Exit Strategies"
            };

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Complete Real Estate Investment Guide - {wordCount} words of professional content");
            sb.AppendLine();

            foreach (var topic in topics)
            {
                sb.AppendLine($"=== {topic} ===");
                sb.AppendLine();
                
                for (int i = 0; i < 3; i++)
                {
                    sb.AppendLine($"Section {i + 1}: Core principles of {topic.ToLower()}.");
                    sb.AppendLine();
                    sb.AppendLine(@"In modern real estate investing, understanding fundamental principles is essential
for strategic decision-making. Successful investors develop robust analytical capabilities
that enable navigation of complex and volatile markets.

Real estate professionals must master quantitative and qualitative tools.
Property analysis requires mathematical precision and sharp business judgment.
Combining these elements distinguishes exceptional analysts from average ones.

Methodologies have evolved significantly over the past decade.
The integration of artificial intelligence transforms how we analyze real estate data.
However, fundamental principles remain relevant and applicable.

Professional ethics guide all responsible real estate decisions.
Transparency and honesty build trust with key stakeholders.
This trust is the most valuable asset of any real estate organization.");
                    sb.AppendLine();
                }
            }

            var currentCount = sb.ToString().Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
            while (currentCount < wordCount)
            {
                sb.AppendLine(@"[Additional expansion material to reach exact word count required.
This additional content maintains thematic coherence while providing sufficient volume
for comprehensive testing of large transcription processing.]");
                currentCount = sb.ToString().Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// Modelo de transcripción de prueba
    /// </summary>
    public class TestTranscription
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Language { get; set; } = "es";
        public int WordCount { get; set; }
        public TranscriptionFormat Format { get; set; }
        public string Domain { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>
    /// Formatos de transcripción soportados
    /// </summary>
    public enum TranscriptionFormat
    {
        PlainText,
        VTT,
        SRT
    }
}
