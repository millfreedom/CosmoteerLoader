using Cosmoteer.Data;

namespace Cosmoteer.Ships.Networks;

internal static class IPartNetworkPortRulesExtensions
{
	/// <summary>
	/// Returns whether another <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkPortRules" />' <see cref="P:Cosmoteer.Ships.Networks.IPartNetworkPortRules.Types" /> are compatible with this port.
	/// </summary>
	/// <remarks>Does not imply that <paramref name="other" />.<see cref="M:Cosmoteer.Ships.Networks.IPartNetworkPortRulesExtensions.HasCompatibleTypes(Cosmoteer.Ships.Networks.IPartNetworkPortRules,Cosmoteer.Ships.Networks.IPartNetworkPortRules)" /> is true.</remarks>
	public static bool HasCompatibleTypes(this IPartNetworkPortRules rules, IPartNetworkPortRules other)
	{
		if (rules.IncompatibleTypes != null)
		{
			ID<PortType>[] incompatibleTypes = rules.IncompatibleTypes;
			foreach (ID<PortType> type in incompatibleTypes)
			{
				ID<PortType>[] types = other.Types;
				foreach (ID<PortType> otherType in types)
				{
					if (type == otherType)
					{
						return false;
					}
				}
			}
		}
		ID<PortType>[] acceptedTypes = rules.CompatibleTypes ?? rules.Types;
		ID<PortType>[] array = acceptedTypes;
		foreach (ID<PortType> type2 in array)
		{
			ID<PortType>[] types2 = other.Types;
			foreach (ID<PortType> otherType2 in types2)
			{
				if (type2 == otherType2)
				{
					return true;
				}
			}
		}
		return false;
	}
}
