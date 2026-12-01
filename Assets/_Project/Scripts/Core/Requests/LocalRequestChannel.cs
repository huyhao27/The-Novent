using System;
using System.Collections.Generic;
using Novent.Core.Session;
using UnityEngine;

namespace Novent.Core.Requests
{
    /// <summary>
    /// Request channel for a machine that is the host (solo play, tests): every request is handled
    /// immediately on this machine as coming from the local player.
    /// </summary>
    public sealed class LocalRequestChannel : IRequestChannel
    {
        private readonly INetSession _session;
        private readonly Dictionary<Type, Delegate> _handlers = new();

        public LocalRequestChannel(INetSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public void Register<TRequest>(RequestHandler<TRequest> handler) where TRequest : struct
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }
            if (_handlers.ContainsKey(typeof(TRequest)))
            {
                throw new InvalidOperationException(
                    $"A handler for {typeof(TRequest).Name} is already registered. One system owns each request type.");
            }
            _handlers[typeof(TRequest)] = handler;
        }

        public void Unregister<TRequest>(RequestHandler<TRequest> handler) where TRequest : struct
        {
            if (_handlers.TryGetValue(typeof(TRequest), out var registered) && Equals(registered, handler))
            {
                _handlers.Remove(typeof(TRequest));
            }
        }

        public void Send<TRequest>(TRequest request) where TRequest : struct
        {
            if (!_handlers.TryGetValue(typeof(TRequest), out var registered))
            {
                // Usually the module that owns this request is disabled or not installed yet.
                Debug.LogError($"No handler registered for {typeof(TRequest).Name}; request dropped.");
                return;
            }
            try
            {
                ((RequestHandler<TRequest>)registered)(_session.LocalPlayer, request);
            }
            catch (Exception exception)
            {
                // A bad request must not break the caller (UI, input), and on the networked host it
                // must not stop the requests queued behind it.
                Debug.LogException(exception);
            }
        }
    }
}
