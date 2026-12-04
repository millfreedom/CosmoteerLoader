using System;

namespace Cosmoteer.Ships.Buffs;

/// <summary>
/// An implementation of IBuffProvider that simply provides a single modifiable buff to the entire ship.
/// </summary>
internal class SimpleWholeShipBuffProvider : IBuffProvider
{
	/// <summary>
	/// Gets the name of this buff provider for debugging purposes.
	/// </summary>
	public string DebugName { get; private set; }

	/// <summary>
	/// Gets or sets the value of the provided buff.
	/// </summary>
	public float BuffValue
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				BuffValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Invoked when the buff value provided by this object has potentially changed.
	/// </summary>
	public event EventHandler<EventArgs>? BuffValueChanged;

	/// <summary>
	/// Creates a new SimpleWholeShipBuffProvider with the specified initial buff value.
	/// </summary>
	public SimpleWholeShipBuffProvider(float buffValue, string? debugName = null)
	{
		DebugName = debugName ?? "SimpleWholeShipBuffProvider";
		BuffValue = buffValue;
	}

	/// <summary>
	/// Returns whether this buff provider can buff the specified receiver.
	/// </summary>
	bool IBuffProvider.ShouldBuff(IBuffReceiver receiver)
	{
		return true;
	}

	/// <summary>
	/// Returns the value of the buff for the specified receiver.
	/// </summary>
	float IBuffProvider.GetBuffValue(IBuffReceiver receiver)
	{
		return BuffValue;
	}

	/// <summary>
	/// Called when a <see cref="T:Cosmoteer.Ships.Buffs.IBuffReceiver" /> is added to the <see cref="T:Cosmoteer.Ships.Buffs.BuffManager" /> that overlaps an area defined by the provider.
	/// </summary>
	void IBuffProvider.OnBuffReceiverAddedToArea(BuffManager buffManager, IBuffReceiver receiver, int? areaKey)
	{
		buffManager.ProvideBuff(this, receiver);
	}

	/// <summary>
	/// Will be called when a buff receiver is no longer receiving a buff from this provider.
	/// </summary>
	void IBuffProvider.OnBuffReceiverRemoved(IBuffReceiver receiver)
	{
	}
}
