using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GemKBHarvester.Core.Interfaces
{
    public interface IFileManagementService
    {
        string ComputeHash(string filePath);
        Task<bool> IsFileDuplicateAsync(string filePath);
        Task<string> SaveFileAsync(string sourcePath, string destinationFolder);
        IEnumerable<string> GetSupportedFiles(string directoryPath);
        Task IndexFileAsync(string filePath, string metadata);
    }
}
