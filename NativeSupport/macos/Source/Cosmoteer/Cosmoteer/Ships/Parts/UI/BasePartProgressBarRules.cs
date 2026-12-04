using Cosmoteer.Data;
using Halfling;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.UI.BasePartProgressBar" /> derived components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.UI.BasePartProgressBar" />)
/// </summary>
internal abstract class BasePartProgressBarRules : OperationalPartComponentRules
{
	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentValue" /> component to use as the current bar value.
	/// </summary>
	[Serialize]
	public ID<PartComponentRules> ShowProgressFor;

	[Serialize(Optional = true)]
	public float Height = 5f;

	/// <summary>
	/// Whether to invert the displayed progress value.
	/// </summary>
	[Serialize(Optional = true)]
	public bool Invert;

	[Serialize(Optional = true)]
	public Range<ModifiableFloat> ValueRange = new Range<ModifiableFloat>(0f, 1f);
}
