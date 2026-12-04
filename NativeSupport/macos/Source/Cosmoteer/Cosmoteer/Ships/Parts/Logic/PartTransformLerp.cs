using System;
using System.Runtime.CompilerServices;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Logic;

internal class PartTransformLerp : OperationalChainablePartComponent
{
	private IPartComponentValue? _valueFrom;

	private Vector2 _curLoc;

	private Direction _curRot;

	/// <summary>
	/// Gets the rules for this PartTransformLerp
	/// </summary>
	public new PartTransformLerpRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTransformLerpRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new PartTransformLerp.
	/// </summary>
	public PartTransformLerp(PartTransformLerpRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		_valueFrom = part.GetComponent<IPartComponentValue>(Rules.ValueFrom);
		_valueFrom.ValueChanged += OnValueChanged;
		OnValueChanged(null, null);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		_valueFrom.ValueChanged -= OnValueChanged;
		_valueFrom = null;
	}

	/// <summary>
	/// Called when the amount has changed which might cause a trigger.
	/// </summary>
	private void OnValueChanged(object? sender, EventArgs? e)
	{
		UpdatedCurPosAndRot();
		InvalidateTransform();
	}

	protected override void OnAttachedLocationChanged(object? sender, EventArgs e)
	{
		UpdatedCurPosAndRot();
		InvalidateLocation();
	}

	protected override void OnAttachedRotationChanged(object? sender, EventArgs e)
	{
		UpdatedCurPosAndRot();
		InvalidateTransform();
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		UpdatedCurPosAndRot();
		InvalidateTransform();
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		InvalidateTransform();
	}

	private void UpdatedCurPosAndRot()
	{
		float lerpValue = _valueFrom.Value;
		Direction baseRot = base.GetRulesRotation();
		_curRot = baseRot + (float)Direction.Lerp(Rules.StartRotation, Rules.EndRotation, lerpValue);
		_curLoc = base.GetRulesLocation() + Vector2.Lerp(in Rules.StartLocation, in Rules.EndLocation, lerpValue).RotateAroundOrigin(baseRot);
	}

	private void InvalidateTransform()
	{
		InvalidateLocation();
		InvalidateRotation();
	}

	/// <summary>
	/// Called when necessary to recalculate the ship-relative location of this component.
	/// </summary>
	protected override Vector2 GetRulesLocation()
	{
		if (IsOperational)
		{
			return _curLoc;
		}
		return base.GetRulesLocation();
	}

	/// <summary>
	/// Called when necessary to recalculate the ship-relative location of this component.
	/// </summary>
	protected override Direction GetRulesRotation()
	{
		if (IsOperational)
		{
			return _curRot;
		}
		return base.GetRulesRotation();
	}
}
