using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes <see cref="T:Cosmoteer.Data.ID`1" /> keyed <see cref="T:Cosmoteer.Ships.Parts.Logic.IComponentToggleProvider" /> handles.
/// </summary>
internal interface IPartComponentToggle : IComponentToggleProvider
{
	IComponentToggleProvider GetToggleProvider(ID<IComponentToggleProvider> toggleID)
	{
		if (!TryGetToggleProvider(toggleID, out IComponentToggleProvider toggleProvider))
		{
			throw new ArgumentOutOfRangeException($"Component Type '{GetType().Name}' does not provide a toggle '{toggleID}'");
		}
		return toggleProvider;
	}

	bool TryGetToggleProvider(ID<IComponentToggleProvider> toggleID, [NotNullWhen(true)] out IComponentToggleProvider? toggleProvider)
	{
		toggleProvider = null;
		return false;
	}
}
