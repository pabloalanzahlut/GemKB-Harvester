using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using FinanzasPersonal.Models;
using Serilog;

namespace FinanzasPersonal.Services
{
    public interface IKnowledgeEngine
    {
        Task<string> QueryAsync(string query, string category);
        Task ReloadBasesAsync();
    }

    public class KnowledgeEngine : IKnowledgeEngine
    {
        private readonly IConfiguration _configuration;
        private readonly Dictionary<string, List<LocalKnowledgeEntry>> _knowledgeBases;
        private readonly string _basePath;

        public KnowledgeEngine(IConfiguration configuration)
        {
            _configuration = configuration;
            _knowledgeBases = new Dictionary<string, List<LocalKnowledgeEntry>>();
            _basePath = AppDomain.CurrentDomain.BaseDirectory;
            
            InitializeBases();
        }

        private void InitializeBases()
        {
            var kbSettings = _configuration.GetSection("Paths:KnowledgeBases");
            foreach (var child in kbSettings.GetChildren())
            {
                _knowledgeBases[child.Key] = new List<LocalKnowledgeEntry>();
            }
        }

        public async Task ReloadBasesAsync()
        {
            var kbSettings = _configuration.GetSection("Paths:KnowledgeBases");
            foreach (var child in kbSettings.GetChildren())
            {
                string? relativePath = child.Value;
                if (string.IsNullOrEmpty(relativePath)) continue;
                string fullPath = Path.Combine(_basePath, relativePath);

                if (Directory.Exists(fullPath))
                {
                    var files = Directory.GetFiles(fullPath, "*.json");
                    var entries = new List<LocalKnowledgeEntry>();

                    foreach (var file in files)
                    {
                        try
                        {
                            string content = await File.ReadAllTextAsync(file);
                            var data = JsonSerializer.Deserialize<List<LocalKnowledgeEntry>>(content);
                            if (data != null) entries.AddRange(data);
                        }
                        catch (Exception ex)
                        {
                            Log.Error(ex, $"Error loading KB file: {file}");
                        }
                    }
                    _knowledgeBases[child.Key] = entries;
                    Log.Information($"Loaded {entries.Count} entries for KB category: {child.Key}");
                }
            }
        }

        public async Task<string> QueryAsync(string query, string category)
        {
            if (!_knowledgeBases.ContainsKey(category) || !_knowledgeBases[category].Any())
            {
                // Try reloading if empty
                await ReloadBasesAsync();
            }

            if (!_knowledgeBases.ContainsKey(category) || !_knowledgeBases[category].Any())
            {
                return "No tengo suficiente conocimiento local sobre este tema. Por favor, asegúrese de haber importado las transcripciones en la carpeta correspondiente.";
            }

            var keywords = query.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            
            // Basic Relevance Scoring
            var results = _knowledgeBases[category]
                .Select(entry => new { 
                    Entry = entry, 
                    Score = keywords.Count(k => entry.Content.ToLower().Contains(k)) 
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .Take(3)
                .ToList();

            if (!results.Any())
            {
                return "No encontré información específica en mi base de conocimiento para esa consulta.";
            }

            string response = "Según mis fuentes locales de conocimiento:\n\n";
            foreach (var res in results)
            {
                response += $"• {res.Entry.Content.Trim()}\n\n";
            }

            return response;
        }
    }
}
