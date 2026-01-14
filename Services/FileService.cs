using System;
using System.IO;
using System.Text;

namespace FinanzasPersonal.Services
{
    public static class FileService
    {
        public static void ValidateInputFile(string filePath)
        {
            if (!filePath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Solo se permiten archivos .txt");

            if (new FileInfo(filePath).Length > 10 * 1024 * 1024)
                throw new ArgumentException("Archivo excede 10 MB");

            if (!IsUtf8Encoded(filePath))
                throw new ArgumentException("Archivo no es UTF-8");
        }

        private static bool IsUtf8Encoded(string filePath)
        {
            // Implementación ligera de detección UTF-8
            var bytes = File.ReadAllBytes(filePath);
            try { Encoding.UTF8.GetString(bytes); return true; }
            catch { return false; }
        }
    }
}