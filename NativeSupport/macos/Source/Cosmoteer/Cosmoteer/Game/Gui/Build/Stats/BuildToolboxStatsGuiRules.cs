using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// Rules for displaying ship stats in the <see cref="T:Cosmoteer.Game.Gui.Build.BuildToolbox" /> GUI.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class BuildToolboxStatsGuiRules : IStatBarDefaults, ICommonStatGuiDefaults
{
	[Serialize]
	public Dictionary<ID<StatToggleButtonRules>, StatToggleButtonRules> StatToggleButtons;

	[Serialize]
	public ImageListItem DefaultStatToggleButton;

	[Serialize]
	public ID<StatToggleButtonRules> DirectionChooserToggleButtonID;

	[Serialize]
	public ID<StatToggleButtonRules> ValueStatToggleButtonID;

	[Serialize]
	public ID<StatToggleButtonRules> MassStatToggleButtonID;

	[Serialize]
	public ID<StatToggleButtonRules> CenterOfMassToggleButtonID;

	[Serialize]
	public ID<StatToggleButtonRules> CoordinatesStatToggleButtonID;

	[Serialize]
	public ID<StatToggleButtonRules> FtlStatToggleButtonID;

	[Serialize]
	public ID<StatToggleButtonRules> CommandPointsStatToggleButtonID;

	[Serialize]
	public float MaxToggleContainerWidth;

	[Serialize]
	public Label DefaultStatLabel;

	[Serialize]
	public ISprite StatBarSegmentSprite;

	[Serialize]
	public Range<Color> StatBarColorLerp;

	[Serialize]
	public ISprite FtlStatSprite;

	[Serialize]
	public ISprite CommandPointsSprite;

	[Serialize]
	public Color CommandPointsSufficientColor;

	[Serialize]
	public Color CommandPointsInsufficientColor;

	[Serialize]
	public ToggledShipStatWidgetRules[] StatWidgets { get; set; }

	Label ICommonStatGuiDefaults.ValueLabel => DefaultStatLabel;

	ISprite IStatBarDefaults.SegmentSprite => StatBarSegmentSprite;

	Range<Color> IStatBarDefaults.ColorLerp => StatBarColorLerp;
}
