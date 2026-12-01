using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Linq;

namespace FinanzasPersonal.Services
{
    /// <summary>
    /// Servicio para obtener transcripciones de YouTube automáticamente
    /// usando yt-dlp (requiere instalación previa)
    /// </summary>
    public class YouTubeAutoFetchService
    {
        private readonly string _tempFolder;
        private const int TimeoutSeconds = 120;

        public YouTubeAutoFetchService()
        {
            _tempFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FinanzasPersonal",
                "temp"
            );
            Directory.CreateDirectory(_tempFolder);
        }

        // =============================================
        // PUBLIC API
        // =============================================

        public async Task<FetchResult> FetchTranscriptAsync(string videoUrl)
        {
            try
            {
                // 1. Validar URL
                if (!IsValidYouTubeUrl(videoUrl))
                {
                    return new FetchResult
                    {
                        Success = false,
                        Error = "URL de YouTube inválida"
                    };
                }

                // 2. Extraer video ID
                var videoId = ExtractVideoId(videoUrl);
                if (string.IsNullOrEmpty(videoId))
                {
                    return new FetchResult
                    {
                        Success = false,
                        Error = "No se pudo extraer el ID del video"
                    };
                }

                // 3. Verificar si yt-dlp está instalado
                if (!await IsYtDlpInstalledAsync())
                {
                    return new FetchResult
                    {
                        Success = false,
                        Error = "yt-dlp no está instalado",
                        RequiresInstallation = true,
                        InstallInstructions = GetInstallInstructions()
                    };
                }

                // 4. Intentar obtener subtítulos automáticos
                var transcript = await DownloadSubtitlesAsync(videoId, videoUrl);

                if (string.IsNullOrEmpty(transcript))
                {
                    return new FetchResult
                    {
                        Success = false,
                        Error = "No se encontraron subtítulos para este video.\n\n" +
                               "El video puede:\n" +
                               "• No tener subtítulos disponibles\n" +
                               "• Estar en un idioma sin soporte\n" +
                               "• Tener subtítulos deshabilitados\n\n" +
                               "Intenta copiar la transcripción manualmente desde YouTube.",
                        FallbackToManual = true
                    };
                }

                // 5. Limpiar y formatear
                transcript = CleanTranscript(transcript);

                return new FetchResult
                {
                    Success = true,
                    VideoId = videoId,
                    Transcript = transcript,
                    Title = await GetVideoTitleAsync(videoId, videoUrl)
                };
            }
            catch (Exception ex)
            {
                return new FetchResult
                {
                    Success = false,
                    Error = $"Error inesperado: {ex.Message}"
                };
            }
        }

        // =============================================
        // YT-DLP INTEGRATION
        // =============================================

        private async Task<bool> IsYtDlpInstalledAsync()
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "yt-dlp",
                        Arguments = "--version",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                await process.WaitForExitAsync();
                return process.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private async Task<string> DownloadSubtitlesAsync(string videoId, string videoUrl)
        {
            var outputPath = Path.Combine(_tempFolder, $"{videoId}.%(ext)s");
            
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "yt-dlp",
                    Arguments = $"--write-auto-subs --sub-lang es,en --skip-download --output \"{outputPath}\" {videoUrl}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                }
            };

            var output = new StringBuilder();
            var error = new StringBuilder();

            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null) output.AppendLine(e.Data);
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null) error.AppendLine(e.Data);
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            var timeoutTask = Task.Delay(TimeoutSeconds * 1000);
            var processTask = process.WaitForExitAsync();

            var completedTask = await Task.WhenAny(processTask, timeoutTask);

            if (completedTask == timeoutTask)
            {
                process.Kill();
                throw new TimeoutException("La descarga de subtítulos tardó demasiado tiempo");
            }

            // Buscar archivo de subtítulos generado
            var subtitleFiles = Directory.GetFiles(_tempFolder, $"{videoId}.*");
            var subtitleFile = subtitleFiles.FirstOrDefault(f => 
                f.EndsWith(".vtt") || 
                f.EndsWith(".srt") || 
                f.EndsWith(".es.vtt") || 
                f.EndsWith(".en.vtt"));

            if (subtitleFile == null)
                return null;

            var content = await File.ReadAllTextAsync(subtitleFile, Encoding.UTF8);
            
            // Limpiar archivo temporal
            File.Delete(subtitleFile);

            return content;
        }

        private async Task<string> GetVideoTitleAsync(string videoId, string videoUrl)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "yt-dlp",
                        Arguments = $"--get-title {videoUrl}",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                var title = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();

                return title.Trim();
            }
            catch
            {
                return $"Video_{videoId}";
            }
        }

        // =============================================
        // TEXT PROCESSING
        // =============================================

        private string CleanTranscript(string rawSubtitles)
        {
            if (string.IsNullOrEmpty(rawSubtitles))
                return string.Empty;

            var text = rawSubtitles;

            // Eliminar timestamps de VTT/SRT
            text = Regex.Replace(text, @"\d{2}:\d{2}:\d{2}[.,]\d{3}\s*-->\s*\d{2}:\d{2}:\d{2}[.,]\d{3}", "");
            text = Regex.Replace(text, @"^\d+\s*$", "", RegexOptions.Multiline);
            
            // Eliminar etiquetas HTML/XML
            text = Regex.Replace(text, @"<[^>]+>", "");
            
            // Eliminar líneas de metadata
            text = Regex.Replace(text, @"^WEBVTT.*$", "", RegexOptions.Multiline);
            text = Regex.Replace(text, @"^Kind:.*$", "", RegexOptions.Multiline);
            text = Regex.Replace(text, @"^Language:.*$", "", RegexOptions.Multiline);
            
            // Eliminar líneas vacías múltiples
            text = Regex.Replace(text, @"\n\s*\n\s*\n", "\n\n");
            
            // Eliminar espacios múltiples
            text = Regex.Replace(text, @"\s{2,}", " ");

            return text.Trim();
        }

        // =============================================
        // VALIDATION & UTILITIES
        // =============================================

        private bool IsValidYouTubeUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            var patterns = new[]
            {
                @"^https?://(www\.)?youtube\.com/watch\?v=[\w-]{11}",
                @"^https?://(www\.)?youtu\.be/[\w-]{11}",
                @"^https?://(www\.)?youtube\.com/embed/[\w-]{11}"
            };

            return patterns.Any(pattern => Regex.IsMatch(url, pattern));
        }

        private string ExtractVideoId(string url)
        {
            var patterns = new[]
            {
                @"(?:youtube\.com\/watch\?v=|youtu\.be\/)([a-zA-Z0-9_-]{11})",
                @"youtube\.com\/embed\/([a-zA-Z0-9_-]{11})"
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(url, pattern);
                if (match.Success)
                    return match.Groups[1].Value;
            }

            return null;
        }

        private string GetInstallInstructions()
        {
            return @"
📥 INSTALACIÓN DE YT-DLP

yt-dlp no está instalado en tu sistema. Para habilitar la descarga automática:

OPCIÓN 1 - Instalador Windows:
1. Descarga desde: https://github.com/yt-dlp/yt-dlp/releases/latest
2. Busca 'yt-dlp.exe' en Assets
3. Descarga y coloca en C:\Windows\System32\
4. Reinicia esta aplicación

OPCIÓN 2 - Python pip:
1. Instala Python desde python.org
2. Abre PowerShell como administrador
3. Ejecuta: pip install yt-dlp
4. Reinicia esta aplicación

OPCIÓN 3 - Chocolatey:
1. Instala Chocolatey (chocolatey.org)
2. Ejecuta: choco install yt-dlp
3. Reinicia esta aplicación

Alternativamente, puedes copiar las transcripciones manualmente desde YouTube.
";
        }

        // =============================================
        // FALLBACK: MANUAL INSTRUCTIONS
        // =============================================

        public string GetManualInstructions(string videoUrl)
        {
            return $@"
📋 INSTRUCCIONES PARA COPIAR TRANSCRIPCIÓN MANUALMENTE

1. Abre el video en YouTube: {videoUrl}

2. Haz clic en los 3 puntos (⋮) debajo del video

3. Selecciona 'Mostrar transcripción'

4. Se abrirá un panel lateral con el texto

5. Selecciona todo el texto (Ctrl+A)

6. Copia el texto (Ctrl+C)

7. Pega aquí en el cuadro de texto

8. Haz clic en 'Process with SynthLearn'

Nota: La transcripción puede incluir timestamps que serán limpiados automáticamente.
";
        }
    }

    // =============================================
    // RESULT MODEL
    // =============================================

    /// <summary>
    /// Resultado de la operación de obtención de transcripción.
    /// </summary>
    public class FetchResult
    {
        /// <summary>
        /// Indica si la operación fue exitosa.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Identificador único del video de YouTube extraído de la URL.
        /// </summary>
        public string VideoId { get; set; } = string.Empty;

        /// <summary>
        /// Título del video obtenido de YouTube.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Texto completo de la transcripción del video.
        /// </summary>
        public string Transcript { get; set; } = string.Empty;

        /// <summary>
        /// Mensaje de error en caso de que Success sea false.
        /// </summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>
        /// Indica si se requiere instalación de yt-dlp.
        /// </summary>
        public bool RequiresInstallation { get; set; }

        /// <summary>
        /// Instrucciones de instalación de yt-dlp.
        /// </summary>
        public string InstallInstructions { get; set; } = string.Empty;

        /// <summary>
        /// Indica si se puede usar el modo manual como fallback.
        /// </summary>
        public bool FallbackToManual { get; set; }
    }
}