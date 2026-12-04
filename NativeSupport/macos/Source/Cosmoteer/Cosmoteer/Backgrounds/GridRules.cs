using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// Stores rules for rendering a grid to the camera.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class GridRules
{
	[Serialize]
	public Color LineColor;

	[Serialize]
	public int DesiredLinesAcross;

	[Serialize]
	public int ResolutionIncrementFactor;

	[Serialize(Optional = true)]
	public float MinViewSize;
}
