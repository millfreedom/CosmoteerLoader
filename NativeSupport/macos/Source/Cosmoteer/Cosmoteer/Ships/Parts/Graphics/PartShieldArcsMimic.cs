using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Graphics;

internal class PartShieldArcsMimic : OperationalChainablePartComponent
{
	private ArcShield? _shield;

	private IPartComponentValue? _intensitySource;

	private IPartComponentValue? _redSource;

	private readonly List<MultiMediaEffectNode> _effectNodes = new List<MultiMediaEffectNode>();

	private readonly List<ArcEffectUpdateData> _cachedUpdateData = new List<ArcEffectUpdateData>();

	private Time _cachedDataPlayingSince;

	public new PartShieldArcsMimicRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartShieldArcsMimicRules>(base.Rules);
		}
	}

	public PartShieldArcsMimic(PartShieldArcsMimicRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart3(Part part)
	{
		_shield = part.GetComponent<ArcShield>(Rules.Shield);
		_shield.ArcEffectsUpdated += OnArcEffectsUpdated;
		ID<PartComponentRules>? factorMediaEffectsIntensityWith = Rules.FactorMediaEffectsIntensityWith;
		if (factorMediaEffectsIntensityWith.HasValue)
		{
			ID<PartComponentRules> id = factorMediaEffectsIntensityWith.GetValueOrDefault();
			_intensitySource = part.GetComponent<IPartComponentValue>(id);
		}
		factorMediaEffectsIntensityWith = Rules.FactorRedVertexColorWith;
		if (factorMediaEffectsIntensityWith.HasValue)
		{
			ID<PartComponentRules> id2 = factorMediaEffectsIntensityWith.GetValueOrDefault();
			_redSource = part.GetComponent<IPartComponentValue>(id2);
		}
	}

	protected override void OnRemovedFromPart3(Part part)
	{
		_shield.ArcEffectsUpdated -= OnArcEffectsUpdated;
		_shield = null;
		_intensitySource = null;
		_redSource = null;
	}

	protected override void OnOperational()
	{
		Sim.EnqueueNonDeterministic(UpdateEffects);
		if (_intensitySource != null)
		{
			_intensitySource.ValueChanged += OnIntensityChanged;
		}
		if (_redSource != null)
		{
			_redSource.ValueChanged += OnRedChanged;
		}
		ShipInViewMonitor.Subscribe(Ship, OnShipInViewChanged);
	}

	protected override void OnNonOperational()
	{
		ShipInViewMonitor.Unsubscribe(Ship, OnShipInViewChanged);
		if (_intensitySource != null)
		{
			_intensitySource.ValueChanged -= OnIntensityChanged;
		}
		if (_redSource != null)
		{
			_redSource.ValueChanged -= OnRedChanged;
		}
		Sim.EnqueueNonDeterministic(() =>
		{
			foreach (MultiMediaEffectNode current in _effectNodes)
			{
				current.EndContinuous();
			}
			_effectNodes.Clear();
		});
	}

	private void OnArcEffectsUpdated(object? sender, ArcEffectUpdateArgs e)
	{
		_cachedUpdateData.Clear();
		_cachedUpdateData.AddRange(e.Arcs);
		_cachedDataPlayingSince = (e.WasImmediate ? Time.MinValue : e.MediaPlayingSince);
		if (IsOperational)
		{
			UpdateEffects(e.WasImmediate);
		}
	}

	private void UpdateEffects()
	{
		UpdateEffects(immediate: false);
	}

	private void UpdateEffects(bool immediate)
	{
		if (!IsOperational || !Ship.IsInView)
		{
			foreach (MultiMediaEffectNode node in _effectNodes)
			{
				node.EndContinuous(!Ship.IsInView);
			}
			_effectNodes.Clear();
			return;
		}
		for (int i = 0; i < _cachedUpdateData.Count; i++)
		{
			ArcEffectUpdateData data = _cachedUpdateData[i];
			Vector2 location = ShipLocation + data.LocationOffset;
			MultiMediaEffectNode node2;
			if (i >= _effectNodes.Count)
			{
				node2 = MultiMediaEffectNode.Alloc(Rules.ContinuousEffects, Ship, location, data.Rotation, Ship.WorldUniformScale);
				_effectNodes.Add(node2);
			}
			else
			{
				node2 = _effectNodes[i];
				node2.Location = location;
				node2.Rotation = data.Rotation;
			}
			node2.Parameters.SetBuffs(Part.Buffs);
			node2.Parameters.Intensity = _intensitySource?.Value ?? 1f;
			if (_redSource != null)
			{
				node2.Parameters.Color = new Color(_redSource?.Value ?? node2.Parameters.Color.R, node2.Parameters.Color.G, node2.Parameters.Color.B, node2.Parameters.Color.A);
			}
			node2.Parameters.ArcFactor = data.ArcFactor;
			if (!node2.IsPlayingContinuously)
			{
				if (Rules.MimicFadeInStartTime | immediate)
				{
					node2.PlayContinuous(_cachedDataPlayingSince);
				}
				else
				{
					node2.PlayContinuous();
				}
			}
		}
		for (int j = _cachedUpdateData.Count; j < _effectNodes.Count; j++)
		{
			_effectNodes[j].EndContinuous(immediate: true);
		}
		_effectNodes.RemoveRange(_cachedUpdateData.Count, _effectNodes.Count - _cachedUpdateData.Count);
	}

	private void OnIntensityChanged(object? sender, EventArgs e)
	{
		foreach (MultiMediaEffectNode effectNode in _effectNodes)
		{
			effectNode.Parameters.Intensity = _intensitySource.Value;
		}
	}

	private void OnRedChanged(object? sender, EventArgs e)
	{
		foreach (MultiMediaEffectNode effectNode in _effectNodes)
		{
			effectNode.Parameters.Color = new Color(_redSource?.Value ?? effectNode.Parameters.Color.R, effectNode.Parameters.Color.G, effectNode.Parameters.Color.B, effectNode.Parameters.Color.A);
		}
	}

	private void OnShipInViewChanged(Ship _, bool __)
	{
		UpdateEffects(immediate: true);
	}
}
