using System;

namespace Halfling.Network.Rpc;

/// <summary>
/// When applied to a method, causes the ReflectiveRpcLibrary class to generate a remote procedure call for the method.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class RpcAttribute : Attribute
{
	/// <summary>
	/// Gets or sets how the remote procedure call is transmitted.
	/// </summary>
	public TransmitMode Mode { get; set; }

	/// <summary>
	/// Gets or sets the index of the stream in which the remote procedure call is ordered.
	/// </summary>
	public byte StreamIndex { get; set; }

	/// <summary>
	/// Gets or sets which Messengers have the right to invoke the remote procedure call.
	/// </summary>
	public RpcAccessibility Accessibility { get; set; } = RpcAccessibility.All;

	/// <summary>
	/// Gets or sets the ReflectiveRpcLibrary name used to refer to the method.
	/// If null (the default), then the method's name will be used.
	/// </summary>
	public string? Alias { get; set; }
}
