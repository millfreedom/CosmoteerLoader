using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling.Graphics;
using Halfling.Input;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for a particular part trigger that can be activated by the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartTriggerGuiRules
{
	[Serialize]
	public ID<PartTriggerGuiRules> TriggerID;

	[Serialize(Optional = true)]
	public ViKey[]? DefaultHotkey;

	[Serialize(Optional = true)]
	public KeyString? ButtonTextKey;

	[Serialize(Optional = true)]
	public KeyString? ButtonToolTipKey;

	[Serialize(Optional = true)]
	public ISprite? ButtonSprite;

	[Serialize(Optional = true)]
	public int SortOrder;

	[Serialize(Optional = true)]
	public bool ShowWithShipCommands;

	[Serialize(Optional = true)]
	public bool OnlyOne;
}
