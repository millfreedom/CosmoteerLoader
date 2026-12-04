namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Allows the implementing object to handle allocation and recycling of MultiMediaEffectNodes.
/// </summary>
internal interface IMediaEffectCache
{
	/// <summary>
	/// Allocates a MultiMediaEffectNode with the specified rules.
	/// It should be already parented to the correct scene node.
	/// </summary>
	MultiMediaEffectNode Alloc(MultiMediaEffectRules rules);

	/// <summary>
	/// Recycles the specified MultiMediaEffectNode for later reuse.
	/// </summary>
	void Recycle(MultiMediaEffectNode node);
}
