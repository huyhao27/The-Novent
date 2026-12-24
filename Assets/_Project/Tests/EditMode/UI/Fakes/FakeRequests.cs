using System.Collections.Generic;
using Novent.Core.Requests;

namespace Novent.Tests.UI.Fakes
{
    internal sealed class FakeRequests : IRequestChannel
    {
        public readonly List<object> Sent = new();

        public void Register<TRequest>(RequestHandler<TRequest> handler) where TRequest : struct
        {
        }

        public void Unregister<TRequest>(RequestHandler<TRequest> handler) where TRequest : struct
        {
        }

        public void Send<TRequest>(TRequest request) where TRequest : struct
        {
            Sent.Add(request);
        }
    }
}
