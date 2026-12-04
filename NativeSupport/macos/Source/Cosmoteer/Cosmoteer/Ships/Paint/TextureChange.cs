using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Paint;

/// <summary>
/// Stores information about a particular texture to be changed on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct TextureChange(ID<RoofTexture>? FromTexture, ID<RoofTexture>? ToTexture)
{
	[Serialize]
	public ID<RoofTexture>? FromTexture = FromTexture;

	[Serialize]
	public ID<RoofTexture>? ToTexture = ToTexture;

	/// <summary>
	/// Returns the reverse of this TextureChange.
	/// </summary>
	public readonly TextureChange Reverse()
	{
		return new TextureChange(ToTexture, FromTexture);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out ID<RoofTexture>? FromTexture, out ID<RoofTexture>? ToTexture)
	{
		FromTexture = this.FromTexture;
		ToTexture = this.ToTexture;
	}
}
