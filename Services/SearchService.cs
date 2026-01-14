using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class SearchService
    {
        private readonly SqliteDataService _dataService;

        public SearchService(SqliteDataService dataService)
        {
            _dataService = dataService;
        }

        public async Task<List<SearchResult>> SearchAsync(string query, string domainFilter, DateTime? dateFrom, DateTime? dateTo)
        {
            var results = new List<SearchResult>();
            var normalizedQuery = query?.Trim() ?? "";

            if (string.IsNullOrEmpty(normalizedQuery)) return results;

            // 1. Search KnowledgeBase (Structured AI Knowledge)
            var kbEntries = await _dataService.SearchKnowledgeAsync(normalizedQuery, domainFilter == "Todos" ? null : domainFilter);

            foreach (var entry in kbEntries)
            {
                if (dateFrom.HasValue && entry.CreatedAt < dateFrom.Value) continue;
                if (dateTo.HasValue && entry.CreatedAt > dateTo.Value) continue;

                results.Add(new SearchResult
                {
                    Title = $"KB: {entry.KbId}",
                    Snippet = ExtractSnippet(entry.Content, normalizedQuery),
                    Source = entry.Source,
                    Domain = entry.Domain,
                    Date = entry.CreatedAt
                });
            }

            // 2. Search ContextFiles (Raw Files)
            // Only search files if no specific domain is selected or if domain is "Context"
            if (string.IsNullOrEmpty(domainFilter) || domainFilter == "Todos" || domainFilter == "Context")
            {
                var contextFiles = await _dataService.SearchContextFilesAsync(normalizedQuery);
                foreach (var file in contextFiles)
                {
                    if (dateFrom.HasValue && file.AddedDate < dateFrom.Value) continue;
                    if (dateTo.HasValue && file.AddedDate > dateTo.Value) continue;

                    results.Add(new SearchResult
                    {
                        Title = file.FileName,
                        Snippet = ExtractSnippet(file.ExtractedText, normalizedQuery),
                        Source = file.FilePath,
                        Domain = "Context",
                        Date = file.AddedDate
                    });
                }
            }

            return results.OrderByDescending(r => r.Date).ToList();
        }

        private string ExtractSnippet(string content, string query)
        {
            if (string.IsNullOrEmpty(content)) return "";
            
            int index = content.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (index == -1) return content.Substring(0, Math.Min(content.Length, 150)) + "...";

            int start = Math.Max(0, index - 60);
            int length = Math.Min(content.Length - start, 150);
            
            string snippet = content.Substring(start, length);
            return (start > 0 ? "..." : "") + snippet.Replace("\n", " ").Replace("\r", "") + "...";
        }
    }
}