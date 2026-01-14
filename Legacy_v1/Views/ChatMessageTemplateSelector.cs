using System.Windows;
using System.Windows.Controls;

namespace GemKBHarvester.Views
{
    public class ChatMessageTemplateSelector : DataTemplateSelector
    {
        public DataTemplate? AiTemplate { get; set; }
        public DataTemplate? UserTemplate { get; set; }

        public override DataTemplate? SelectTemplate(object item, DependencyObject container)
        {
            if (item is ChatMessageViewModel message)
            {
                return message.IsAi ? AiTemplate : UserTemplate;
            }
            return base.SelectTemplate(item, container);
        }
    }
}
