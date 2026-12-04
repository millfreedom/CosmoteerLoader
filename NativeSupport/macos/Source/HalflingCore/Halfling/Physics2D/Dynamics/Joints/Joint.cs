using System;
using System.Numerics;

namespace Halfling.Physics2D.Dynamics.Joints;

public abstract class Joint
{
	private double _breakpointSquared;

	/// <summary>
	/// Indicate if this join is enabled or not. Disabling a joint
	/// means it is still in the simulation, but inactive.
	/// </summary>
	public bool Enabled = true;

	internal JointEdge EdgeA = new JointEdge();

	internal JointEdge EdgeB = new JointEdge();

	internal bool IslandFlag;

	/// <summary>
	/// Set the user data pointer.
	/// </summary>
	/// <value>The data.</value>
	public object UserData;

	/// <summary>
	/// Gets or sets the type of the joint.
	/// </summary>
	/// <value>The type of the joint.</value>
	public JointType JointType { get; protected set; }

	/// <summary>
	/// Get the first body attached to this joint.
	/// </summary>
	public Body BodyA { get; internal set; }

	/// <summary>
	/// Get the second body attached to this joint.
	/// </summary>
	public Body BodyB { get; internal set; }

	/// <summary>
	/// Get the anchor point on bodyA in world coordinates.
	/// On some joints, this value indicate the anchor point within the world.
	/// </summary>
	public abstract Vector2 WorldAnchorA { get; set; }

	/// <summary>
	/// Get the anchor point on bodyB in world coordinates.
	/// On some joints, this value indicate the anchor point within the world.
	/// </summary>
	public abstract Vector2 WorldAnchorB { get; set; }

	/// <summary>
	/// Set this flag to true if the attached bodies should collide.
	/// </summary>
	public bool CollideConnected { get; set; }

	/// <summary>
	/// The Breakpoint simply indicates the maximum Value the JointError can be before it breaks.
	/// The default value is float.MaxValue, which means it never breaks.
	/// </summary>
	public float Breakpoint
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
			_breakpointSquared = field * field;
		}
	}

	/// <summary>
	/// Fires when the joint is broken.
	/// </summary>
	public event Action<Joint, float> Broke;

	protected Joint()
	{
		Breakpoint = float.MaxValue;
		CollideConnected = false;
	}

	protected Joint(Body bodyA, Body bodyB)
		: this()
	{
		BodyA = bodyA;
		BodyB = bodyB;
	}

	/// <summary>
	/// Constructor for fixed joint
	/// </summary>
	protected Joint(Body body)
		: this()
	{
		BodyA = body;
	}

	/// <summary>
	/// Get the reaction force on body at the joint anchor in Newtons.
	/// </summary>
	/// <param name="invDt">The inverse delta time.</param>
	public abstract Vector2 GetReactionForce(float invDt);

	/// <summary>
	/// Get the reaction torque on the body at the joint anchor in N*m.
	/// </summary>
	/// <param name="invDt">The inverse delta time.</param>
	public abstract float GetReactionTorque(float invDt);

	protected void WakeBodies()
	{
		if (BodyA != null)
		{
			BodyA.Awake = true;
		}
		if (BodyB != null)
		{
			BodyB.Awake = true;
		}
	}

	/// <summary>
	/// Return true if the joint is a fixed type.
	/// </summary>
	public bool IsFixedType()
	{
		if (JointType != JointType.FixedRevolute && JointType != JointType.FixedDistance && JointType != JointType.FixedPrismatic && JointType != JointType.FixedLine && JointType != JointType.FixedMouse && JointType != JointType.FixedAngle)
		{
			return JointType == JointType.FixedFriction;
		}
		return true;
	}

	internal abstract void InitVelocityConstraints(ref SolverData data);

	internal void Validate(float invDt)
	{
		if (!Enabled)
		{
			return;
		}
		float jointErrorSquared = GetReactionForce(invDt).LengthSquared();
		if (!((double)Mathx.Abs(jointErrorSquared) <= _breakpointSquared))
		{
			Enabled = false;
			if (Broke != null)
			{
				Broke(this, Mathx.Sqrt(jointErrorSquared));
			}
		}
	}

	internal abstract void SolveVelocityConstraints(ref SolverData data);

	/// <summary>
	/// Solves the position constraints.
	/// </summary>
	/// <param name="data"></param>
	/// <returns>returns true if the position errors are within tolerance.</returns>
	internal abstract bool SolvePositionConstraints(ref SolverData data);
}
