using System;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace GemKBHarvester.Services
{
    public static class ToastNotificationService
    {
        public static void Show(string title, string message)
        {
            try
            {
                // Plantilla básica de toast
                var toastXml = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
                var toastTextElements = toastXml.GetElementsByTagName("text");
                toastTextElements[0].AppendChild(toastXml.CreateTextNode(title));
                toastTextElements[1].AppendChild(toastXml.CreateTextNode(message));

                // Opcional: duración
                var toastNode = toastXml.SelectSingleNode("/toast");
                ((XmlElement)toastNode).SetAttribute("duration", "short");

                var toast = new ToastNotification(toastXml);
                ToastNotificationManager.CreateToastNotifier().Show(toast);
            }
            catch
            {
                // Ignorar si no hay soporte (ej.: Windows 7, modo servidor)
            }
        }
    }
}