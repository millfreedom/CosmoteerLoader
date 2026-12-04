using Halfling;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for an effect that displays a quad over a ship tile.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TileQuad")]
internal class TileQuadEffectRules : BaseQuadEffectRules
{
	/// <summary>
	/// The value to inflate the quad's rect by. 
	/// </summary>
	[Serialize(Optional = true)]
	public float Inflate;

	/// <summary>
	/// The depth coordinate of the quad.
	/// </summary>
	[Serialize(Optional = true)]
	public float Z;

	/// <summary>
	/// The color range to sample by the intensity.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<Color> ColorOverIntensity = Color.White;

	/// <summary>
	/// The color range to sample by the fade value.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<Color> ColorOverFade = new Range<Color>(Color.TransparentWhite, Color.White);

	/// <summary>
	/// Whether to keep the quad rotationally aligned with the world-axes instead of the ship.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DisableQuadRotation;

	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		TileQuadEffect effect = new TileQuadEffect(this, parameters);
		effect.Node = node;
		return effect;
	}
}
