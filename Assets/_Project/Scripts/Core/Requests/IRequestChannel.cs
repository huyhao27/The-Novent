namespace Novent.Core.Requests
{
    /// <summary>
    /// The only way to change shared state (.claude/rules/coop.md): any machine sends a request,
    /// the host runs the one handler registered for that type together with the sender's PlayerId,
    /// validates and applies it; clients see the result through synced state, never through this channel.
    /// Get it with Services.Get&lt;IRequestChannel&gt;().
    ///
    /// Request types are [Serializable] structs whose data are public fields (no properties) of
    /// primitives, strings, enums or other such structs, so the networked channel can send them.
    /// Never put the sender in the request: the host gets it from the connection, a client cannot fake it.
    /// </summary>
    public interface IRequestChannel
    {
        /// <summary>
        /// Registers the handler for TRequest. Register on every machine (modules install the same
        /// way everywhere); it only runs on the host. A second handler for the same type throws.
        /// </summary>
        void Register<TRequest>(RequestHandler<TRequest> handler) where TRequest : struct;

        /// <summary>Removes the handler if it is the registered one; otherwise does nothing.</summary>
        void Unregister<TRequest>(RequestHandler<TRequest> handler) where TRequest : struct;

        /// <summary>Asks the host to apply the request. On the host itself the handler runs before Send returns.</summary>
        void Send<TRequest>(TRequest request) where TRequest : struct;
    }
}
