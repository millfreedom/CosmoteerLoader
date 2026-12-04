using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.Overlays;
using Halfling.Graphics;
using Halfling.Input;
using Halfling.Serialization;
using Halfling.Windows;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for a particular part button that gives the part a target.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartTargeterGuiRules
{
	[Serialize]
	public ID<PartTargeterGuiRules> TargeterID;

	[Serialize(Optional = true)]
	public KeyString? ButtonTextKey;

	[Serialize(Optional = true)]
	public KeyString? ButtonToolTipKey;

	[Serialize(Optional = true)]
	public ISprite? ButtonSprite;

	[Serialize(Optional = true)]
	public bool HasCancelButton = true;

	[Serialize(Optional = true)]
	public KeyString? CancelButtonTextKey;

	[Serialize(Optional = true)]
	public KeyString? CancelButtonToolTipKey;

	[Serialize(Optional = true)]
	public ISprite? CancelButtonSprite;

	[Serialize(Optional = true)]
	public Cursor? Cursor;

	[Serialize(Optional = true)]
	public Cursor? TargetObjectCursor;

	[Serialize(Optional = true)]
	public NineSlice? OverrideTentativeTargetNineSlice;

	[Serialize(Optional = true)]
	public CircleRenderer? OverrideTentativeTargetCircle;

	[Serialize(Optional = true)]
	public CappedLine? TentativeTargetLine;

	[Serialize(Optional = true)]
	public ViKey[]? DefaultHotkey;

	[Serialize(Optional = true)]
	public ViKey[]? DefaultCancelHotkey;

	[Serialize(Optional = true)]
	public int SortOrder;

	[Serialize(Optional = true)]
	public bool ShowWithShipCommands;

	[Serialize(Optional = true)]
	public PartTargeterTypes TargetTypes = PartTargeterTypes.Ships | PartTargeterTypes.Parts;

	[Serialize(Optional = true)]
	public ID<PartCategory>[]? TargetPartCategories;

	[Serialize(Optional = true)]
	public bool AllowAppend = true;

	[Serialize(Optional = true)]
	public bool AllowSameShipTarget = true;
}
