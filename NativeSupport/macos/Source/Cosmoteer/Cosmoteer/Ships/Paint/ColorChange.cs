using System.Runtime.CompilerServices;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Paint;

/// <summary>
/// Stores information about a particular color to be changed on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct ColorChange(Color FromColor, Color ToColor)
{
	[Serialize]
	public Color FromColor = FromColor;

	[Serialize]
	public Color ToColor = ToColor;

	/// <summary>
	/// Returns the reverse of this ColorChange.
	/// </summary>
	public readonly ColorChange Reverse()
	{
		return new ColorChange(ToColor, FromColor);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out Color FromColor, out Color ToColor)
	{
		FromColor = this.FromColor;
		ToColor = this.ToColor;
	}
}
