using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// A frame of reference that automatically moves to track any on-screen or focus-targeted ships.
/// </summary>
internal class AutoTrackingFrameOfReference : SceneNode, IFrameOfReference
{
	/// <summary>
	/// Stores the tracking state for a ship.
	/// </summary>
	private class TrackingState(IFocusTarget target)
	{
		public float Ramp;

		public Vector2 LastWorldCenter = target.WorldCenter;

		public Vector2 LastLocalCenter = (target as Ship)?.LocalCenter ?? Vector2.Zero;

		public bool WasOnScreen;
	}

	private readonly SimRoot _sim;

	private readonly Dictionary<IFocusTarget, TrackingState> _trackedTargets = new Dictionary<IFocusTarget, TrackingState>();

	private Vector2 _velocity;

	/// <summary>
	/// Gets the camera rules.
	/// </summary>
	public CameraRules Rules => GameApp.Rules.Simulation.Camera;

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IFrameOfReference.IsSignificant => true;

	/// <summary>
	/// Gets whether the player can zoom in-and-out relative to the mouse cursor when this frame of reference is active.
	/// </summary>
	bool IFrameOfReference.AllowZoomAtCursor => true;

	/// <summary>
	/// Gets the frame of reference to use for the selection rect.
	/// </summary>
	IFrameOfReference IFrameOfReference.SelectionRectFrameOfReference => this;

	/// <summary>
	/// Creates a new AutoTrackingFrameOfReference for the specified simulation.
	/// </summary>
	public AutoTrackingFrameOfReference(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		_sim = sim;
	}

	/// <summary>
	/// Updates the tracking of any on-screen ships.
	/// </summary>
	public void Update()
	{
		UpdateTrackedShips();
		UpdateLocVel();
	}

	/// <summary>
	/// Returns the world-relative velocity of this frame-of-reference at the specified world-relative point.
	/// </summary>
	public Vector2 GetVelocityAtWorldPoint(Vector2 point)
	{
		return _velocity;
	}

	/// <summary>
	/// Should be called when a ship teleports to prevent tracking it for one frame.
	/// </summary>
	public void OnShipTeleported(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (_trackedTargets.TryGetValue(ship, out TrackingState state))
		{
			state.LastWorldCenter = ship.WorldCenter;
			state.LastLocalCenter = ship.LocalCenter;
		}
	}

	/// <summary>
	/// Returns whether this frame of reference currently exists in the specified scene and should be followed.
	/// </summary>
	bool IFrameOfReference.ExistsInScene(SceneRoot scene)
	{
		return Root == scene;
	}

	/// <summary>
	/// Given the specified view controller, returns whether this frame of reference should be canceled.
	/// </summary>
	bool IFrameOfReference.ShouldCancel(BaseViewController viewController)
	{
		return false;
	}

	/// <summary>
	/// Updates the ships currently being tracked.
	/// </summary>
	private void UpdateTrackedShips()
	{
		foreach (IFocusTarget target in _sim.Camera.ViewController.FocusTargets)
		{
			if (target.ExistsInScene(_sim))
			{
				if (!_trackedTargets.TryGetValue(target, out TrackingState state))
				{
					_trackedTargets.Add(target, state = new TrackingState(target));
				}
				state.Ramp = 1f;
				state.WasOnScreen = false;
			}
		}
		using TempHashSet<Ship> ships = TempHashSet<Ship>.Alloc();
		if (Settings.AutoTrackOnScreenShips)
		{
			GetTrackableShips(ships);
			foreach (Ship ship in ships)
			{
				if (!_trackedTargets.TryGetValue(ship, out TrackingState state2))
				{
					_trackedTargets.Add(ship, state2 = new TrackingState(ship));
				}
				state2.Ramp = Mathx.Min(state2.Ramp + App.Clock.DeltaTime / Rules.AutoTrackRampTime, 1f);
				state2.WasOnScreen = true;
			}
		}
		using TempList<IFocusTarget> toRemove = TempList<IFocusTarget>.Alloc();
		foreach (var (target2, state3) in _trackedTargets)
		{
			if (!ships.Contains(target2) && !_sim.Camera.ViewController.FocusTargets.Contains(target2))
			{
				if (state3.WasOnScreen)
				{
					state3.Ramp -= App.Clock.DeltaTime / Rules.AutoTrackRampTime;
				}
				else
				{
					state3.Ramp = 0f;
				}
				if (state3.Ramp <= 0f || !target2.ExistsInScene(_sim))
				{
					toRemove.Add(target2);
				}
			}
		}
		foreach (IFocusTarget target3 in toRemove)
		{
			_trackedTargets.Remove(target3);
		}
	}

	/// <summary>
	/// Fills the specified set with the ships that should be automatically tracked.
	/// </summary>
	private void GetTrackableShips(HashSet<Ship> ships)
	{
		TempHashSet<Ship> targeted = TempHashSet<Ship>.Alloc();
		try
		{
			foreach (Ship ship in _sim.PlayerInput.SelectedShips)
			{
				if (ship.IsLocalPlayerShip && ship.Commands.CurDisplayedCommand is BaseFollowCommand baseFollowCommand)
				{
					Ship target = baseFollowCommand.Target;
					if (target != null)
					{
						targeted.Add(target);
					}
				}
			}
			using TempList<Ship> onScreen = TempList<Ship>.Alloc();
			_sim.Ships.GetOnScreen(onScreen);
			int priority = 0;
			foreach (Ship ship2 in onScreen)
			{
				int p = _GetPriority(ship2, out var knownOnRadar);
				if (p > priority)
				{
					if (knownOnRadar || ship2.IsWithinRadarOfLocalPlayer)
					{
						ships.Clear();
						priority = p;
						ships.Add(ship2);
					}
				}
				else if (p == priority && (knownOnRadar || ship2.IsWithinRadarOfLocalPlayer))
				{
					ships.Add(ship2);
				}
			}
		}
		finally
		{
			if (targeted != null)
			{
				((IDisposable)targeted).Dispose();
			}
		}
		int _GetPriority(Ship ship3, out bool reference)
		{
			if (ship3.IsJunk)
			{
				reference = false;
				return -1;
			}
			bool isSignificant = ship3.IsSignificant;
			if (isSignificant)
			{
				if (ship3.IsLocalPlayerShip)
				{
					reference = true;
					return 1;
				}
				if (ship3.IsEnemiesWithLocalPlayer)
				{
					reference = false;
					return 1;
				}
			}
			if (targeted.Contains(ship3))
			{
				reference = false;
				return 1;
			}
			if (isSignificant)
			{
				reference = false;
				return 0;
			}
			reference = false;
			return -1;
		}
	}

	/// <summary>
	/// Updates the location and velocity of this FoR to match the tracked ships.
	/// </summary>
	private void UpdateLocVel()
	{
		_velocity = Vector2.Zero;
		if (_trackedTargets.Count > 0)
		{
			Vector2 totalMovement = Vector2.Zero;
			float totalRamp = 0f;
			foreach (var (target, state) in _trackedTargets)
			{
				Ship ship = target as Ship;
				if (ship != null)
				{
					state.LastWorldCenter += ship.TransformOffsetToWorld(ship.LocalCenter - state.LastLocalCenter);
				}
				float t = Mathx.EaseInOut(0f, 1f, state.Ramp);
				_velocity += target.WorldVelocity * t;
				totalMovement += (target.WorldCenter - state.LastWorldCenter) * t;
				totalRamp += t;
				state.LastWorldCenter = target.WorldCenter;
				state.LastLocalCenter = ship?.LocalCenter ?? Vector2.Zero;
			}
			totalRamp = Mathx.Max(totalRamp, 1f);
			Location += totalMovement / totalRamp;
			_velocity /= totalRamp;
		}
		else if (Location != Vector2.Zero && _sim.Camera.ViewController.FrameOfReference == this)
		{
			_sim.Camera.ViewController.SetFrameOfReference(null);
			Location = Vector2.Zero;
			_sim.Camera.ViewController.SetFrameOfReference(this);
		}
	}

	Vector2 IFrameOfReference.TransformPointToWorld(Vector2 point)
	{
		return TransformPointToWorld(point);
	}

	Vector2 IFrameOfReference.TransformPointFromWorld(Vector2 point)
	{
		return TransformPointFromWorld(point);
	}

	Vector2 IFrameOfReference.TransformOffsetToWorld(Vector2 offset)
	{
		return TransformOffsetToWorld(offset);
	}

	Vector2 IFrameOfReference.TransformOffsetFromWorld(Vector2 offset)
	{
		return TransformOffsetFromWorld(offset);
	}

	T IFrameOfReference.TransformShapeToWorld<T>(T shape)
	{
		return TransformShapeToWorld(shape);
	}

	T IFrameOfReference.TransformShapeFromWorld<T>(T shape)
	{
		return TransformShapeFromWorld(shape);
	}

	float IFrameOfReference.TransformScaleToWorld(float scale)
	{
		return TransformScaleToWorld(scale);
	}

	float IFrameOfReference.TransformScaleFromWorld(float scale)
	{
		return TransformScaleFromWorld(scale);
	}
}
