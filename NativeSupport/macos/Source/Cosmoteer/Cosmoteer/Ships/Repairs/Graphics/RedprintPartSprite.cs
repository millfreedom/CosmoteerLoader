using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Repairs.Graphics;

/// <summary>
/// A component of DestroyedPart that renders a single "redprint" sprite.
/// </summary>
internal class RedprintPartSprite : DestroyedPartComponent, IGeometryRefreshable
{
	private ManagedShipQuad? _quad;

	/// <summary>
	/// Gets the rules for this RedprintPartSprite.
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
	/// Creates a new RedprintPartSprite component.
	/// </summary>
	public RedprintPartSprite(BlueprintPartSpriteRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		OnPartAttached();
	}

	/// <summary>
	/// Called when this component's destroyed part has been added to a ship.
	/// </summary>
	protected override void OnPartAttached()
	{
		RedprintRenderer rr = Ship.OptionalRedprintRenderer;
		if (rr != null && HasValidToggleMode())
		{
			_quad = new ManagedShipQuad(rr.PartQuads, Rules.AtlasSprite, 0, Part.FlipX, (Vector2)Part.Location + (Vector2)Part.Size / 2f, Vector2.Zero, Part.Direction, Ship.WorldUniformScale, Color.White, 0f, 1f, Part.Sim?.Clock);
		}
	}

	/// <summary>
	/// Called when this component's destroyed part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching()
	{
		if (_quad != null)
		{
			_quad.Sprite = null;
			_quad = null;
		}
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
		int mode = Ship.Metadata.PartUIToggleStates.Get(key) ?? Part.Rules.UIToggleComponentsByID[Rules.ShowOnlyInToggleMode.Value.ToggleID].Default;
		return mode == Rules.ShowOnlyInToggleMode.Value.Mode;
	}
}
