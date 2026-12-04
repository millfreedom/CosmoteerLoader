using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes <see cref="T:Cosmoteer.Data.ID`1" /> keyed <see cref="T:Cosmoteer.Ships.Parts.Logic.IComponentValueProvider" /> handles.
/// </summary>
internal interface IPartComponentValue : IComponentValueProvider
{
	IComponentValueProvider GetValueProvider(ID<float> valueID)
	{
		if (!TryGetValueProvider(valueID, out IComponentValueProvider valueProvider))
		{
			throw new ArgumentOutOfRangeException($"Component Type '{GetType().Name}' does not provide a value '{valueID}'");
		}
		return valueProvider;
	}

	bool TryGetValueProvider(ID<float> valueID, [NotNullWhen(true)] out IComponentValueProvider? valueProvider)
	{
		valueProvider = null;
		return false;
	}
}
