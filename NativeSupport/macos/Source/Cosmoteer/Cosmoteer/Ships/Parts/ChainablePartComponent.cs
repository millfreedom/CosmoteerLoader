using System;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// The base class for part components that can be chained to other part components.
/// </summary>
internal abstract class ChainablePartComponent : PartComponent
{
	private volatile bool _hasRulesLoc;

	private volatile bool _hasRulesRot;

	/// <summary>
	/// Gets the rules for this attachable part component.
	/// </summary>
	public new ChainablePartComponentRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ChainablePartComponentRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the other part component, if any, to which this part component is chained.
	/// </summary>
	public ChainablePartComponent? ChainedComponent { get; private set; }

	/// <summary>
	/// Gets the rules-relative location of this part component.
	/// Sprites and other effects may be positioned relative to this location.
	/// </summary>
	public override Vector2 RulesLocation
	{
		get
		{
			if (_hasRulesLoc)
			{
				return field;
			}
			Vector2 loc = (field = GetRulesLocation());
			_hasRulesLoc = true;
			return loc;
		}
	}

	/// <summary>
	/// Gets the rules-relative rotation of this part component.
	/// Sprites and other effects may be positioned relative to this rotation.
	/// </summary>
	public override Direction RulesRotation
	{
		get
		{
			if (_hasRulesRot)
			{
				return field;
			}
			Direction rot = (field = GetRulesRotation());
			_hasRulesRot = true;
			return rot;
		}
	}

	/// <summary>
	/// Invoked when this part component's location has changed.
	/// </summary>
	public event EventHandler<EventArgs>? LocationChanged;

	/// <summary>
	/// Invoked when this part component's rotation has changed.
	/// </summary>
	public event EventHandler<EventArgs>? RotationChanged;

	/// <summary>
	/// Initializes a new ChainablePartComponent.
	/// </summary>
	protected ChainablePartComponent(ChainablePartComponentRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, ChainedComponent, "ChainedTo");
		gui.Label($"<white>Location:</white> {RulesLocation}");
		gui.Label($"<white>Rotation:</white> {RulesRotation}");
		App.Dev.DrawLine(new Segment(WorldLocation, WorldLocation + Vector2.FromAngle(WorldDirection) * 2f), Color.White, Sim.Viewport.WorldToViewportTransform);
		App.Dev.DrawCircle(new Circle(WorldLocation, 0.25f), Color.White, Sim.Viewport.WorldToViewportTransform);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		if (Rules.ChainedTo.HasValue)
		{
			ChainedComponent = part.GetComponent<ChainablePartComponent>(Rules.ChainedTo.Value);
			ChainedComponent.LocationChanged += OnAttachedLocationChanged;
			ChainedComponent.RotationChanged += OnAttachedRotationChanged;
			InvalidateLocation();
			InvalidateRotation();
		}
		OnAddedToPart2(part);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected virtual void OnAddedToPart2(Part part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		if (Rules.ChainedTo.HasValue)
		{
			ChainedComponent.LocationChanged -= OnAttachedLocationChanged;
			ChainedComponent.RotationChanged -= OnAttachedRotationChanged;
			ChainedComponent = null;
		}
		OnRemovedFromPart2(part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart2(Part part)
	{
	}

	/// <summary>
	/// Invalidates this component's location, forcing it to be recomputed the next time it is retrieved.
	/// </summary>
	protected void InvalidateLocation()
	{
		_hasRulesLoc = false;
		OnLocationChanged();
		LocationChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invalidates this component's rotation, forcing it to be recomputed the next time it is retrieved.
	/// </summary>
	protected void InvalidateRotation()
	{
		_hasRulesRot = false;
		OnRotationChanged();
		RotationChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when necessary to recalculate the rules-relative location of this component.
	/// </summary>
	protected virtual Vector2 GetRulesLocation()
	{
		if (ChainedComponent != null)
		{
			return Rules.Location.RotateAroundOrigin(ChainedComponent.GetParentRulesRotationForChild(this)) + ChainedComponent.GetParentRulesLocationForChild(this);
		}
		return Rules.Location;
	}

	/// <summary>
	/// Called when necessary to recalculate the rules-relative rotation of this component.
	/// </summary>
	protected virtual Direction GetRulesRotation()
	{
		if (ChainedComponent != null)
		{
			return ChainedComponent.GetParentRulesRotationForChild(this) + (Angle)Rules.Rotation;
		}
		return Rules.Rotation;
	}

	/// <summary>
	/// Called when the chained component's Location has changed.
	/// </summary>
	protected virtual void OnAttachedLocationChanged(object? sender, EventArgs e)
	{
		InvalidateLocation();
	}

	/// <summary>
	/// Called when the chained component's Rotation has changed.
	/// </summary>
	protected virtual void OnAttachedRotationChanged(object? sender, EventArgs e)
	{
		InvalidateRotation();
		if (Rules.Location != Vector2.Zero)
		{
			InvalidateLocation();
		}
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected virtual void OnLocationChanged()
	{
	}

	/// <summary>
	/// Called when this part component's rotation has changed.
	/// </summary>
	protected virtual void OnRotationChanged()
	{
	}

	/// <summary>
	/// Returns the location which the specified child component should use as its parent location when calculating its own location.
	/// </summary>
	protected virtual Vector2 GetParentRulesLocationForChild(ChainablePartComponent child)
	{
		return RulesLocation;
	}

	/// <summary>
	/// Returns the rotation which the specified child component should use as its parent rotation when calculating its own rotation.
	/// </summary>
	protected virtual Direction GetParentRulesRotationForChild(ChainablePartComponent child)
	{
		return RulesRotation;
	}
}
