using System;
using Cosmoteer.Ships;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation;

/// <summary>
/// A scene component that calls a custom callback during a specific fixed-update bucket.
/// </summary>
internal class CustomFixedUpdateProxy : SceneComponent
{
	private readonly FixedUpdateCallback _callback;

	/// <summary>
	/// Gets or sets whether this component's FixedUpdate method will be called by the SceneRoot.
	/// </summary>
	public new bool FixedUpdatingEnabled
	{
		get
		{
			return base.FixedUpdatingEnabled;
		}
		set
		{
			base.FixedUpdatingEnabled = value;
		}
	}

	/// <summary>
	/// Gets the ship that owns this CustomFixedUpdateProxy, or null if it is not owned by a ship.
	/// </summary>
	public Ship? Ship { get; }

	/// <summary>
	/// Creates a new CustomFixedUpdateProxy that calls the specified callback method when doing a fixed-update for the specified bucket.
	/// </summary>
	public CustomFixedUpdateProxy(int bucket, FixedUpdateCallback callback, Ship? ship = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		Ship = ship;
		FixedUpdateBucket = bucket;
		_callback = callback;
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_callback(fixedUpdater, root);
	}
}
