using Novent.Core.Session;

namespace Novent.Core.Requests
{
    /// <summary>Host-side handler: validates the request from <paramref name="sender"/> and applies it.</summary>
    public delegate void RequestHandler<in TRequest>(PlayerId sender, TRequest request) where TRequest : struct;
}
