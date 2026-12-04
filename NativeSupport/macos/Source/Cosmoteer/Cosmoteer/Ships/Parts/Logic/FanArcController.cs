using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that modifies the rotation of other components to create a "fan" pointing in the direction of a target.
/// </summary>
internal class FanArcController : OperationalChainablePartComponent
{
	private Weapon? _targetFrom;

	private ChainablePartComponent[]? _fanComponents;

	private readonly Dictionary<ChainablePartComponent, Angle> _rotOffsets = new Dictionary<ChainablePartComponent, Angle>();

	private Angle _prevArc;

	/// <summary>
	/// Gets the rules for this FanArcController component.
	/// </summary>
	public new FanArcControllerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<FanArcControllerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new FanArcController component.
	/// </summary>
	public FanArcController(FanArcControllerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		if (_fanComponents != null)
		{
			for (int i = 0; i < _fanComponents.Length; i++)
			{
				PartDebugger.DoExpandableComponentGui(gui, _fanComponents[i], $"#{i}");
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		_targetFrom = part.GetComponent<Weapon>(Rules.GetTargetFrom);
		_fanComponents = new ChainablePartComponent[Rules.FanComponents.Length];
		for (int i = 0; i < _fanComponents.Length; i++)
		{
			ChainablePartComponent c = part.GetComponent<ChainablePartComponent>(Rules.FanComponents[i]);
			_fanComponents[i] = c;
			_rotOffsets.Add(c, Angle.Zero);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		_targetFrom = null;
		_fanComponents = null;
		_rotOffsets.Clear();
		_prevArc = Angle.Zero;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		Ship.Parts.RegisterFixedUpdateCallback(17, OnUpdateFan);
		OnUpdateFan(null, null);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		Ship.Parts.UnregisterFixedUpdateCallback(17, OnUpdateFan);
	}

	/// <summary>
	/// Called every frame while operational to update the toggle state of this DistanceThreshold.
	/// </summary>
	private void OnUpdateFan(FixedUpdater? fixedUpdater, SceneRoot? root)
	{
		Ship target = _targetFrom.GetShipTarget(checkRange: false, checkProhibited: false);
		Angle arc;
		if (target != null)
		{
			arc = target.Parts.GetDetWorldConvexHullTangents(DetWorldLocation)?.Width ?? Angle.ThreeSixty;
			arc = Mathx.Clamp((float)arc * Rules.ArcSizeFactor, Rules.MinArc.GetValue(Part, 1f), Rules.MaxArc.GetValue(Part, 1f));
		}
		else
		{
			arc = Rules.DefaultArc.GetValue(Part, 1f);
		}
		if (arc != _prevArc)
		{
			Angle start = (0f - (float)arc) / 2f;
			Angle deltaAngle = (float)arc / (float)(_fanComponents.Length - 1);
			for (int i = 0; i < _fanComponents.Length; i++)
			{
				_rotOffsets[_fanComponents[i]] = (float)start + (float)i * (float)deltaAngle;
			}
			_prevArc = arc;
			InvalidateRotation();
		}
	}

	/// <summary>
	/// Returns the rotation which the specified child component should use as its parent rotation when calculating its own rotation.
	/// </summary>
	protected override Direction GetParentRulesRotationForChild(ChainablePartComponent child)
	{
		if (_rotOffsets.TryGetValue(child, out var offset))
		{
			return RulesRotation + offset;
		}
		throw new InvalidOperationException("Fan component must be chained to the FanArcController.");
	}
}
