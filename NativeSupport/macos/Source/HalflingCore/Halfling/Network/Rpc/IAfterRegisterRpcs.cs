namespace Halfling.Network.Rpc;

/// <summary>
/// Exposes a method that is called immediately after RPCs have been registered for the object.
/// </summary>
public interface IAfterRegisterRpcs
{
	/// <summary>
	/// Called immediately after RPCs have been registered for this object.
	/// </summary>
	void AfterRegisterRpcs(RpcReflector rpcReflector);
}
