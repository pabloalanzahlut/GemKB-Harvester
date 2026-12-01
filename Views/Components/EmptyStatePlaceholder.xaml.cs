using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FinanzasPersonal.Views.Components
{
    public partial class EmptyStatePlaceholder : UserControl
    {
        public static readonly DependencyProperty StateTypeProperty =
            DependencyProperty.Register(nameof(StateType), typeof(ViewModels.EmptyStateType), typeof(EmptyStatePlaceholder),
                new PropertyMetadata(ViewModels.EmptyStateType.Generic, OnStateTypeChanged));

        public ViewModels.EmptyStateType StateType
        {
            get => (ViewModels.EmptyStateType)GetValue(StateTypeProperty);
            set => SetValue(StateTypeProperty, value);
        }

        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(EmptyStatePlaceholder));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public static readonly DependencyProperty MessageProperty =
            DependencyProperty.Register(nameof(Message), typeof(string), typeof(EmptyStatePlaceholder));

        public string Message
        {
            get => (string)GetValue(MessageProperty);
            set => SetValue(MessageProperty, value);
        }

        public static readonly DependencyProperty ActionLabelProperty =
            DependencyProperty.Register(nameof(ActionLabel), typeof(string), typeof(EmptyStatePlaceholder));

        public string ActionLabel
        {
            get => (string)GetValue(ActionLabelProperty);
            set => SetValue(ActionLabelProperty, value);
        }

        public static readonly DependencyProperty IconProperty =
            DependencyProperty.Register(nameof(Icon), typeof(string), typeof(EmptyStatePlaceholder));

        public string Icon
        {
            get => (string)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public static readonly DependencyProperty ActionCommandProperty =
            DependencyProperty.Register(nameof(ActionCommand), typeof(ICommand), typeof(EmptyStatePlaceholder));

        public ICommand ActionCommand
        {
            get => (ICommand)GetValue(ActionCommandProperty);
            set => SetValue(ActionCommandProperty, value);
        }

        public EmptyStatePlaceholder()
        {
            InitializeComponent();
            DataContext = new ViewModels.EmptyStateViewModel();
        }

        private static void OnStateTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is EmptyStatePlaceholder control && e.NewValue is ViewModels.EmptyStateType type)
            {
                if (control.DataContext is ViewModels.EmptyStateViewModel vm)
                {
                    vm.SetState(type);
                    control.Title = vm.Title;
                    control.Message = vm.Message;
                    control.ActionLabel = vm.ActionLabel;
                    control.Icon = vm.Icon;
                }
            }
        }

        private void Action_Click(object sender, RoutedEventArgs e)
        {
            ActionCommand?.Execute(null);
        }
    }
}