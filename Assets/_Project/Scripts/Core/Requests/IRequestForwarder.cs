namespace Novent.Core.Requests
{
    /// <summary>
    /// Sends a request from a client to the host. Implemented in Novent.Net and plugged into
    /// RequestChannel.Forwarder while this machine is a client; the host side then calls
    /// RequestChannel.Deliver with the sender taken from the connection.
    /// </summary>
    public interface IRequestForwarder
    {
        void Forward<TRequest>(TRequest request) where TRequest : struct;
    }
}
