using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Effects;

/// <summary>
/// A part sub-component that performs hit and media effects when triggered by another component.
/// </summary>
internal class PartTriggeredEffects : ChainablePartComponent
{
	private IComponentTriggerProvider? _trigger;

	private IPartComponentValue? _factorMediaEffectsWith;

	private IPartComponentValue? _factorHitEffectsWith;

	/// <summary>
	/// Gets the rules for this PartTriggeredEffects.
	/// </summary>
	public new PartTriggeredEffectsRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTriggeredEffectsRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new PartTriggeredEffects.
	/// </summary>
	public PartTriggeredEffects(PartTriggeredEffectsRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_factorMediaEffectsWith, "FactorMediaEffectsWith");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_factorHitEffectsWith, "FactorHitEffectsWith");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart2(Part part)
	{
		_trigger = Rules.Trigger.Get(Part);
		_trigger.Triggered += OnTriggered;
		if (Rules.FactorMediaEffectsWith.HasValue)
		{
			_factorMediaEffectsWith = part.GetComponent<IPartComponentValue>(Rules.FactorMediaEffectsWith.Value);
		}
		if (Rules.FactorHitEffectsWith.HasValue)
		{
			_factorHitEffectsWith = part.GetComponent<IPartComponentValue>(Rules.FactorHitEffectsWith.Value);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart2(Part part)
	{
		_trigger.Triggered -= OnTriggered;
		_trigger = null;
		_factorMediaEffectsWith = null;
		_factorHitEffectsWith = null;
	}

	/// <summary>
	/// Called when the effects have been triggered.
	/// </summary>
	private void OnTriggered(object? sender, EventArgs e)
	{
		if (Part == null)
		{
			return;
		}
		if (Rules.MediaEffectsRequireShipInView)
		{
			Ship? ship = Ship;
			if (ship == null || !ship.IsInView)
			{
				goto IL_00f2;
			}
		}
		float? maxMediaEffectsZoom = Rules.MaxMediaEffectsZoom;
		if (maxMediaEffectsZoom.HasValue)
		{
			float maxZoom = maxMediaEffectsZoom.GetValueOrDefault();
			if (!(Sim.Camera.WorldUniformScale <= maxZoom))
			{
				goto IL_00f2;
			}
		}
		float mediaIntensity = Rules.MediaEffectsFactor.GetValue(Part, 1f);
		if (_factorMediaEffectsWith != null)
		{
			mediaIntensity *= _factorMediaEffectsWith.Value;
		}
		maxMediaEffectsZoom = Rules.MinMediaEffectsIntensity;
		if (maxMediaEffectsZoom.HasValue)
		{
			float minIntensity = maxMediaEffectsZoom.GetValueOrDefault();
			if (!(mediaIntensity >= minIntensity))
			{
				goto IL_00f2;
			}
		}
		PlayOneShotMediaEffects(Rules.MediaEffects, mediaIntensity, Rules.AnchorMediaEffects);
		goto IL_00f2;
		IL_00f2:
		float hitScale = Rules.HitEffectsFactor.GetValue(Part, 1f);
		if (_factorHitEffectsWith != null)
		{
			hitScale *= _factorHitEffectsWith.Value;
		}
		DoHitEffects(Rules.HitEffects, hitScale);
	}
}
