using System;
using Halfling.Geometry;
using Halfling.Logging;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// A SceneNode that automatically attaches the appropriate camera-related components.
/// </summary>
internal class CameraNode : SceneNode, IFrameOfRotation
{
	private float _prevZoom;

	public SceneCamera Camera { get; }

	public ViewController ViewController { get; }

	public ScreenShakeController ScreenShakeController { get; }

	/// <summary>
	/// Gets the frame-relative rotation which should be considered "zeroed".
	/// </summary>
	Direction IFrameOfRotation.FRZeroRotation => Direction.Zero;

	bool IFrameOfRotation.IsSignificant => true;

	/// <summary>
	/// Invoked when this camera's zoom level has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ZoomChanged;

	event EventHandler<EventArgs> IFrameOfRotation.WorldRotationChanged
	{
		add
		{
			WorldTransformChanged += value;
		}
		remove
		{
			WorldTransformChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new camera node.
	/// </summary>
	public CameraNode(SimRoot sim)
		: base("Camera")
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		SceneNode shakeNode = new SceneNode("Screen Shake")
		{
			Parent = this
		};
		Camera = new SceneCamera();
		shakeNode.Components.Add(Camera);
		shakeNode.Components.Add(ScreenShakeController = new ScreenShakeController(sim.Rules.Camera));
		Components.Add(ViewController = new ViewController(sim, sim.Rules.Camera));
		UniformScale = GameApp.Rules.Simulation.Camera.DefaultScale;
		ViewController.FRTargetZoomScale = UniformScale;
		WorldTransformChanged += OnWorldTransformChanged;
	}

	/// <summary>
	/// Writes the current state of the game's camera to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Location", Location);
		writer.WriteToPath("Scale", UniformScale);
		writer.WriteToPath("Rotation", Rotation);
	}

	/// <summary>
	/// Reads the current state of the game's camera from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Location = reader.ReadOptionalFromPath("Location", Vector2.Zero);
		ViewController.FRZoomScale = reader.ReadOptionalFromPath("Scale", 0f);
		ViewController.FRTargetZoomScale = ViewController.FRZoomScale;
		ViewController.FRRotation = reader.ReadOptionalFromPath("Rotation", Direction.Zero);
		ViewController.FRTargetRotation = ViewController.FRRotation;
	}

	bool IFrameOfRotation.ExistsInScene(SceneRoot scene)
	{
		return Root == scene;
	}

	bool IFrameOfRotation.ShouldCancel(BaseViewController viewController)
	{
		return false;
	}

	/// <summary>
	/// Called when the camera's world-relative transform has changed.
	/// </summary>
	private void OnWorldTransformChanged(object? sender, EventArgs e)
	{
		float newZoom = WorldUniformScale;
		if (!newZoom.Equals(_prevZoom))
		{
			_prevZoom = newZoom;
			ZoomChanged?.Invoke(this, EventArgs.Empty);
		}
		Vector2 worldLoc = WorldLocation;
		Vector2 localLoc = Location;
		if (float.IsNaN(worldLoc.X) || float.IsNaN(worldLoc.Y) || float.IsNaN(localLoc.X) || float.IsNaN(localLoc.Y))
		{
			Logger.Log("FRLocation: " + ViewController.FRLocation);
			Logger.Log("World Location: " + worldLoc);
			Logger.Log("Local location: " + localLoc);
			throw new Exception("Camera location is NaN.");
		}
	}
}
