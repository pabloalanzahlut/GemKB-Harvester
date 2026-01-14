using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Models;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace FinanzasPersonal.Core.ViewModels
{
    public class SearchViewModel : BaseViewModel
    {
        private readonly ISearchService _searchService;
        private readonly IConfiguration _configuration;
        private CancellationTokenSource? _cancellationTokenSource;

        public SearchViewModel(ISearchService searchService, IConfiguration configuration)
        {
            _searchService = searchService;
            _configuration = configuration;
            SearchResults = new ObservableCollection<SearchResult>();
            SearchCommand = new AsyncRelayCommand(ExecuteSearchAsync);
        }

        private string _searchQuery = string.Empty;
        public string SearchQuery
        {
            get => _searchQuery;
            set => SetProperty(ref _searchQuery, value);
        }

        private bool _isSearching;
        public bool IsSearching
        {
            get => _isSearching;
            set => SetProperty(ref _isSearching, value);
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public ObservableCollection<SearchResult> SearchResults { get; }

        public IAsyncRelayCommand SearchCommand { get; }

        private async Task ExecuteSearchAsync()
        {
            if (string.IsNullOrWhiteSpace(SearchQuery)) return;

            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource = new CancellationTokenSource();

            IsSearching = true;
            StatusMessage = "Buscando...";
            SearchResults.Clear();

            try
            {
                string rootPath = _configuration["Processing:OutputFolder"] ?? "outputs/transcript";
                Log.Information("Iniciando búsqueda: '{Query}' en {Path}", SearchQuery, rootPath);

                var results = await _searchService.SearchAsync(SearchQuery, rootPath, _cancellationTokenSource.Token);

                foreach (var result in results)
                {
                    SearchResults.Add(result);
                }

                StatusMessage = $"Encontrados {results.Count} resultados.";
                Log.Information("Búsqueda ejecutada: \"{Query}\" – {Count} resultados", SearchQuery, results.Count);
            }
            catch (OperationCanceledException)
            {
                StatusMessage = "Búsqueda cancelada.";
            }
            catch (Exception ex)
            {
                StatusMessage = "Error en la búsqueda.";
                Log.Error(ex, "Error executing search for query: {Query}", SearchQuery);
            }
            finally
            {
                IsSearching = false;
            }
        }
    }
}