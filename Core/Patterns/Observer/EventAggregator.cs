using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Patterns.Observer
{
    /// <summary>
    /// Interfaz para el EventAggregator - patrón Observer centralizado.
    /// Permite publicar y suscribirse a eventos de forma desacoplada.
    /// </summary>
    public interface IEventAggregator
    {
        /// <summary>
        /// Publica un evento a todos los suscriptores.
        /// </summary>
        void Publish<TEvent>(TEvent eventData) where TEvent : class;
        
        /// <summary>
        /// Publica un evento de forma asíncrona.
        /// </summary>
        Task PublishAsync<TEvent>(TEvent eventData) where TEvent : class;
        
        /// <summary>
        /// Se suscribe a un tipo de evento.
        /// </summary>
        SubscriptionToken Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class;
        
        /// <summary>
        /// Se suscribe a un tipo de evento con filtro.
        /// </summary>
        SubscriptionToken Subscribe<TEvent>(Action<TEvent> handler, Func<TEvent, bool> filter) where TEvent : class;
        
        /// <summary>
        /// Cancela una suscripción.
        /// </summary>
        void Unsubscribe(SubscriptionToken token);
        
        /// <summary>
        /// Verifica si hay suscriptores para un tipo de evento.
        /// </summary>
        bool HasSubscribers<TEvent>() where TEvent : class;
    }

    /// <summary>
    /// Token que representa una suscripción a un evento.
    /// </summary>
    public class SubscriptionToken
    {
        private readonly Action _unsubscribeAction;
        private readonly Guid _token;

        public SubscriptionToken(Action unsubscribeAction)
        {
            _unsubscribeAction = unsubscribeAction ?? throw new ArgumentNullException(nameof(unsubscribeAction));
            _token = Guid.NewGuid();
        }

        public Guid Token => _token;

        public void Unsubscribe()
        {
            _unsubscribeAction?.Invoke();
        }
    }

    /// <summary>
    /// Implementación del EventAggregator.
    /// Centraliza la comunicación entre componentes desacoplados.
    /// </summary>
    public class EventAggregator : IEventAggregator
    {
        private readonly Dictionary<Type, List<Subscription>> _subscriptions = new();
        private readonly object _lock = new();

        /// <summary>
        /// Evento que se dispara cuando ocurre un error al publicar.
        /// </summary>
        public event EventHandler<Exception>? PublishError;

        public void Publish<TEvent>(TEvent eventData) where TEvent : class
        {
            if (eventData == null)
                throw new ArgumentNullException(nameof(eventData));

            List<Subscription> subscriptionsToInvoke;
            
            lock (_lock)
            {
                if (!_subscriptions.TryGetValue(typeof(TEvent), out var subscriptions))
                    return;

                // Copiar para evitar problemas de modificación durante la iteración
                subscriptionsToInvoke = subscriptions.ToList();
            }

            // Invocar fuera del lock para evitar deadlocks
            foreach (var subscription in subscriptionsToInvoke)
            {
                try
                {
                    subscription.Invoke(eventData);
                }
                catch (Exception ex)
                {
                    PublishError?.Invoke(this, ex);
                }
            }
        }

        public async Task PublishAsync<TEvent>(TEvent eventData) where TEvent : class
        {
            if (eventData == null)
                throw new ArgumentNullException(nameof(eventData));

            List<Subscription> subscriptionsToInvoke;
            
            lock (_lock)
            {
                if (!_subscriptions.TryGetValue(typeof(TEvent), out var subscriptions))
                    return;

                subscriptionsToInvoke = subscriptions.ToList();
            }

            // Ejecutar handlers en paralelo
            var tasks = subscriptionsToInvoke.Select(async subscription =>
            {
                try
                {
                    await Task.Run(() => subscription.Invoke(eventData));
                }
                catch (Exception ex)
                {
                    PublishError?.Invoke(this, ex);
                }
            });

            await Task.WhenAll(tasks);
        }

        public SubscriptionToken Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class
        {
            return Subscribe(handler, _ => true);
        }

        public SubscriptionToken Subscribe<TEvent>(Action<TEvent> handler, Func<TEvent, bool> filter) where TEvent : class
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));
            if (filter == null)
                throw new ArgumentNullException(nameof(filter));

            var eventType = typeof(TEvent);
            var subscription = new Subscription(
                handler,
                filter,
                () => UnsubscribeInternal(eventType, handler));

            lock (_lock)
            {
                if (!_subscriptions.ContainsKey(eventType))
                {
                    _subscriptions[eventType] = new List<Subscription>();
                }
                
                _subscriptions[eventType].Add(subscription);
            }

            return new SubscriptionToken(() => UnsubscribeInternal(eventType, handler));
        }

        public void Unsubscribe(SubscriptionToken token)
        {
            token?.Unsubscribe();
        }

        public bool HasSubscribers<TEvent>() where TEvent : class
        {
            lock (_lock)
            {
                return _subscriptions.TryGetValue(typeof(TEvent), out var subscriptions) && 
                       subscriptions.Count > 0;
            }
        }

        private void UnsubscribeInternal(Type eventType, object handler)
        {
            lock (_lock)
            {
                if (_subscriptions.TryGetValue(eventType, out var subscriptions))
                {
                    subscriptions.RemoveAll(s => s.Matches(handler));
                    
                    if (subscriptions.Count == 0)
                    {
                        _subscriptions.Remove(eventType);
                    }
                }
            }
        }

        /// <summary>
        /// Limpia todas las suscripciones.
        /// </summary>
        public void ClearAllSubscriptions()
        {
            lock (_lock)
            {
                _subscriptions.Clear();
            }
        }

        /// <summary>
        /// Clase interna para almacenar información de suscripción.
        /// </summary>
        private class Subscription
        {
            private readonly object _handler;
            private readonly object _filter;
            private readonly Action _unsubscribeAction;

            public Subscription(object handler, object filter, Action unsubscribeAction)
            {
                _handler = handler;
                _filter = filter;
                _unsubscribeAction = unsubscribeAction;
            }

            public void Invoke(object eventData)
            {
                // Verificar filtro
                var filterMethod = _filter.GetType().GetMethod("Invoke");
                var passesFilter = (bool)filterMethod.Invoke(_filter, new[] { eventData });
                
                if (!passesFilter)
                    return;

                // Invocar handler
                var handlerMethod = _handler.GetType().GetMethod("Invoke");
                handlerMethod.Invoke(_handler, new[] { eventData });
            }

            public bool Matches(object handler)
            {
                return ReferenceEquals(_handler, handler);
            }

            public void Unsubscribe()
            {
                _unsubscribeAction?.Invoke();
            }
        }
    }

    /// <summary>
    /// Evento base para el sistema de eventos.
    /// </summary>
    public abstract class ApplicationEvent
    {
        public DateTime Timestamp { get; } = DateTime.Now;
        public Guid EventId { get; } = Guid.NewGuid();
    }

    /// <summary>
    /// Evento de cambio de transacción.
    /// </summary>
    public class TransactionChangedEvent : ApplicationEvent
    {
        public int TransactionId { get; set; }
        public string ChangeType { get; set; } = ""; // Created, Updated, Deleted
    }

    /// <summary>
    /// Evento de sincronización completada.
    /// </summary>
    public class SyncCompletedEvent : ApplicationEvent
    {
        public bool Success { get; set; }
        public int ItemsSynced { get; set; }
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// Evento de cambio de tema.
    /// </summary>
    public class ThemeChangedEvent : ApplicationEvent
    {
        public bool IsDarkMode { get; set; }
    }
}
