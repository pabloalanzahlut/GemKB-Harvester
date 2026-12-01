using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.Generic;

namespace KdpMasterSuite.Views.Pages
{
    public sealed partial class KnowledgeBasePage : Page
    {
        private IKnowledgeBaseRepository? _repository;

        public KnowledgeBasePage()
        {
            this.InitializeComponent();
            _repository = App.Services?.GetService<IKnowledgeBaseRepository>();
            LoadModules();
        }

        private async void LoadModules()
        {
            if (_repository != null)
            {
                var entries = await _repository.GetAllModulesAsync();
                var modules = new List<ModuleMetadata>();
                
                foreach (var entry in entries)
                {
                    if (entry.ModuleMetadata != null)
                    {
                        modules.Add(entry.ModuleMetadata);
                    }
                }
                
                ModulesListView.ItemsSource = modules;
            }
        }
    }
}
