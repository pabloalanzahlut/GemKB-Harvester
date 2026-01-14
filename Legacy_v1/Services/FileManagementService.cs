using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using GemKBHarvester.Core.Interfaces;
using GemKBHarvester.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GemKBHarvester.Services
{
    public class FileManagementService : IFileManagementService
    {
        private readonly AppDbContext _context;
        private readonly string[] _supportedExtensions = { ".txt", ".pdf", ".csv", ".xlsx", ".json" };

        public FileManagementService(AppDbContext context)
        {
            _context = context;
        }

        public string ComputeHash(string filePath)
        {
            if (!File.Exists(filePath)) return string.Empty;

            using var sha256 = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha256.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        public async Task<bool> IsFileDuplicateAsync(string filePath)
        {
            var hash = ComputeHash(filePath);
            if (string.IsNullOrEmpty(hash)) return false;

            return await _context.KbEntries.AnyAsync(e => e.Checksum == hash);
        }

        public async Task<string> SaveFileAsync(string sourcePath, string destinationFolder)
        {
            if (!File.Exists(sourcePath)) throw new FileNotFoundException("Source file not found", sourcePath);

            Directory.CreateDirectory(destinationFolder);
            var fileName = Path.GetFileName(sourcePath);
            var destinationPath = Path.Combine(destinationFolder, fileName);

            // Handle name collision
            int count = 1;
            while (File.Exists(destinationPath))
            {
                var nameOnly = Path.GetFileNameWithoutExtension(fileName);
                var extension = Path.GetExtension(fileName);
                destinationPath = Path.Combine(destinationFolder, $"{nameOnly}_{count++}{extension}");
            }

            using (var sourceStream = File.OpenRead(sourcePath))
            using (var destinationStream = File.Create(destinationPath))
            {
                await sourceStream.CopyToAsync(destinationStream);
            }

            return destinationPath;
        }

        public IEnumerable<string> GetSupportedFiles(string directoryPath)
        {
            if (!Directory.Exists(directoryPath)) return Enumerable.Empty<string>();

            return Directory.GetFiles(directoryPath, "*.*", SearchOption.AllDirectories)
                .Where(f => _supportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()));
        }

        public async Task IndexFileAsync(string filePath, string metadata)
        {
            // Implementation for indexing - could be adding to a search index or just updating DB
            // For now, we ensure the file is tracked in KbEntries if it was a knowledge file
            var hash = ComputeHash(filePath);
            var entry = await _context.KbEntries.FirstOrDefaultAsync(e => e.Checksum == hash);
            
            if (entry != null)
            {
                // Update metadata or status
                // entry.Details = metadata; 
            }
        }
    }
}
