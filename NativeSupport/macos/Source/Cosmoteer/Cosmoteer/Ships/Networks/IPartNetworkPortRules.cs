using Cosmoteer.Data;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkPortRules
{
	/// <summary>
	/// The port types that the port fulfills, and, if <see cref="P:Cosmoteer.Ships.Networks.IPartNetworkPortRules.CompatibleTypes" /> is unset, the port types that the port accepts.
	/// </summary>
	ID<PortType>[] Types { get; }

	/// <summary>
	/// The port types that the port will accept connections with.
	/// </summary>
	ID<PortType>[]? CompatibleTypes { get; }

	/// <summary>
	/// The port types that the port will refuse connections with, even if they are otherwise compatible.
	/// </summary>
	ID<PortType>[]? IncompatibleTypes { get; }

	/// <summary>
	/// Returns whether another <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkPortRules" /> is compatible with this port.
	/// </summary>
	/// <remarks>Does not imply that <paramref name="other" />.<see cref="M:Cosmoteer.Ships.Networks.IPartNetworkPortRules.IsCompatibleWith(Cosmoteer.Ships.Networks.IPartNetworkPortRules)" /> is true.</remarks>
	bool IsCompatibleWith(IPartNetworkPortRules other);
}
