using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class YouTubeAutoTranscriptService
    {
        private readonly string _scriptsPath;
        private readonly string _tempPath;

        public YouTubeAutoTranscriptService()
        {
            _scriptsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Scripts");
            _tempPath = Path.Combine(Path.GetTempPath(), "FinanzasPersonal_YT");
            
            if (!Directory.Exists(_scriptsPath)) Directory.CreateDirectory(_scriptsPath);
            if (!Directory.Exists(_tempPath)) Directory.CreateDirectory(_tempPath);
        }

        public async Task<TranscriptionResult> GetTranscriptAsync(string videoUrl)
        {
            // 1. Validar URL
            var videoId = ExtractVideoId(videoUrl);
            if (string.IsNullOrEmpty(videoId))
            {
                return new TranscriptionResult { Success = false, Error = "URL de YouTube inválida." };
            }

            // 2. Verificar dependencias (yt-dlp)
            if (!IsYtDlpAvailable())
            {
                return new TranscriptionResult 
                { 
                    Success = false, 
                    Error = "yt-dlp no encontrado. Por favor instálalo o usa el modo manual.",
                    VideoId = videoId
                };
            }

            try
            {
                // 3. Ejecutar script de extracción
                var scriptPath = Path.Combine(_scriptsPath, "FetchYouTubeTranscript.ps1");
                if (!File.Exists(scriptPath))
                {
                    // Crear script si no existe (auto-reparación)
                    await CreateScriptAsync(scriptPath);
                }

                var result = await RunPowerShellScriptAsync(scriptPath, videoUrl, _tempPath);
                
                if (result.Success)
                {
                    return new TranscriptionResult
                    {
                        Success = true,
                        VideoId = videoId,
                        Title = result.Title,
                        Transcript = result.Transcript
                    };
                }
                else
                {
                    return new TranscriptionResult { Success = false, Error = result.Error, VideoId = videoId };
                }
            }
            catch (Exception ex)
            {
                return new TranscriptionResult { Success = false, Error = $"Error interno: {ex.Message}", VideoId = videoId };
            }
        }

        private string ExtractVideoId(string url)
        {
            var match = Regex.Match(url, @"(?:youtube\.com\/watch\?v=|youtu\.be\/)([a-zA-Z0-9_-]{11})");
            return match.Success ? match.Groups[1].Value : string.Empty;
        }

        private bool IsYtDlpAvailable()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "yt-dlp",
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var process = Process.Start(psi);
                process?.WaitForExit();
                return process?.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private async Task<(bool Success, string Transcript, string Title, string Error)> RunPowerShellScriptAsync(string scriptPath, string url, string outputDir)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\" -Url \"{url}\" -OutputDir \"{outputDir}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = psi };
            process.Start();
            
            var output = await process.StandardOutput.ReadToEndAsync();
            var error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode == 0)
            {
                // El script devuelve JSON con el resultado
                // Por simplicidad en esta fase, asumimos que el script guarda el archivo y devuelve la ruta o el contenido
                // Aquí parsearíamos el JSON de salida del script
                return (true, output, "Video Title Placeholder", string.Empty); 
            }
            
            return (false, string.Empty, string.Empty, error);
        }

        private async Task CreateScriptAsync(string path)
        {
            // El contenido del script se inyectará aquí o se copiará desde los recursos
            // Para este entregable, asumimos que el archivo físico existe o se crea externamente
            await Task.CompletedTask;
        }
    }
}