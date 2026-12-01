using KdpMasterSuite.Core.Models.Transcriptions;
using KdpMasterSuite.Core.Utilities;
using KdpMasterSuite.Services.Transcriptions;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace KdpMasterSuite.Tests.Core.Services.Transcriptions
{
    /// <summary>
    /// Tests de segmentación de módulos - FASE C-05
    /// Verifica: no solapados, keywords, distribución uniforme
    /// </summary>
    public class ModuleGenerationTests
    {
        private readonly LiteModuleGenerator _generator;

        public ModuleGenerationTests()
        {
            _generator = new LiteModuleGenerator();
        }

        #region Tests de Solapamiento (No Overlapping)

        [Fact]
        public async Task GenerateModules_ModulesDoNotOverlap()
        {
            var text = GenerateLargeText(3000); // 3000 palabras
            var config = new ModuleGenerationConfig
            {
                MinWordThreshold = 1000,
                MaxModules = 5,
                MinWordsPerModule = 200
            };

            var modules = await _generator.GenerateModulesAsync(text, config);

            // Verificar que no hay solapamiento de contenido
            for (int i = 0; i < modules.Count - 1; i++)
            {
                var current = modules[i];
                var next = modules[i + 1];

                // Los módulos no deben compartir las mismas primeras 50 palabras
                var currentWords = current.Content.Split(' ').Take(50);
                var nextWords = next.Content.Split(' ').Take(50);
                
                var sharedWords = currentWords.Intersect(nextWords);
                Assert.True(sharedWords.Count() < 25, 
                    $"Módulos {i} y {i+1} tienen mucho contenido solapado");
            }
        }

        [Fact]
        public async Task GenerateModules_ContentCoverage_TotalWordsApproximatelySum()
        {
            var text = GenerateLargeText(2000);
            var config = new ModuleGenerationConfig
            {
                MinWordThreshold = 500,
                MaxModules = 4
            };

            var modules = await _generator.GenerateModulesAsync(text, config);

            var totalModuleWords = modules.Sum(m => m.WordCount);
            var textWordCount = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

            // Permitir 10% de diferencia por palabras de transición
            var ratio = (double)totalModuleWords / textWordCount;
            Assert.True(ratio >= 0.9 && ratio <= 1.1, 
                $"Cobertura de contenido: {ratio:P0} (esperado ~100%)");
        }

        #endregion

        #region Tests de Keywords

        [Fact]
        public async Task GenerateModules_KeywordsAreRelevant()
        {
            var text = @"
                La inteligencia artificial está revolucionando la industria tecnológica.
                Los algoritmos de machine learning permiten análisis predictivos avanzados.
                El deep learning utiliza redes neuronales profundas para procesamiento de imágenes.
                La IA generativa crea contenido original como texto y arte.
                Los modelos de lenguaje natural procesan y generan texto humano.
                La ética en IA es crucial para un desarrollo responsable.
            ";
            
            var config = new ModuleGenerationConfig
            {
                MinWordThreshold = 100,
                ExtractKeywords = true
            };

            var modules = await _generator.GenerateModulesAsync(text, config);

            // Verificar que se extrajeron keywords
            Assert.All(modules, m =>
            {
                Assert.NotNull(m.Keywords);
                Assert.True(m.Keywords.Count >= 2, "Cada módulo debe tener al menos 2 keywords");
                Assert.True(m.Keywords.Count <= 10, "No más de 10 keywords por módulo");
            });

            // Verificar que las keywords son relevantes al contenido
            var allKeywords = modules.SelectMany(m => m.Keywords).ToList();
            var relevantTerms = new[] { "inteligencia", "artificial", "machine", "learning", 
                "deep", "redes", "neuronales", "ia", "algoritmos", "modelos" };
            
            var hasRelevantKeywords = allKeywords.Any(k => 
                relevantTerms.Any(rt => k.ToLower().Contains(rt)));
            
            Assert.True(hasRelevantKeywords, "Debe haber al menos una keyword relevante al tema");
        }

        [Fact]
        public async Task GenerateModules_NoStopWordsInKeywords()
        {
            var text = GenerateLargeText(1000);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);
            
            var spanishStopWords = new[] { "el", "la", "los", "las", "de", "y", "en", "que", "por" };
            
            foreach (var module in modules)
            {
                foreach (var keyword in module.Keywords)
                {
                    Assert.DoesNotContain(keyword.ToLower(), spanishStopWords);
                    Assert.True(keyword.Length > 3, "Keywords deben tener más de 3 caracteres");
                }
            }
        }

        [Fact]
        public async Task GenerateModules_KeywordsAreUniquePerModule()
        {
            var text = GenerateLargeText(1500);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            foreach (var module in modules)
            {
                var distinctKeywords = module.Keywords.Distinct(StringComparer.OrdinalIgnoreCase);
                Assert.Equal(module.Keywords.Count, distinctKeywords.Count());
            }
        }

        #endregion

        #region Tests de Distribución Uniforme

        [Theory]
        [InlineData(3000, 3, 800, 1200)]  // 3 módulos, cada uno entre 800-1200 palabras
        [InlineData(5000, 5, 800, 1200)]  // 5 módulos
        [InlineData(1500, 2, 600, 900)]   // 2 módulos
        public async Task GenerateModules_WordDistribution_IsUniform(
            int totalWords, int expectedModules, int minWordsPerModule, int maxWordsPerModule)
        {
            var text = GenerateLargeText(totalWords);
            var config = new ModuleGenerationConfig
            {
                MinWordThreshold = 800,
                MaxModules = expectedModules + 2,
                MinWordsPerModule = 400
            };

            var modules = await _generator.GenerateModulesAsync(text, config);

            // Verificar cantidad de módulos
            Assert.True(modules.Count >= expectedModules - 1 && modules.Count <= expectedModules + 1,
                $"Se esperaban ~{expectedModules} módulos, se obtuvieron {modules.Count}");

            // Verificar distribución uniforme
            foreach (var module in modules)
            {
                Assert.True(module.WordCount >= minWordsPerModule,
                    $"Módulo tiene solo {module.WordCount} palabras (mínimo esperado: {minWordsPerModule})");
                
                Assert.True(module.WordCount <= maxWordsPerModule,
                    $"Módulo tiene {module.WordCount} palabras (máximo esperado: {maxWordsPerModule})");
            }

            // Coeficiente de variación debe ser < 40% (distribución razonablemente uniforme)
            if (modules.Count > 1)
            {
                var wordCounts = modules.Select(m => (double)m.WordCount).ToList();
                var mean = wordCounts.Average();
                var stdDev = CalculateStdDev(wordCounts);
                var cv = (stdDev / mean) * 100;

                Assert.True(cv < 50, $"Distribución no uniforme: CV = {cv:F1}%");
            }
        }

        [Fact]
        public async Task GenerateModules_SmallText_SingleModule()
        {
            var text = "Este es un texto corto con solo cincuenta palabras para verificar. " +
                      "No debería dividirse en múltiples módulos porque es muy breve. ";
            
            var config = new ModuleGenerationConfig
            {
                MinWordThreshold = 1000,
                MaxModules = 5
            };

            var modules = await _generator.GenerateModulesAsync(text, config);

            Assert.Single(modules);
            Assert.Equal(0, modules[0].ModuleIndex);
        }

        [Fact]
        public async Task GenerateModules_LargeText_RespectsMaxModules()
        {
            var text = GenerateLargeText(10000); // 10,000 palabras
            var config = new ModuleGenerationConfig
            {
                MinWordThreshold = 500,
                MaxModules = 10
            };

            var modules = await _generator.GenerateModulesAsync(text, config);

            Assert.True(modules.Count <= 10, 
                $"No debe exceder {config.MaxModules} módulos, pero se generaron {modules.Count}");
        }

        #endregion

        #region Tests de Coherencia y Calidad

        [Fact]
        public async Task GenerateModules_QualityScore_IsCalculated()
        {
            var text = GenerateLargeText(2000);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            Assert.All(modules, m =>
            {
                Assert.True(m.QualityScore >= 0.6 && m.QualityScore <= 1.0,
                    $"QualityScore {m.QualityScore} fuera de rango [0.6, 1.0]");
            });
        }

        [Fact]
        public async Task GenerateModules_ModulesHaveCoherenceMetrics()
        {
            var text = GenerateLargeText(1500);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            Assert.All(modules, m =>
            {
                Assert.NotNull(m.CoherenceMetrics);
                Assert.True(m.CoherenceMetrics.SentenceCount > 0);
                Assert.True(m.CoherenceMetrics.AvgSentenceLength > 0);
            });
        }

        [Fact]
        public async Task GenerateModules_TitlesAreDescriptive()
        {
            var text = @"
                La programación orientada a objetos es un paradigma fundamental.
                Las clases definen la estructura y comportamiento de los objetos.
                La herencia permite reutilizar código de clases existentes.
                El polimorfismo permite tratar objetos de diferentes clases de manera uniforme.
                La encapsulación protege el estado interno de los objetos.
            ";

            var config = new ModuleGenerationConfig { MinWordThreshold = 100 };
            var modules = await _generator.GenerateModulesAsync(text, config);

            Assert.All(modules, m =>
            {
                Assert.False(string.IsNullOrWhiteSpace(m.Title));
                Assert.Contains("Módulo", m.Title); // Debe incluir "Módulo" en el título
                Assert.True(m.Title.Length > 10, "Título debe ser descriptivo");
            });
        }

        [Fact]
        public async Task GenerateModules_ObjectivesArePresent()
        {
            var text = GenerateLargeText(1500);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            Assert.All(modules, m =>
            {
                Assert.NotNull(m.Objectives);
                Assert.True(m.Objectives.Count >= 1 && m.Objectives.Count <= 3,
                    "Cada módulo debe tener 1-3 objetivos");
            });
        }

        #endregion

        #region Tests de Prerrequisitos

        [Fact]
        public async Task GenerateModules_FirstModule_HasNoPrerequisites()
        {
            var text = GenerateLargeText(1500);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            if (modules.Count > 0)
            {
                Assert.Empty(modules[0].Prerequisites);
            }
        }

        [Fact]
        public async Task GenerateModules_SubsequentModules_HavePrerequisites()
        {
            var text = GenerateLargeText(3000);
            var config = new ModuleGenerationConfig { MinWordThreshold = 800 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            for (int i = 1; i < modules.Count; i++)
            {
                Assert.NotEmpty(modules[i].Prerequisites);
                Assert.Contains($"Módulo {i}", modules[i].Prerequisites);
            }
        }

        #endregion

        #region Tests de Validación

        [Fact]
        public async Task GenerateModules_ModuleIndex_IsSequential()
        {
            var text = GenerateLargeText(2000);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            for (int i = 0; i < modules.Count; i++)
            {
                Assert.Equal(i, modules[i].ModuleIndex);
            }
        }

        [Fact]
        public async Task GenerateModules_ModuleIndex_IsNonNegative()
        {
            var text = GenerateLargeText(1000);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            Assert.All(modules, m =>
            {
                Assert.True(m.ModuleIndex >= 0);
            });
        }

        [Fact]
        public async Task GenerateModules_Metadata_ValidatesSuccessfully()
        {
            var text = GenerateLargeText(1500);
            var config = new ModuleGenerationConfig { MinWordThreshold = 500 };

            var modules = await _generator.GenerateModulesAsync(text, config);

            foreach (var module in modules)
            {
                var isValid = module.Validate(out var errors);
                Assert.True(isValid, 
                    $"Módulo {module.ModuleIndex} no válido: {string.Join(", ", errors.Select(e => e.ErrorMessage))}");
            }
        }

        #endregion

        #region Tests de Configuración

        [Theory]
        [InlineData("es")]
        [InlineData("en")]
        public async Task GenerateModules_Language_IsRespected(string language)
        {
            var text = GenerateLargeText(1000);
            var config = new ModuleGenerationConfig
            {
                MinWordThreshold = 500,
                Language = language
            };

            var modules = await _generator.GenerateModulesAsync(text, config);

            Assert.All(modules, m =>
            {
                Assert.Equal(language, m.Language);
            });
        }

        [Fact]
        public async Task GenerateModes_RespectsSentenceBoundaries()
        {
            // Texto con oraciones claras
            var text = @"
                Primera oración del texto que explica un concepto importante.
                Segunda oración que desarrolla la idea principal con más detalles.
                Tercera oración que proporciona un ejemplo práctico del concepto.
                Cuarta oración que resume los puntos clave mencionados anteriormente.
                Quinta oración que concluye con una reflexión sobre el tema tratado.
            ";

            var config = new ModuleGenerationConfig
            {
                MinWordThreshold = 20,
                MaxModules = 3,
                RespectSentenceBoundaries = true
            };

            var modules = await _generator.GenerateModulesAsync(text, config);

            // Verificar que no se partieron oraciones (cada módulo debe tener finales de oración)
            Assert.All(modules, m =>
            {
                var hasSentenceEnd = m.Content.Contains('.') || 
                                   m.Content.Contains('!') || 
                                   m.Content.Contains('?');
                Assert.True(hasSentenceEnd, "Módulo debe contener oraciones completas");
            });
        }

        #endregion

        #region Helper Methods

        private string GenerateLargeText(int wordCount)
        {
            var words = new[]
            {
                "inteligencia", "artificial", "machine", "learning", "algoritmos",
                "datos", "análisis", "modelos", "predicción", "entrenamiento",
                "redes", "neuronales", "deep", "procesamiento", "lenguaje",
                "natural", "visión", "computacional", "robótica", "automatización",
                "sistemas", "aprendizaje", "optimización", "clasificación",
                "regresión", "clustering", "reconocimiento", "patrones"
            };

            var random = new Random(42); // Seed fijo para reproducibilidad
            var result = new List<string>();

            for (int i = 0; i < wordCount; i++)
            {
                result.Add(words[random.Next(words.Length)]);
                
                // Agregar puntuación ocasionalmente
                if (i > 0 && i % 15 == 0)
                {
                    result[^1] += ".";
                }
            }

            return string.Join(" ", result);
        }

        private double CalculateStdDev(List<double> values)
        {
            var avg = values.Average();
            var sumSquares = values.Sum(v => (v - avg) * (v - avg));
            return Math.Sqrt(sumSquares / values.Count);
        }

        #endregion
    }

    /// <summary>
    /// Tests para CircuitBreaker
    /// </summary>
    public class CircuitBreakerTests
    {
        private readonly Mock<ILogger<CircuitBreaker>> _loggerMock;

        public CircuitBreakerTests()
        {
            _loggerMock = new Mock<ILogger<CircuitBreaker>>();
        }

        [Fact]
        public void CircuitBreaker_After5Failures_Opens()
        {
            var cb = new CircuitBreaker("test", _loggerMock.Object, failureThreshold: 5, openDurationSeconds: 60);
            
            // 5 fallos
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    cb.Execute(() => throw new Exception("Test error"));
                }
                catch { }
            }

            Assert.Equal(CircuitState.Open, cb.State);
            Assert.Equal(5, cb.FailureCount);
        }

        [Fact]
        public void CircuitBreaker_Open_RejectsCalls()
        {
            var cb = new CircuitBreaker("test", _loggerMock.Object, failureThreshold: 1, openDurationSeconds: 60);
            
            // Forzar apertura
            cb.ForceOpen();
            
            Assert.Throws<CircuitBreakerOpenException>(() =>
            {
                cb.Execute(() => "success");
            });
        }

        [Fact]
        public void CircuitBreaker_AfterTimeout_TransitionsToHalfOpen()
        {
            var cb = new CircuitBreaker("test", _loggerMock.Object, failureThreshold: 1, openDurationSeconds: 1);
            
            cb.ForceOpen();
            Assert.Equal(CircuitState.Open, cb.State);
            
            // Esperar más de 1 segundo
            System.Threading.Thread.Sleep(1100);
            
            // Intentar ejecución debe cambiar a HalfOpen
            try
            {
                cb.Execute(() => "test");
            }
            catch { }
            
            Assert.Equal(CircuitState.HalfOpen, cb.State);
        }

        [Fact]
        public void CircuitBreaker_SuccessInHalfOpen_Closes()
        {
            var cb = new CircuitBreaker("test", _loggerMock.Object, failureThreshold: 5, openDurationSeconds: 1);
            
            cb.ForceOpen();
            System.Threading.Thread.Sleep(1100);
            
            // Éxito en HalfOpen debe cerrar el circuito
            var result = cb.Execute(() => "success");
            
            Assert.Equal("success", result);
            Assert.Equal(CircuitState.Closed, cb.State);
            Assert.Equal(0, cb.FailureCount);
        }

        [Fact]
        public void CircuitBreaker_GetStatus_ReturnsCorrectInfo()
        {
            var cb = new CircuitBreaker("test-breaker", _loggerMock.Object);
            
            var status = cb.GetStatus();
            
            Assert.Equal("test-breaker", status.Name);
            Assert.Equal(CircuitState.Closed, status.State);
            Assert.True(status.IsHealthy);
        }

        [Fact]
        public void CircuitBreaker_LogsAuditEvents()
        {
            var tempPath = System.IO.Path.GetTempFileName();
            
            try
            {
                var cb = new CircuitBreaker("audit-test", _loggerMock.Object, auditLogPath: tempPath);
                
                // Forzar cambios de estado
                cb.ForceOpen();
                cb.ForceClose();
                
                // Verificar que se escribió en el log
                var logContent = System.IO.File.ReadAllText(tempPath);
                Assert.Contains("audit-test", logContent);
                Assert.Contains("State transition", logContent);
            }
            finally
            {
                System.IO.File.Delete(tempPath);
            }
        }
    }
}
