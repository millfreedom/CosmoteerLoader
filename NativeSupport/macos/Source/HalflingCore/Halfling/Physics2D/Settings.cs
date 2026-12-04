using System;

namespace Halfling.Physics2D;

public static class Settings
{
	public const float MaxFloat = float.MaxValue;

	public const float Epsilon = 1.1920929E-07f;

	/// <summary>
	/// Enabling diagnistics causes the engine to gather timing information.
	/// You can see how much time it took to solve the contacts, solve CCD
	/// and update the controllers.
	/// NOTE: If you are using a debug view that shows performance counters,
	/// you might want to enable this.
	/// </summary>
	public const bool EnableDiagnostics = true;

	/// <summary>
	/// The number of velocity iterations used in the solver.
	/// </summary>
	public static int VelocityIterations = 8;

	/// <summary>
	/// The number of position iterations used in the solver.
	/// </summary>
	public static int PositionIterations = 3;

	/// <summary>
	/// Enable/Disable Continuous Collision Detection (CCD)
	/// </summary>
	public static bool ContinuousPhysics = true;

	/// <summary>
	/// If true, it will run a GiftWrap convex hull on all polygon inputs.
	/// This makes for a more stable engine when given random input,
	/// but if speed of the creation of polygons are more important,
	/// you might want to set this to false.
	/// </summary>
	public static bool UseConvexHullPolygons = true;

	/// <summary>
	/// The number of velocity iterations in the TOI solver
	/// </summary>
	public static int TOIVelocityIterations = VelocityIterations;

	/// <summary>
	/// The number of position iterations in the TOI solver
	/// </summary>
	public static int TOIPositionIterations = 20;

	/// <summary>
	/// Maximum number of sub-steps per contact in continuous physics simulation.
	/// </summary>
	public static int MaxSubSteps = 8;

	/// <summary>
	/// Enable/Disable sleeping
	/// </summary>
	public static bool AllowSleep = true;

	/// <summary>
	/// The maximum number of vertices on a convex polygon.
	/// </summary>
	public const int MaxPolygonVertices = 8;

	/// <summary>
	/// The maximum number of contact points between two convex shapes.
	/// DO NOT CHANGE THIS VALUE!
	/// </summary>
	public const int MaxManifoldPoints = 2;

	/// <summary>
	/// This is used to fatten AABBs in the dynamic tree. This allows proxies
	/// to move by a small amount without triggering a tree adjustment.
	/// This is in meters.
	/// </summary>
	public static float AABBExtension = 0.1f;

	/// <summary>
	/// This is used to fatten AABBs in the dynamic tree. This is used to predict
	/// the future position based on the current displacement.
	/// This is a dimensionless multiplier.
	/// </summary>
	public static float AABBMultiplier = 2f;

	/// <summary>
	/// A small length used as a collision and constraint tolerance. Usually it is
	/// chosen to be numerically significant, but visually insignificant.
	/// </summary>
	public static float LinearSlop = 0.005f;

	/// <summary>
	/// A small angle used as a collision and constraint tolerance. Usually it is
	/// chosen to be numerically significant, but visually insignificant.
	/// </summary>
	public static float AngularSlop = 0.03490659f;

	/// <summary>
	/// Maximum number of contacts to be handled to solve a TOI impact.
	/// </summary>
	public static int MaxTOIContacts = 32;

	/// <summary>
	/// A velocity threshold for elastic collisions. Any collision with a relative linear
	/// velocity below this threshold will be treated as inelastic.
	/// </summary>
	public static float VelocityThreshold = 1f;

	/// <summary>
	/// The maximum linear position correction used when solving constraints. This helps to
	/// prevent overshoot.
	/// </summary>
	public static float MaxLinearCorrection = 0.2f;

	/// <summary>
	/// The maximum angular position correction used when solving constraints. This helps to
	/// prevent overshoot.
	/// </summary>
	public static float MaxAngularCorrection = 0.13962635f;

	/// <summary>
	/// This scale factor controls how fast overlap is resolved. Ideally this would be 1 so
	/// that overlap is removed in one time step. However using values close to 1 often lead
	/// to overshoot.
	/// </summary>
	public const float Baumgarte = 0.2f;

	/// <summary>
	/// The time that a body must be still before it will go to sleep.
	/// </summary>
	public static float TimeToSleep = 0.5f;

	/// <summary>
	/// A body cannot sleep if its linear velocity is above this tolerance.
	/// </summary>
	public static float LinearSleepTolerance = 0.01f;

	/// <summary>
	/// A body cannot sleep if its angular velocity is above this tolerance.
	/// </summary>
	public static float AngularSleepTolerance = 0.03490659f;

	/// <summary>
	/// The maximum linear velocity of a body. This limit is very large and is used
	/// to prevent numerical problems. You shouldn't need to adjust this.
	/// </summary>
	public static float MaxTranslation = 200f;

	public static float MaxTranslationSquared = MaxTranslation * MaxTranslation;

	/// <summary>
	/// The maximum angular velocity of a body. This limit is very large and is used
	/// to prevent numerical problems. You shouldn't need to adjust this.
	/// </summary>
	public static float MaxRotation = (float)Math.PI * 5f;

	public static float MaxRotationSquared = MaxRotation * MaxRotation;

	/// <summary>
	/// Defines the maximum number of iterations made by the GJK algorithm.
	/// </summary>
	public const int MaxGJKIterations = 20;

	/// <summary>
	/// By default, forces are cleared automatically after each call to Step.
	/// The default behavior is modified with this setting.
	/// The purpose of this setting is to support sub-stepping. Sub-stepping is often used to maintain
	/// a fixed sized time step under a variable frame-rate.
	/// When you perform sub-stepping you should disable auto clearing of forces and instead call
	/// ClearForces after all sub-steps are complete in one pass of your game loop.
	/// </summary>
	public const bool AutoClearForces = true;

	/// <summary>
	/// The radius of the polygon/edge shape skin. This should not be modified. Making
	/// this smaller means polygons will have an insufficient buffer for continuous collision.
	/// Making it larger may create artifacts for vertex collision.
	/// </summary>
	public static float PolygonRadius => 2f * LinearSlop;

	/// <summary>
	/// Friction mixing law. Feel free to customize this.
	/// </summary>
	/// <param name="friction1">The friction1.</param>
	/// <param name="friction2">The friction2.</param>
	/// <returns></returns>
	public static float MixFriction(float friction1, float friction2)
	{
		return Mathx.Sqrt(friction1 * friction2);
	}

	/// <summary>
	/// Restitution mixing law. Feel free to customize this.
	/// </summary>
	/// <param name="restitution1">The restitution1.</param>
	/// <param name="restitution2">The restitution2.</param>
	/// <returns></returns>
	public static float MixRestitution(float restitution1, float restitution2)
	{
		if (!(restitution1 > restitution2))
		{
			return restitution2;
		}
		return restitution1;
	}
}
