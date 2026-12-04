using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Paint;

/// <summary>
/// Stores information about a specific decal to be added or removed.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct DecalInfo(int Layer, Decal Decal)
{
	[Serialize]
	public int Layer = Layer;

	[Serialize]
	public Decal Decal = Decal;

	[CompilerGenerated]
	public readonly void Deconstruct(out int Layer, out Decal Decal)
	{
		Layer = this.Layer;
		Decal = this.Decal;
	}
}
