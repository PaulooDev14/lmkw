using System.Collections.Generic;
using System;
using UnityEngine;

namespace Core.Events
{
    public interface IEvent { }


    /// <summary>
    /// Classe do barramento de eventos aceita tipo genérico porém com a restrição de ser uma struct e implementar a interface
    /// <see cref="IEvent"/> dentro da classe utilizamos um lista para guardar eventos evitando alocação desncessária com <see cref="GetInvocationList()"/>
    /// Usamos métodos como subscribe para linkar um evento a receber publicações de mesmo tipo com subscribe e unsubscribe para tirar pressão do GC
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public static class EventBus<T> where T : struct, IEvent
    {

        // lista de eventos
        private static readonly List<Action<T>> _subscribers = new();

        // Disptacher que invoca eventos de forma segura para evitar reflection
        internal static readonly Action<IEvent> Dispatcher = static e => SafeInvoke((T)e);


        static EventBus()
        {
            // registro da ação de limpeza para excluirmos todos os registros da lista
            EventQueue.RegisterClearAction(Clear);
        }

        /// <summary>
        /// Cria um vinculo com o event bus toda vez que um evento do mesmo tipo do handler é publicado
        /// o método inscrito é executado na classe ideal para desacoplamento
        /// </summary>
        /// <param name="handler"></param>
        public static void Subscribe(Action<T> handler)
        {
            if (handler != null && !_subscribers.Contains(handler))
            {
                _subscribers.Add(handler);
            }
        }


        /// <summary>
        /// Metodo que cancela o vinculo de handler com event bus. Essencial para evitarmos consumo de memória
        /// desncessário se uma classe não está em cena ou já finalizou sua participação em eventos e agora é, somente
        /// um objeto visivel no mapa cancelamos sua inscrição sem isso, poderiamos estourar o limite de frames ou acabar
        /// causando lentidão no jogo
        /// </summary>
        /// <param name="handler"></param>
        public static void Unsubscribe(Action<T> handler)
        {
            if (handler != null)
            {
                _subscribers.Remove(handler);
            }
        }

        [Obsolete("Use EventQueue.Enqueue(event) para publicar eventos. Reserve Publish para emergências.")]
        public static void Publish(in T @event)
        {
#if UNITY_EDITOR
            Debug.Log($"[EventBus] Published immediately: {typeof(T).Name}");
#endif
            SafeInvoke(@event);
        }


        /// <summary>
        /// invocação segura 
        /// </summary>
        /// <param name="event"></param>
        internal static void SafeInvoke(in T @event)
        {
            if (_subscribers.Count == 0) return;
            for (int i = _subscribers.Count - 1; i >= 0; i--)
            {
                try
                {
                    _subscribers[i](@event);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventBus] Erro no handler de {typeof(T).Name}:");
                    Debug.LogException(ex);
                }
            }
        }

        public static void Clear() => _subscribers.Clear();
    }

    public static class EventQueue
    {
        private readonly struct QueuedEvent
        {
            public readonly IEvent Payload;
            public readonly Action<IEvent> Dispatcher;

            public QueuedEvent(IEvent payload, Action<IEvent> dispatcher)
            {
                Payload = payload;
                Dispatcher = dispatcher;
            }
        }

        private static readonly Queue<QueuedEvent> _queue = new();
        private static readonly List<Action> _clearActions = new();
        private const int MaxEventsPerFrame = 1000;

        internal static void RegisterClearAction(Action clearAction)
        {
            _clearActions.Add(clearAction);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _queue.Clear();
            for (int i = 0; i < _clearActions.Count; i++)
            {
                _clearActions[i]?.Invoke();
            }
        }

        public static void Enqueue<T>(in T @event) where T : struct, IEvent
        {
            _queue.Enqueue(new QueuedEvent(@event, EventBus<T>.Dispatcher));
        }

        public static void ProcessQueue()
        {
            int processedCount = 0;

            while (_queue.Count > 0)
            {
                if (++processedCount > MaxEventsPerFrame)
                {
                    Debug.LogError($"[EventQueue] Limite de {MaxEventsPerFrame} eventos por frame atingido! Possível loop infinito detectado. Fila limpa.");
                    _queue.Clear();
                    break;
                }

                var item = _queue.Dequeue();
                item.Dispatcher(item.Payload);
            }
        }
    }
}

