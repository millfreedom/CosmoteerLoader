using System;
using Cosmoteer.Ships;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// A scene component that calls a custom callback during a specific update bucket.
/// </summary>
internal class CustomUpdateProxy : SceneComponent
{
	private readonly UpdateCallback _callback;

	/// <summary>
	/// Gets or sets whether this component's Update method will be called by the SceneRoot.
	/// </summary>
	public new bool UpdatingEnabled
	{
		get
		{
			return base.UpdatingEnabled;
		}
		set
		{
			base.UpdatingEnabled = value;
		}
	}

	/// <summary>
	/// Gets the ship that owns this CustomUpdateProxy, or null if it is not owned by a ship.
	/// </summary>
	public Ship? Ship { get; }

	/// <summary>
	/// Creates a new CustomUpdateProxy that calls the specified callback method when doing an update for the specified bucket.
	/// </summary>
	public CustomUpdateProxy(int bucket, UpdateCallback callback, Ship? ship = null)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		Ship = ship;
		UpdateBucket = bucket;
		_callback = callback;
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		_callback(root);
	}
}
