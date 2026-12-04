using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Stores rules for a part UI progress bar component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ProgressBar")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartProgressBarRules : BasePartProgressBarRules
{
	[Serialize(Optional = true)]
	public Color LowColor = Color.Gray;

	[Serialize(Optional = true)]
	public Color HighColor = Color.Gray;

	[Serialize(Optional = true)]
	public Color FullColor = Color.White;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartProgressBar(this);
	}
}
