using System;
using System.Collections.Generic;
using System.Linq;

namespace AeroCombat.Core.Events
{
    public class EventBus
    {
        private static EventBus _instance;
        public static EventBus Instance => _instance ??= new EventBus();
        
        private readonly Dictionary<Type, List<Delegate>> _handlers = new();
        private readonly object _lock = new();
        
        public void Subscribe<T>(Action<T> handler) where T : CombatEvent
        {
            lock (_lock)
            {
                var type = typeof(T);
                if (!_handlers.ContainsKey(type))
                {
                    _handlers[type] = new List<Delegate>();
                }
                _handlers[type].Add(handler);
            }
        }
        
        public void Unsubscribe<T>(Action<T> handler) where T : CombatEvent
        {
            lock (_lock)
            {
                var type = typeof(T);
                if (_handlers.ContainsKey(type))
                {
                    _handlers[type].Remove(handler);
                }
            }
        }
        
        public void Publish<T>(T eventData) where T : CombatEvent
        {
            lock (_lock)
            {
                var type = typeof(T);
                if (!_handlers.ContainsKey(type)) return;
                
                foreach (var handler in _handlers[type].OfType<Action<T>>().ToList())
                {
                    handler?.Invoke(eventData);
                }
            }
        }
        
        public void Clear()
        {
            lock (_lock)
            {
                _handlers.Clear();
            }
        }
    }
    
    public abstract class CombatEvent
    {
        public float Timestamp { get; set; }
        public int EventId { get; set; }
        public string EventType => GetType().Name;
    }
}
