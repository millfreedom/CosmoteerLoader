using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Buffs;

/// <summary>
/// The base interface for objects that can be buffed.
/// </summary>
internal interface IBuffReceiver
{
	/// <summary>
	/// Gets the PartInfo for the part receiving the buff.
	/// </summary>
	PartInfo PartInfo { get; }

	/// <summary>
	/// Gets the ship-relative rectangle that will determine which buff providers
	/// will be able to buff this buff receiver. This value is assumed to not change
	/// for as long as this buff receiver is added to the BuffManager.
	/// </summary>
	IntRect Rect { get; }

	IReadOnlyDictionary<ID<BuffType>, float>? MinBuffValues { get; }

	IReadOnlyDictionary<ID<BuffType>, float>? MaxBuffValues { get; }

	/// <summary>
	/// Will be called when this buff receiver receives a new buff that it didn't already have.
	/// </summary>
	/// <param name="buffType">The type of buff received.</param>
	/// <param name="buffValue">The value of the buff received.</param>
	void OnBuffAdded(BuffType buffType, float buffValue);

	/// <summary>
	/// Will be called when the value of a buff that this buff receiver already had has been changed.
	/// </summary>
	void OnBuffUpdated(BuffType buffType, float buffValue);

	/// <summary>
	/// Will be called when a buff that this receiver had has been removed.
	/// </summary>
	void OnBuffRemoved(BuffType buffType);

	/// <summary>
	/// Will be called when a new buff provider is buffing this receiver.
	/// </summary>
	void OnBuffProviderAdded(BuffType buffType, IBuffProvider provider);

	/// <summary>
	/// Will be called when a buff provider is no longer buffing this receiver.
	/// </summary>
	void OnBuffProviderRemoved(BuffType buffType, IBuffProvider provider);
}
