using System.Collections.Generic;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkValue : IPartComponentValue, IComponentValueProvider, IPartNetworkSearchable<IPartNetworkValue>, IPartNetworkFilterable
{
	bool IPartNetworkSearchable<IPartNetworkValue>.IsValidResult => true;

	bool IsMultiValue => false;

	IEnumerable<float> Values
	{
		get
		{
			yield return Value;
		}
	}
}
