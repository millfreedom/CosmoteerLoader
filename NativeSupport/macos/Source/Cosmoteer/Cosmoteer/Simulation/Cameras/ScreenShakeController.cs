using System;
using System.Collections.Generic;
using System.Linq;
using Halfling;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Applies the effects of zero or more ongoing screen shakes to the camera location.
/// </summary>
internal class ScreenShakeController : SceneComponent
{
	private readonly CameraRules _rules;

	private readonly List<IScreenShaker> _screenShakers = new List<IScreenShaker>();

	/// <summary>
	/// Creates the ScreenShakeController.
	/// </summary>
	public ScreenShakeController(CameraRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		_rules = rules;
		InputBucket = 2;
		UpdateBucket = 18;
	}

	/// <summary>
	/// Adds the specified screen shaker so that it will add to the screen shake.
	/// </summary>
	public void AddScreenShaker(IScreenShaker screenShaker)
	{
		if (screenShaker == null)
		{
			throw new ArgumentNullException("screenShaker");
		}
		_screenShakers.Add(screenShaker);
	}

	/// <summary>
	/// Removes the specified screen shaker so that it will no longer add to the screen shake.
	/// </summary>
	public void RemoveScreenShaker(IScreenShaker screenShaker)
	{
		if (screenShaker == null)
		{
			throw new ArgumentNullException("screenShaker");
		}
		_screenShakers.Remove(screenShaker);
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		Node.Location = Vector2.Zero;
	}

	/// <summary>
	/// Handles user input. By overriding this method, this component will be automatically inserted into the
	/// SceneRoot's Inputables collection.
	/// </summary>
	protected override void Input(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root)
	{
		if (Settings.ScreenShake)
		{
			float baseShake = ((root.Clock.DeltaTime > 0f) ? _screenShakers.Sum((IScreenShaker ss) => ss.ScreenShakeAmount) : 0f);
			float shake = Mathx.Pow(Mathx.Min(baseShake, 1f), _rules.ScreenShakeExponent);
			float linearShake = shake * _rules.LinearShakeAmount / ParentNode.UniformScale;
			Node.Location = new Vector2(_rules.ShakePerlinNoise.GetValue(root.Clock.Time, 1u) * linearShake, _rules.ShakePerlinNoise.GetValue(root.Clock.Time, 2u) * linearShake);
			Angle angularShake = shake * (float)_rules.AngularShakeAmount / ParentNode.UniformScale;
			Node.Rotation = (Direction)(_rules.ShakePerlinNoise.GetValue(root.Clock.Time, 3u) * (float)angularShake);
		}
	}
}
