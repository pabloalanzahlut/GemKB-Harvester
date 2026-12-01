using System.Windows;
using System.Windows.Controls;
using FinanzasPersonal.ViewModels;

namespace FinanzasPersonal.Views
{
    public partial class ContextView : UserControl
    {
        public ContextView()
        {
            InitializeComponent();
            DataContext = new ContextViewModel();
        }

        private void Border_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
                if (DataContext is ContextViewModel vm)
                {
                    vm.DragEnterCommand.Execute(null);
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        private void Border_DragLeave(object sender, DragEventArgs e)
        {
            if (DataContext is ContextViewModel vm)
            {
                vm.DragLeaveCommand.Execute(null);
            }
        }

        private async void Border_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            
            if (DataContext is ContextViewModel vm)
            {
                await vm.AddFilesAsync(files);
            }
        }
    }
}