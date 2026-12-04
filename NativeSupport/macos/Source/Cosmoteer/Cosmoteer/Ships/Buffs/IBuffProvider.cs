using System;

namespace Cosmoteer.Ships.Buffs;

/// <summary>
/// The base interface for objects that can provide buffs to other objects.
/// </summary>
internal interface IBuffProvider
{
	/// <summary>
	/// Gets the name of this buff provider for debugging purposes.
	/// </summary>
	string DebugName { get; }

	/// <summary>
	/// Invoked when the buff value provided by this object has potentially changed.
	/// </summary>
	event EventHandler<EventArgs> BuffValueChanged;

	/// <summary>
	/// Returns whether this buff provider can buff the specified receiver.
	/// </summary>
	bool ShouldBuff(IBuffReceiver receiver);

	/// <summary>
	/// Returns the value of the buff for the specified receiver.
	/// </summary>
	float GetBuffValue(IBuffReceiver receiver);

	/// <summary>
	/// Called when a <see cref="T:Cosmoteer.Ships.Buffs.IBuffReceiver" /> is added to the <see cref="T:Cosmoteer.Ships.Buffs.BuffManager" /> that overlaps an area defined by the provider.
	/// </summary>
	void OnBuffReceiverAddedToArea(BuffManager buffManager, IBuffReceiver receiver, int? areaKey);

	/// <summary>
	/// Will be called when a buff receiver is no longer receiving a buff from this provider.
	/// </summary>
	void OnBuffReceiverRemoved(IBuffReceiver receiver);
}
