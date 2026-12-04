using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for a particular part setting that can be toggled between multiple choices.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartToggleGuiRules
{
	[Serialize]
	public ID<PartToggleGuiRules> ToggleID;

	[Serialize]
	public PartToggleGuiStyle Style;

	[Serialize(Optional = true)]
	public PartToggleDisplayOrder MultipleModesDisplayOrder;

	[Serialize]
	public PartToggleChoice[] Choices;

	[Serialize(Optional = true, AlternateAliases = new string[] { "DisabledToolTipKey" })]
	public KeyString? NoChoicesToolTipKey;

	[Serialize(Optional = true)]
	public KeyString? NonOperationalToolTipKey;

	[Serialize(Optional = true)]
	public int SortOrder;

	[Serialize(Optional = true)]
	public bool ShowWithShipCommands;

	[Serialize(Optional = true)]
	public bool ShowInEditor;

	[GenericConstructor]
	protected PartToggleGuiRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		for (int i = 0; i < Choices.Length; i++)
		{
			PartToggleChoice choice = Choices[i];
			choice.ModeNum = choice.Mode ?? i;
		}
	}
}
