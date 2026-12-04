using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part component that selects and renders a sprite based on the state of a set of <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentToggle" /> components.
/// </summary>
internal class PartToggledBlendSprites : OperationalChainablePartComponent
{
	private ManagedShipQuad? _quad;

	private uint _situationCode;

	private readonly IPartComponentToggle?[] _toggles;

	private IPartComponentColor? _getColorFrom;

	private bool _needsColorUpdate;

	public new PartToggledBlendSpritesRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartToggledBlendSpritesRules>(base.Rules);
		}
	}

	public PartToggledBlendSprites(PartToggledBlendSpritesRules rules)
		: base(rules)
	{
		_toggles = new IPartComponentToggle[rules.SituationToggles.Length];
	}

	protected override void OnAddedToPart3(Part part)
	{
		for (int i = 0; i < _toggles.Length; i++)
		{
			_toggles[i] = part.GetComponent<IPartComponentToggle>(Rules.SituationToggles[i]);
			_toggles[i].ToggleChanged += OnToggleChanged;
		}
		if (Rules.GetColorFrom.HasValue)
		{
			_getColorFrom = part.GetComponent<IPartComponentColor>(Rules.GetColorFrom.Value);
			_getColorFrom.ColorChanged += OnColorChanged;
		}
	}

	protected override void OnPartAttached()
	{
		if (Rules.GetColorFrom.HasValue)
		{
			Ship.Renderer.BeforeDraw += UpdateColor;
		}
	}

	protected override void OnPartDetaching()
	{
		if (Rules.GetColorFrom.HasValue)
		{
			Ship.Renderer.BeforeDraw -= UpdateColor;
		}
	}

	protected override void OnRemovedFromPart3(Part part)
	{
		for (int i = 0; i < _toggles.Length; i++)
		{
			_toggles[i].ToggleChanged -= OnToggleChanged;
			_toggles[i] = null;
		}
		if (_getColorFrom != null)
		{
			_getColorFrom.ColorChanged -= OnColorChanged;
			_getColorFrom = null;
		}
	}

	protected override void OnOperational()
	{
		Part.HealthChanged += OnPartHealthChanged;
		CreateQuad();
		UpdateSprite();
	}

	protected override void OnNonOperational()
	{
		ClearQuad();
		Part.HealthChanged -= OnPartHealthChanged;
	}

	protected override void OnLocationChanged()
	{
		if (_quad != null)
		{
			_quad.Location = ShipLocation;
		}
	}

	protected override void OnRotationChanged()
	{
		if (_quad != null)
		{
			_quad.Rotation = (Direction)ShipAngle;
		}
	}

	private void OnPartHealthChanged(Part arg1, int arg2, int arg3, int arg4, int arg5)
	{
		UpdateSprite();
	}

	private void OnToggleChanged(object? sender, EventArgs e)
	{
		_situationCode = PartToggledBlendSpritesRules.CalculateSituationCode(_toggles);
		UpdateSprite();
	}

	private void CreateQuad()
	{
		_quad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Layer), null, 0, flipU: false, ShipLocation, Vector2.Zero, (Direction)ShipAngle, Ship.WorldUniformScale, _getColorFrom?.Color ?? Color.White, Ship.Rules.RenderLayers[Rules.Layer].Inflate, 1f, Part.Sim?.Clock);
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
		UnambiguousToggledBlendSprites blendSprite = Rules.GetUnambiguousSprite(_situationCode);
		_quad?.SetSprite(blendSprite.GetAtlasSpriteForDamage(Part.DamageFraction), Part.Sim?.Clock);
	}

	private void OnColorChanged(object? _, EventArgs __)
	{
		if (_quad != null && _getColorFrom != null && !_needsColorUpdate)
		{
			_needsColorUpdate = true;
		}
	}

	private void UpdateColor(object? sender, DrawEventArgs e)
	{
		if (_quad != null && _getColorFrom != null && _needsColorUpdate)
		{
			_quad.Color = _getColorFrom.Color;
			_needsColorUpdate = false;
		}
	}
}
