using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes an event that is fired when another part component should perform some action, such as animate.
/// </summary>
internal interface IPartComponentTrigger
{
	IComponentTriggerProvider? DefaultTriggerProvider => this as IComponentTriggerProvider;

	/// <summary>
	/// Returns the <see cref="T:Cosmoteer.Ships.Parts.Logic.IComponentTriggerProvider" /> associated with the <paramref name="triggerID" />.
	/// </summary>
	IComponentTriggerProvider GetTriggerProvider(ID<IComponentTriggerProvider> triggerID)
	{
		if (TryGetTriggerProvider(triggerID, out IComponentTriggerProvider triggerProvider))
		{
			return triggerProvider;
		}
		if (triggerID == default(ID<IComponentTriggerProvider>))
		{
			throw new ArgumentOutOfRangeException("Component Type '" + GetType().Name + "' does not provide a default trigger");
		}
		throw new ArgumentOutOfRangeException($"Component Type '{GetType().Name}' does not provide a trigger '{triggerID}'");
	}

	/// <summary>
	/// Returns whether an <see cref="T:Cosmoteer.Ships.Parts.Logic.IComponentTriggerProvider" /> exists for the <paramref name="triggerID" /> and if so, outputs it.
	/// </summary>
	bool TryGetTriggerProvider(ID<IComponentTriggerProvider> triggerID, [NotNullWhen(true)] out IComponentTriggerProvider? triggerProvider)
	{
		if (triggerID == default(ID<IComponentTriggerProvider>))
		{
			triggerProvider = DefaultTriggerProvider;
			return triggerProvider != null;
		}
		return TryGetNamedTriggerProvider(triggerID, out triggerProvider);
	}

	/// <summary>
	/// Returns whether an <see cref="T:Cosmoteer.Ships.Parts.Logic.IComponentTriggerProvider" /> exists for a non-default <paramref name="triggerID" /> and if so, outputs it.
	/// </summary>
	protected bool TryGetNamedTriggerProvider(ID<IComponentTriggerProvider> triggerID, [NotNullWhen(true)] out IComponentTriggerProvider? triggerProvider)
	{
		triggerProvider = null;
		return false;
	}
}
