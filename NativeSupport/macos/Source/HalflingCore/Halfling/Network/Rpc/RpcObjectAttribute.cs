using System;

namespace Halfling.Network.Rpc;

/// <summary>
/// When applied to a field or property, the RPC methods of the object contained in that field or property will also be registered.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class RpcObjectAttribute : Attribute
{
	/// <summary>
	/// Gets or sets the prefix applied to the name of each RPC method of the object.
	/// If null (the default), then the field or property's name will be used.
	/// </summary>
	public string? Prefix { get; set; }
}
