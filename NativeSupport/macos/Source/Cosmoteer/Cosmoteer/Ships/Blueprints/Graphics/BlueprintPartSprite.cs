using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// A component of BlueprintPart that renders a single blueprint sprite.
/// </summary>
internal class BlueprintPartSprite : BaseBlueprintPartGraphicsComponent
{
	private ManagedShipQuad? _validQuad;

	private ManagedShipQuad? _invalidQuad;

	/// <summary>
	/// Gets the rules for this BlueprintPartSprite.
	/// </summary>
	public new BlueprintPartSpriteRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BlueprintPartSpriteRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new BlueprintPartSprite component.
	/// </summary>
	public BlueprintPartSprite(BlueprintPartSpriteRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Should be called when the PartUIToggleStates for this component's part have been changed.
	/// </summary>
	public override void OnPartUIToggleStatesChanged()
	{
		if (IsVisible)
		{
			RefreshSprites();
		}
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be created.
	/// </summary>
	protected override void CreateGraphics()
	{
		bool hasValidToggleMode = HasValidToggleMode();
		float shipScale = Ship.WorldUniformScale;
		_validQuad = new ManagedShipQuad(Ship.BlueprintRenderer.PartQuads1, (Part.IsValid & hasValidToggleMode) ? Rules.AtlasSprite : null, 0, Part.FlipX, (Vector2)Part.Location + (Vector2)Part.Size / 2f, Vector2.Zero, Part.Direction, shipScale, Color.White, 0f, 1f, Part.Sim?.Clock);
		_invalidQuad = new ManagedShipQuad(Ship.BlueprintRenderer.InvalidPartQuads1, (!Part.IsValid & hasValidToggleMode) ? Rules.AtlasSprite : null, 0, Part.FlipX, (Vector2)Part.Location + (Vector2)Part.Size / 2f, Vector2.Zero, Part.Direction, shipScale, Color.White, 0f, 1f, Part.Sim?.Clock);
		Part.IsValidChanged += OnPartValidityChanged;
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be destroyed.
	/// </summary>
	protected override void DestroyGraphics()
	{
		Part.IsValidChanged -= OnPartValidityChanged;
		_validQuad.Sprite = null;
		_validQuad = null;
		_invalidQuad.Sprite = null;
		_invalidQuad = null;
	}

	/// <summary>
	/// Called when the part's IsValid property has changed.
	/// </summary>
	private void OnPartValidityChanged(object? sender, EventArgs e)
	{
		RefreshSprites();
	}

	/// <summary>
	/// Refreshes the part sprites.
	/// </summary>
	private void RefreshSprites()
	{
		bool hasValidToggleMode = HasValidToggleMode();
		_validQuad.SetSprite((Part.IsValid & hasValidToggleMode) ? Rules.AtlasSprite : null, Part.Sim?.Clock);
		_invalidQuad.SetSprite((!Part.IsValid & hasValidToggleMode) ? Rules.AtlasSprite : null, Part.Sim?.Clock);
	}

	/// <summary>
	/// Returns whether this sprite's toggle mode currently lets the sprite be shown.
	/// </summary>
	private bool HasValidToggleMode()
	{
		if (!Rules.ShowOnlyInToggleMode.HasValue)
		{
			return true;
		}
		(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(Part), Rules.ShowOnlyInToggleMode.Value.ToggleID);
		int mode = Ship.Metadata.PartUIToggleStates.Get(key, blueprintMode: true) ?? Part.Rules.UIToggleComponentsByID[Rules.ShowOnlyInToggleMode.Value.ToggleID].Default;
		return mode == Rules.ShowOnlyInToggleMode.Value.Mode;
	}
}
