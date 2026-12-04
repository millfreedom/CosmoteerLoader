using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Input;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for a particular choice in a part toggle setting.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartToggleChoice
{
	[Serialize]
	public ID<PartToggleChoice> ChoiceID;

	[Serialize(Optional = true)]
	public KeyString? ButtonTextKey;

	[Serialize(Optional = true)]
	public KeyString? ButtonToolTipKey;

	[Serialize(Optional = true)]
	public ISprite? ButtonSprite;

	[Serialize(Optional = true)]
	public ViKey[]? DefaultHotkey;

	[Serialize(Optional = true)]
	public bool AllowHotkeyRevert;

	[Serialize(Optional = true)]
	public bool CreateHotkey = true;

	[Serialize(Optional = true)]
	public int? Mode;

	[Serialize(Optional = true)]
	public ISoundEffect? SelectedSound;

	public int ModeNum;
}
