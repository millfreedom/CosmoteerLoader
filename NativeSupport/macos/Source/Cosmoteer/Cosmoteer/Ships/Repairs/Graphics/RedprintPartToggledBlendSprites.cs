using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Parts.Graphics;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Repairs.Graphics;

internal class RedprintPartToggledBlendSprites : DestroyedPartComponent, IGeometryRefreshable
{
	private ManagedShipQuad? _quad;

	private uint _situationCode;

	private readonly IPartComponentToggle?[] _toggles;

	public new BlueprintPartToggledBlendSpritesRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BlueprintPartToggledBlendSpritesRules>(base.Rules);
		}
	}

	public RedprintPartToggledBlendSprites(BlueprintPartToggledBlendSpritesRules rules)
		: base(rules)
	{
		_toggles = new IPartComponentToggle[rules.SituationToggles.Length];
	}

	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		if (_quad == null)
		{
			CreateQuad();
		}
		_situationCode = PartToggledBlendSpritesRules.CalculateSituationCode(_toggles);
		UpdateSprite();
	}

	protected override void OnAddedToPart(DestroyedPart part)
	{
		for (int i = 0; i < _toggles.Length; i++)
		{
			_toggles[i] = part.GetComponent<IPartComponentToggle>(Rules.SituationToggles[i]);
			_toggles[i].ToggleChanged += OnToggleChanged;
		}
	}

	protected override void OnRemovedFromPart(DestroyedPart part)
	{
		for (int i = 0; i < _toggles.Length; i++)
		{
			_toggles[i].ToggleChanged -= OnToggleChanged;
			_toggles[i] = null;
		}
	}

	protected override void OnPartAttached()
	{
		RedprintRenderer rr = Ship.OptionalRedprintRenderer;
		if (rr != null)
		{
			CreateQuad();
			rr.RegisterGeometryRefresh(this);
		}
	}

	protected override void OnPartDetaching()
	{
		Ship.OptionalRedprintRenderer?.UnregisterGeometryRefresh(this);
		ClearQuad();
	}

	private void OnToggleChanged(object? sender, EventArgs e)
	{
		_situationCode = PartToggledBlendSpritesRules.CalculateSituationCode(_toggles);
		UpdateSprite();
	}

	private void CreateQuad()
	{
		Vector2 loc = Part.TransformPointFromRules(Rules.Location);
		float shipScale = Ship.WorldUniformScale;
		_quad = new ManagedShipQuad(Ship.RedprintRenderer.PartQuads, null, 0, flipU: false, loc, Vector2.Zero, Direction.Zero, shipScale, Color.White, 0f, 1f, Part.Sim?.Clock);
	}

	private void ClearQuad()
	{
		if (_quad != null)
		{
			_quad.Sprite = null;
			_quad = null;
		}
	}

	private void UpdateSprite()
	{
		_quad?.SetSprite(Rules.GetUnambiguousSprite(_situationCode).GetAtlasSpriteForDamage(0f), Part.Sim?.Clock);
	}
}
