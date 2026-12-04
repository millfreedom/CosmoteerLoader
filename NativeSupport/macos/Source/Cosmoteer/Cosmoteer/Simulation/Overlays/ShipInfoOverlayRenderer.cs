using System;
using System.Collections.Generic;
using System.ComponentModel;
using Cosmoteer.Game;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Physics2D.Dynamics;
using Halfling.Timing;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Renders linear and angular velocity indicators for ships, with optional value smoothing.
/// </summary>
internal class ShipInfoOverlayRenderer
{
	public enum ShipDisplayCategory
	{
		None,
		DirectControlTarget,
		Selected
	}

	/// <summary>
	/// The minimum length of the scaled velocity vector to render.
	/// </summary>
	private const float LINEAR_VELOCITY_MIN_SCALED = 0.002f;

	/// <summary>
	/// The minimum absolute angular velocity to render.
	/// </summary>
	private const float ANGULAR_VELOCITY_MIN_SCALED = 0.0005f;

	/// <summary>
	/// The pixel amount that the ship selection circle is inflated by to produce the angular velocity circle.
	/// </summary>
	private const float ANGULAR_VELOCITY_CIRCLE_INFLATE = 10f;

	/// <summary>
	/// The uniform size of the angular velocity arrowhead.
	/// </summary>
	private const float ANGULAR_VELOCITY_ARROW_SIZE = 0.2f;

	private readonly Dictionary<Ship, (Vector2 linear, float angular)> _smoothedVelocities = new Dictionary<Ship, (Vector2, float)>();

	private readonly HashSet<Ship> _activeShips = new HashSet<Ship>();

	/// <summary>
	/// The time in seconds that it takes for a value to be smoothed half-way to its destination.
	/// </summary>
	public float SmoothingHalfLife { get; set; } = 0.05f;

	/// <summary>
	/// Whether updates will be skipped if the ship has already been updated since the last call to <see cref="M:Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.ClearInactive" />.
	/// </summary>
	public bool AllowSingleUpdatePerClear { get; set; } = true;

	public bool IsActive(Ship ship)
	{
		return _activeShips.Contains(ship);
	}

	/// <summary>
	/// Removes smoothing data for all ships that have not been updated or rendered since the last call to this method.
	/// </summary>
	public void ClearInactive()
	{
		_smoothedVelocities.RemoveAll((KeyValuePair<Ship, (Vector2 linear, float angular)> kvp) => !_activeShips.Contains(kvp.Key));
		_activeShips.Clear();
	}

	/// <summary>
	/// Updates the smoothed velocity values for a ship.
	/// </summary>
	public void UpdateSmoothedVelocities(Ship ship, Time deltaTime)
	{
		Body body = ship.Physics.Body;
		if (body != null && (_activeShips.Add(ship) || !AllowSingleUpdatePerClear))
		{
			Vector2 linearVelocity = body.LinearVelocity;
			float angularVelocity = body.AngularVelocity;
			if (_smoothedVelocities.TryGetValue(ship, out (Vector2, float) oldVelocities))
			{
				float dampingFactor = Mathx.SmoothDampHalfLife(deltaTime, SmoothingHalfLife);
				Vector2 smoothedLinear = Vector2.Lerp(in oldVelocities.Item1, (Vector2)body.LinearVelocity, dampingFactor);
				float smoothedAngular = Mathx.Lerp(oldVelocities.Item2, angularVelocity, dampingFactor);
				_smoothedVelocities[ship] = (smoothedLinear, smoothedAngular);
			}
			else
			{
				_smoothedVelocities[ship] = (linearVelocity, angularVelocity);
			}
		}
	}

	/// <summary>
	/// Draw the linear and angular velocity indicators for a ship, using the smoothed values.
	/// </summary>
	public void DrawVelocitiesSmoothed(Ship ship, Color color, Circle shipSelectionCircle, ShipDisplayCategory extraDisplayCategory = ShipDisplayCategory.None, float? thicknessScale = null, float lengthScale = 1f, bool screenSpace = false)
	{
		if (!CanDisplayVelocities(ship, extraDisplayCategory))
		{
			return;
		}
		Body body = ship.Physics.Body;
		if (body != null)
		{
			SimRoot sim = ship.Sim;
			if (sim != null)
			{
				(Vector2, float) velocities = GetVelocities(ship, body);
				DrawLinearVelocity(sim, velocities.Item1, color, shipSelectionCircle, thicknessScale, lengthScale, screenSpace);
				DrawAngularVelocity(sim, velocities.Item2, color, shipSelectionCircle, thicknessScale, screenSpace);
			}
		}
	}

	/// <summary>
	/// Draw the linear velocity indicator for a ship, using the smoothed value.
	/// </summary>
	public void DrawLinearVelocitySmoothed(Ship ship, Color color, Circle shipSelectionCircle, float? thicknessScale = null, float lengthScale = 1f, bool screenSpace = false)
	{
		Body body = ship.Physics.Body;
		if (body != null)
		{
			SimRoot sim = ship.Sim;
			if (sim != null)
			{
				Vector2 linearVelocity = GetVelocities(ship, body).linear;
				DrawLinearVelocity(sim, linearVelocity, color, shipSelectionCircle, thicknessScale, lengthScale, screenSpace);
			}
		}
	}

	/// <summary>
	/// Draw the angular velocity indicator for a ship, using the smoothed value.
	/// </summary>
	public void DrawAngularVelocitySmoothed(Ship ship, Color color, Circle shipSelectionCircle, float? thicknessScale = null, bool screenSpace = false)
	{
		Body body = ship.Physics.Body;
		if (body != null)
		{
			SimRoot sim = ship.Sim;
			if (sim != null)
			{
				float angularVelocity = GetVelocities(ship, body).angular;
				DrawAngularVelocity(sim, angularVelocity, color, shipSelectionCircle, thicknessScale, screenSpace);
			}
		}
	}

	/// <summary>
	/// Returns a circle bounding a ship and optionally its blueprints and redprints, inflated by <see cref="F:Cosmoteer.Simulation.SimOverlayRenderer.SELECTION_CIRCLE_INFLATE" />.
	/// </summary>
	public static Circle GetShipSelectionCircle(Ship ship, bool showBlueprints, bool showRedprints)
	{
		Circle circle = ship.GetWorldBoundingCircle(1.5f);
		if (showBlueprints && ship.BlueprintParts.Count > 0)
		{
			circle = Circle.BoundCircles(circle, ship.BlueprintParts.GetWorldBoundingCircle(1.5f));
		}
		if (showRedprints && ship.DestroyedParts.Count > 0)
		{
			circle = Circle.BoundCircles(circle, ship.DestroyedParts.GetWorldBoundingCircle(1.5f));
		}
		return circle;
	}

	/// <summary>
	/// Draw the linear and angular velocity indicators for a ship, using the current values.
	/// </summary>
	public static void DrawVelocities(Ship ship, Color color, Circle shipSelectionCircle, ShipDisplayCategory extraDisplayCategory = ShipDisplayCategory.None, float? thicknessScale = null, float lengthScale = 1f, bool screenSpace = false)
	{
		if (CanDisplayVelocities(ship, extraDisplayCategory))
		{
			DrawLinearVelocity(ship, color, shipSelectionCircle, thicknessScale, lengthScale, screenSpace);
			DrawAngularVelocity(ship, color, shipSelectionCircle, thicknessScale, screenSpace);
		}
	}

	/// <summary>
	/// Returns whether a ship should have its velocities rendered, according to the application settings.
	/// </summary>
	public static bool CanDisplayVelocities(Ship ship, ShipDisplayCategory extraDisplayCategory)
	{
		SimRoot sim = ship.Sim;
		GameRoot game;
		if (sim != null)
		{
			game = sim.Game;
			if (game != null && ship.IsInView)
			{
				switch (Settings.VelocityIndicatorDisplayMode)
				{
				case VelocityIndicatorDisplayMode.All:
					return true;
				case VelocityIndicatorDisplayMode.Selected:
				{
					bool flag = (uint)(extraDisplayCategory - 1) <= 1u;
					return flag || sim.PlayerInput.IsShipSelected(ship);
				}
				case VelocityIndicatorDisplayMode.DirectControl:
					return extraDisplayCategory == ShipDisplayCategory.DirectControlTarget || _IsDirectlyControlled();
				case VelocityIndicatorDisplayMode.None:
					return false;
				default:
					throw new InvalidEnumArgumentException();
				}
			}
		}
		return false;
		bool _IsDirectlyControlled()
		{
			if (game.Gui.GetSelectionState(evenWhenTempDisabled: true) is DirectControlState)
			{
				return sim.PlayerInput.IsShipSelected(ship);
			}
			return false;
		}
	}

	/// <summary>
	/// Draw the linear velocity indicator for a ship, using the current value.
	/// </summary>
	public static void DrawLinearVelocity(Ship ship, Color color, Circle shipSelectionCircle, float? thicknessScale = null, float lengthScale = 1f, bool screenSpace = false)
	{
		Body body = ship.Physics.Body;
		if (body != null)
		{
			SimRoot sim = ship.Sim;
			if (sim != null)
			{
				DrawLinearVelocity(sim, body.LinearVelocity, color, shipSelectionCircle, thicknessScale, lengthScale, screenSpace);
			}
		}
	}

	/// <summary>
	/// Draw the linear velocity indicator for a ship, using the current value.
	/// </summary>
	public static void DrawLinearVelocity(SimRoot sim, Vector2 linearVelocity, Color color, Circle shipSelectionCircle, float? thicknessScale = null, float lengthScale = 1f, bool screenSpace = false)
	{
		Vector2 scaledVelocity = linearVelocity * sim.Rules.SimGui.ShipVelocityLineScale * lengthScale;
		float scaledLength = scaledVelocity.Length;
		if (!(scaledLength < 0.002f))
		{
			color.A *= Mathx.InverseLerp(0.002f, 1f, scaledLength);
			float valueOrDefault = thicknessScale.GetValueOrDefault();
			if (!thicknessScale.HasValue)
			{
				valueOrDefault = sim.Camera.UniformScale;
				thicknessScale = valueOrDefault;
			}
			if (screenSpace)
			{
				scaledVelocity = sim.Viewport.TransformScreenOffsetFromWorld(scaledVelocity);
			}
			Vector2 lineStart = shipSelectionCircle.FindPointAtDirection(scaledVelocity.Direction);
			Vector2 lineEnd = lineStart + scaledVelocity;
			sim.Rules.SimGui.ShipVelocityLine.Draw(lineStart, lineEnd, color, thicknessScale.Value);
		}
	}

	/// <summary>
	/// Draw the angular velocity indicator for a ship, using the current value.
	/// </summary>
	public static void DrawAngularVelocity(Ship ship, Color color, Circle shipSelectionCircle, float? thicknessScale = null, bool screenSpace = false)
	{
		Body body = ship.Physics.Body;
		if (body != null)
		{
			SimRoot sim = ship.Sim;
			if (sim != null)
			{
				DrawAngularVelocity(sim, body.AngularVelocity, color, shipSelectionCircle, thicknessScale, screenSpace);
			}
		}
	}

	/// <inheritdoc cref="M:Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.DrawAngularVelocity(Cosmoteer.Ships.Ship,Halfling.Graphics.Color,Halfling.Geometry.Circle,System.Nullable{System.Single},System.Boolean)" />
	public static void DrawAngularVelocity(SimRoot sim, float angularVelocity, Color color, Circle shipSelectionCircle, float? thicknessScale = null, bool screenSpace = false)
	{
		float scaledVelocity = angularVelocity * sim.Rules.SimGui.ShipAngularVelocityScale;
		float absoluteScaledVelocity = Mathx.Abs(scaledVelocity);
		if (!(absoluteScaledVelocity < 0.0005f))
		{
			color.A *= Mathx.InverseLerp(0.0005f, 0.1f, absoluteScaledVelocity);
			float inflation = (screenSpace ? 10f : (10f * sim.PixelToWorldScale));
			Circle circle = shipSelectionCircle.Inflate(inflation);
			Direction startDirection = sim.Camera.WorldRotation + (float)Direction.Up;
			if (screenSpace)
			{
				startDirection = sim.Viewport.TransformRotationToWorld(startDirection);
			}
			float valueOrDefault = thicknessScale.GetValueOrDefault();
			if (!thicknessScale.HasValue)
			{
				valueOrDefault = sim.Camera.UniformScale;
				thicknessScale = valueOrDefault;
			}
			Arc arc = new Arc(startDirection, scaledVelocity);
			RotRect arrowRect = GetAngularVelocityArrowRect(arc, circle, thicknessScale.Value);
			sim.Rules.SimGui.ShipAngularVelocityCircle.Draw(circle, thicknessScale.Value, color, arc.Regularize());
			App.Graphics.SetToMaterial(sim.Rules.SimGui.ShipAngularVelocityArrow);
			App.Graphics.Draw<Quad>(new Quad(arrowRect, color));
		}
	}

	private static RotRect GetAngularVelocityArrowRect(Arc arc, Circle shipCircle, float thicknessScale)
	{
		float directionality = Mathx.Sign(arc.Width);
		Direction forward = arc.FarEdge + directionality * ((float)Math.PI / 2f);
		float size = 0.2f * thicknessScale;
		return RotRect.CenteredOn(shipCircle.FindPointAtDirection(arc.FarEdge) + Vector2.FromAngle(forward) * size * 0.3f, new Vector2(size), forward);
	}

	private (Vector2 linear, float angular) GetVelocities(Ship ship, Body shipBody)
	{
		if (_smoothedVelocities.TryGetValue(ship, out (Vector2, float) velocities))
		{
			return velocities;
		}
		velocities = (_smoothedVelocities[ship] = (shipBody.LinearVelocity, shipBody.AngularVelocity));
		return velocities;
	}
}
