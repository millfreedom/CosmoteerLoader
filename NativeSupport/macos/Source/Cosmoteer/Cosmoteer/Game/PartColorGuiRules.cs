using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for a particular part color setting that can be chosen using a color picker.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartColorGuiRules
{
	[Serialize]
	public ID<PartColorGuiRules> ColorID;

	[Serialize]
	public ISprite ColoredSprite;

	[Serialize(Optional = true)]
	public KeyString? ButtonTextKey;

	[Serialize(Optional = true)]
	public KeyString? ButtonToolTipKey;

	[Serialize(Optional = true)]
	public ISoundEffect? ColorChangeSound;

	[Serialize(Optional = true)]
	public bool AllowAlpha;

	[Serialize(Optional = true)]
	public Range<float> HueRange = new Range<float>(0f, Mathx.BitDecrement(360f));

	[Serialize(Optional = true)]
	public Range<float> SaturationRange = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public Range<float> ValueRange = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public Range<float> AlphaRange = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public int SortOrder;

	[Serialize(Optional = true)]
	public bool ShowWithShipCommands;

	[Serialize(Optional = true)]
	public bool ShowInEditor;
}
