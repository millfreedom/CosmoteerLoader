using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Halfling.Graphics.Text;

/// <summary>
/// Describes a single font rendering pass.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class FontRenderPass
{
	/// <summary>
	/// Gets or sets the position offset of this pass relative to the pixel size of the font.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 SizeRelativeOffset { get; set; }

	/// <summary>
	/// Gets a modifiable list of effects to apply to the font during this render pass.
	/// The effects will be applied in the order in which they appear in this list.
	/// Adding or removing effects only has an effect on characters that have not yet been pre-rendered.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public List<IFontEffect> Effects { get; } = new List<IFontEffect>();
}
