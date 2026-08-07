using System;
using UnityEngine;

namespace MyGame.Events
{
    public static class EventBus<T> where T : struct
    {
        private static Action<T> _onEvent;

        public static void Subscribe(Action<T> handler)
        {
            _onEvent += handler;
        }

        public static void Unsubscribe(Action<T> handler)
        {
            _onEvent -= handler;
        }

        public static void Raise(T eventData)
        {
            _onEvent?.Invoke(eventData);
        }
    }

    public struct TestEvent
    {
        public string message;
        public int questId;
    }
}