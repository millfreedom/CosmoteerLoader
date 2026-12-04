using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Gui.Quick;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Effects;

/// <summary>
/// A part sub-component that performs hit and media effects when the part is destroyed.
/// </summary>
internal class PartDeathEffects : OperationalChainablePartComponent
{
	private IPartComponentValue? _factorMediaEffectsWith;

	private IPartComponentValue? _factorHitEffectsWith;

	private Time _spawnedAt;

	/// <summary>
	/// Gets the rules for this PartDeathEffects.
	/// </summary>
	public new PartDeathEffectsRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartDeathEffectsRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new PartDeathEffects.
	/// </summary>
	public PartDeathEffects(PartDeathEffectsRules rules)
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
	protected sealed override void OnAddedToPart3(Part part)
	{
		if (Rules.FactorMediaEffectsWith.HasValue)
		{
			_factorMediaEffectsWith = part.GetComponent<IPartComponentValue>(Rules.FactorMediaEffectsWith.Value);
		}
		if (Rules.FactorHitEffectsWith.HasValue)
		{
			_factorHitEffectsWith = part.GetComponent<IPartComponentValue>(Rules.FactorHitEffectsWith.Value);
		}
		part.Destroying += OnDestroying;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		_factorMediaEffectsWith = null;
		_factorHitEffectsWith = null;
		part.Destroying -= OnDestroying;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		_spawnedAt = Sim.LogicalTime;
	}

	/// <summary>
	/// Called when the part has been destroyed.
	/// </summary>
	private void OnDestroying(object? sender, EventArgs e)
	{
		if (!IsOperational)
		{
			return;
		}
		bool salvaged = (Part.Flags & PartFlags.Salvaged) != 0;
		if (Rules.WhenSalvaged == salvaged && ((Part.Flags & PartFlags.SpawnedFromDestroyed) == 0 || !(Sim.LogicalTime <= _spawnedAt + Rules.SuppressWhenSpawnedFromDestroyedTime)))
		{
			float hitScale = Rules.HitEffectsFactor.GetValue(Part, 1f);
			if (_factorHitEffectsWith != null)
			{
				hitScale *= _factorHitEffectsWith.Value;
			}
			DoHitEffects(Rules.HitEffects, hitScale);
			float mediaIntensity = Rules.MediaEffectsFactor.GetValue(Part, 1f);
			if (_factorMediaEffectsWith != null)
			{
				mediaIntensity *= _factorMediaEffectsWith.Value;
			}
			PlayOneShotMediaEffects(Rules.MediaEffects, mediaIntensity);
		}
	}
}
