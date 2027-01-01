using System;
using System.Collections.Generic;
using Novent.Core.Session;
using UnityEngine;

namespace Novent.Core.Requests
{
    /// <summary>
    /// The one request channel of the game, created at boot. It keeps the handler table for the
    /// whole run, so switching between solo, host and client never loses the handlers modules
    /// registered: Novent.Net only sets Forwarder while this machine is a client and calls Deliver
    /// on the host when a client's request arrives. With no Forwarder (solo or host) requests are
    /// handled immediately as coming from the local player.
    /// </summary>
    public sealed class RequestChannel : IRequestChannel
    {
        private readonly struct Entry
        {
            public Entry(Delegate handler, Action<PlayerId, object> invokeBoxed)
            {
                Handler = handler;
                InvokeBoxed = invokeBoxed;
            }

            public Delegate Handler { get; }

            public Action<PlayerId, object> InvokeBoxed { get; }
        }

        private readonly Func<PlayerId> _localPlayer;
        private readonly Dictionary<Type, Entry> _handlers = new();

        /// <param name="localPlayer">Read on every local send, so it follows whichever INetSession is current.</param>
        public RequestChannel(Func<PlayerId> localPlayer)
        {
            _localPlayer = localPlayer ?? throw new ArgumentNullException(nameof(localPlayer));
        }

        /// <summary>Set by Novent.Net while this machine is a client; null when it is solo or the host.</summary>
        public IRequestForwarder Forwarder { get; set; }

        /// <summary>
        /// Set while this machine is joining or leaving a session: a request sent then would run
        /// here as if the player were alone, so it is dropped.
        /// </summary>
        public bool IsClosed { get; set; }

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
            _handlers[typeof(TRequest)] = new Entry(handler, (sender, request) => handler(sender, (TRequest)request));
        }

        public void Unregister<TRequest>(RequestHandler<TRequest> handler) where TRequest : struct
        {
            if (_handlers.TryGetValue(typeof(TRequest), out var entry) && Equals(entry.Handler, handler))
            {
                _handlers.Remove(typeof(TRequest));
            }
        }

        public void Send<TRequest>(TRequest request) where TRequest : struct
        {
            if (IsClosed)
            {
                return;
            }
            if (Forwarder != null)
            {
                Forwarder.Forward(request);
                return;
            }
            Deliver(_localPlayer(), request);
        }

        /// <summary>Host only: runs the handler for a request that <paramref name="sender"/> sent.</summary>
        public void Deliver<TRequest>(PlayerId sender, TRequest request) where TRequest : struct
        {
            DeliverBoxed(sender, request);
        }

        /// <summary>
        /// Host only: runs the handler for a request that arrived as text. Only types with a registered
        /// handler are ever created, so a client cannot make the host build anything else.
        /// </summary>
        public void DeliverJson(PlayerId sender, string typeName, string json, Func<PlayerId, object, bool> allow = null)
        {
            foreach (var type in _handlers.Keys)
            {
                if (type.FullName != typeName)
                {
                    continue;
                }
                object request;
                try
                {
                    request = JsonUtility.FromJson(json, type);
                }
                catch (ArgumentException)
                {
                    request = null;
                }
                if (request == null)
                {
                    Debug.LogWarning($"{typeName} from {sender} dropped: unreadable data.");
                    return;
                }
                if (allow == null || allow(sender, request))
                {
                    DeliverBoxed(sender, request);
                }
                return;
            }
            Debug.LogWarning($"{typeName} from {sender} dropped: no handler registered.");
        }

        /// <summary>
        /// Host only: same as Deliver for a request the netcode deserialized without knowing its
        /// type at compile time.
        /// </summary>
        public void DeliverBoxed(PlayerId sender, object request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (!_handlers.TryGetValue(request.GetType(), out var entry))
            {
                // Usually the module that owns this request is disabled or not installed yet.
                Debug.LogError($"No handler registered for {request.GetType().Name}; request from {sender} dropped.");
                return;
            }
            try
            {
                entry.InvokeBoxed(sender, request);
            }
            catch (Exception exception)
            {
                // A bad request must not break the caller (UI, input), and on the host it must not
                // stop the requests queued behind it.
                Debug.LogException(exception);
            }
        }
    }
}
