using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// A component of BlueprintPart that renders a custom blueprint by calling the DrawBlueprint() method of its PartComponentRules object.
/// </summary>
internal class RulesRenderedCustomBlueprint : BaseBlueprintPartGraphicsComponent, ICustomBlueprintRenderer
{
	/// <summary>
	/// Creates a new RulesRenderedCustomBlueprint component.
	/// </summary>
	public RulesRenderedCustomBlueprint(PartComponentRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Draws the custom blueprints.
	/// </summary>
	public void DrawCustomBlueprint(Color colorScale)
	{
		PartComponentRules rules = Rules;
		PartComponentRules.DrawBlueprintData data = new PartComponentRules.DrawBlueprintData
		{
			PartRules = Part.Rules,
			Ship = Ship,
			TopLeft = Part.Location,
			Radians = (float)Part.Rotation * ((float)Math.PI / 2f),
			Rotation = Part.Rotation,
			FlipX = Part.FlipX,
			IsValid = Part.IsValid,
			IsAtCursor = false,
			GetPartAt = (IntVector2 loc, PartRectType prt) => Ship.BlueprintParts[loc, prt],
			GetToggleMode = _GetToggleMode
		};
		rules.DrawBlueprint(in data);
		int? _GetToggleMode(ID<PartToggleGuiRules> id)
		{
			(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(Part), id);
			return Ship.Metadata.PartUIToggleStates.Get(key, blueprintMode: true);
		}
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be created.
	/// </summary>
	protected override void CreateGraphics()
	{
		Ship.BlueprintRenderer.AddCustomBlueprintRenderer(this);
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be destroyed.
	/// </summary>
	protected override void DestroyGraphics()
	{
		Ship.BlueprintRenderer.RemoveCustomBlueprintRenderer(this);
	}
}
