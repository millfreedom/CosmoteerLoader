using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.UI.PartSegmentedProgressBar" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.UI.PartSegmentedProgressBar" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SegmentedProgressBar")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartSegmentedProgressBarRules : BasePartProgressBarRules
{
	/// <summary>
	/// The number of equally sized segments the bar will be split into.
	/// </summary>
	[Serialize]
	public ModifiableInt SegmentCount;

	/// <summary>
	/// Whether the progress bar colors will be calculated per-segment, or for the whole bar.
	/// </summary>
	[Serialize(Optional = true)]
	public bool PerSegmentColor = true;

	[Serialize(Optional = true)]
	public Color LowColor = Color.Gray;

	[Serialize(Optional = true)]
	public Color HighColor = Color.Gray;

	[Serialize(Optional = true)]
	public Color FullColor = Color.White;

	public override PartComponent CreateComponent()
	{
		return new PartSegmentedProgressBar(this);
	}
}
