using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Graphics;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Blueprints.Graphics;

internal class BlueprintPartToggledBlendSprites : BaseBlueprintPartGraphicsComponent, IGeometryRefreshable
{
	private ManagedShipQuad? _validQuad;

	private ManagedShipQuad? _invalidQuad;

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

	public BlueprintPartToggledBlendSprites(BlueprintPartToggledBlendSpritesRules rules)
		: base(rules)
	{
		_toggles = new IPartComponentToggle[rules.SituationToggles.Length];
	}

	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		_situationCode = PartToggledBlendSpritesRules.CalculateSituationCode(_toggles);
		UpdateSprites();
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		for (int i = 0; i < _toggles.Length; i++)
		{
			_toggles[i] = part.GetComponent<IPartComponentToggle>(Rules.SituationToggles[i]);
			_toggles[i].ToggleChanged += OnToggleChanged;
		}
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		for (int i = 0; i < _toggles.Length; i++)
		{
			_toggles[i].ToggleChanged -= OnToggleChanged;
			_toggles[i] = null;
		}
	}

	protected override void CreateGraphics()
	{
		CreateQuads();
		Ship.BlueprintRenderer.RegisterGeometryRefresh(this);
		Part.IsValidChanged += OnPartValidityChanged;
	}

	protected override void DestroyGraphics()
	{
		Part.IsValidChanged -= OnPartValidityChanged;
		Ship.BlueprintRenderer.UnregisterGeometryRefresh(this);
		ClearQuads();
	}

	private void OnToggleChanged(object? sender, EventArgs e)
	{
		_situationCode = PartToggledBlendSpritesRules.CalculateSituationCode(_toggles);
		UpdateSprites();
	}

	private void OnPartValidityChanged(object? sender, EventArgs e)
	{
		UpdateSprites();
	}

	private void CreateQuads()
	{
		Vector2 loc = Part.TransformPointFromRules(Rules.Location);
		float shipScale = Ship.WorldUniformScale;
		_validQuad = _Create(Ship.BlueprintRenderer.PartQuads2);
		_invalidQuad = _Create(Ship.BlueprintRenderer.InvalidPartQuads2);
		ManagedShipQuad _Create(AtlasQuadManager layer)
		{
			return new ManagedShipQuad(layer, null, 0, flipU: false, loc, Vector2.Zero, Direction.Zero, shipScale, Color.White, 0f, 1f, Part.Sim?.Clock);
		}
	}

	private void ClearQuads()
	{
		if (_validQuad != null)
		{
			_validQuad.Sprite = null;
			_validQuad = null;
		}
		if (_invalidQuad != null)
		{
			_invalidQuad.Sprite = null;
			_invalidQuad = null;
		}
	}

	private void UpdateSprites()
	{
		if (_validQuad != null)
		{
			UpdateQuad(_validQuad, showWhenValid: true);
		}
		if (_invalidQuad != null)
		{
			UpdateQuad(_invalidQuad, showWhenValid: false);
		}
	}

	private void UpdateQuad(ManagedShipQuad quad, bool showWhenValid)
	{
		if (Part.IsValid != showWhenValid)
		{
			quad.Sprite = null;
		}
		else
		{
			quad.SetSprite(Rules.GetUnambiguousSprite(_situationCode).GetAtlasSpriteForDamage(0f), Part.Sim?.Clock);
		}
	}
}
