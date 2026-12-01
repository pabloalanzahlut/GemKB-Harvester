using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Linq;

namespace FinanzasPersonal.ViewModels
{
    public partial class BreadcrumbNavigationViewModel : BaseViewModel
    {
        [ObservableProperty]
        private List<BreadcrumbItem> _breadcrumbItems = new()
        {
            new() { Label = "Inicio", NavigationPath = "Dashboard", IsClickable = true },
            new() { Label = "Dashboard", NavigationPath = "Dashboard", IsClickable = false }
        };

        [ObservableProperty]
        private BreadcrumbItem? _currentItem;

        public BreadcrumbNavigationViewModel()
        {
            CurrentItem = _breadcrumbItems.Last();
        }

        [RelayCommand]
        public void Navigate(string navigationPath)
        {
            NavigateTo(navigationPath);
        }

        public void NavigateTo(string navigationPath)
        {
            var existing = _breadcrumbItems.FirstOrDefault(i => i.NavigationPath == navigationPath);
            if (existing != null && !existing.IsClickable)
            {
                var clickableItem = _breadcrumbItems.FirstOrDefault(i => i.IsClickable && i.NavigationPath == navigationPath);
                if (clickableItem != null)
                {
                    var index = _breadcrumbItems.IndexOf(clickableItem);
                    _breadcrumbItems = _breadcrumbItems.Take(index + 1).ToList();
                }
            }
            else
            {
                var newItem = new BreadcrumbItem
                {
                    Label = navigationPath,
                    NavigationPath = navigationPath,
                    IsClickable = true
                };
                _breadcrumbItems.Add(newItem);
            }
            
            for (int i = 0; i < _breadcrumbItems.Count; i++)
            {
                _breadcrumbItems[i].IsLast = (i == _breadcrumbItems.Count - 1);
            }
            
            CurrentItem = _breadcrumbItems.Last();
        }

        public void NavigateHome()
        {
            _breadcrumbItems = new List<BreadcrumbItem>
            {
                new() { Label = "Inicio", NavigationPath = "Dashboard", IsClickable = true, IsLast = false },
                new() { Label = "Dashboard", NavigationPath = "Dashboard", IsClickable = false, IsLast = true }
            };
            CurrentItem = _breadcrumbItems.Last();
        }
    }

    public partial class BreadcrumbItem : ObservableObject
    {
        private string _label = string.Empty;
        public string Label
        {
            get => _label;
            set => SetProperty(ref _label, value);
        }

        public string NavigationPath { get; set; } = string.Empty;
        public bool IsClickable { get; set; }

        public bool IsLast { get; set; }
    }
}