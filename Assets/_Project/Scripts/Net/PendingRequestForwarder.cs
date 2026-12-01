using Novent.Core.Requests;
using UnityEngine;

namespace Novent.Net
{
    /// <summary>
    /// Plugged into the request channel while this machine is a client, until the networked
    /// forwarder (task 1B-03) exists: dropping a request is wrong but visible, whereas handling it
    /// locally would let a client change shared state.
    /// </summary>
    public sealed class PendingRequestForwarder : IRequestForwarder
    {
        public void Forward<TRequest>(TRequest request) where TRequest : struct
        {
            Debug.LogWarning($"{typeof(TRequest).Name} dropped: sending requests from a client to the host is task 1B-03.");
        }
    }
}
