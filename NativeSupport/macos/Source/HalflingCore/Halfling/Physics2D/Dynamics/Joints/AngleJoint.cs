using System.Numerics;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// Maintains a fixed angle between two bodies
/// </summary>
public class AngleJoint : Joint
{
	private float _bias;

	private float _jointError;

	private float _massFactor;

	public override Vector2 WorldAnchorA
	{
		get
		{
			return BodyA.Position;
		}
		set
		{
		}
	}

	public override Vector2 WorldAnchorB
	{
		get
		{
			return BodyB.Position;
		}
		set
		{
		}
	}

	/// <summary>
	/// The desired angle between BodyA and BodyB
	/// </summary>
	public float TargetAngle
	{
		get
		{
			return field;
		}
		set
		{
			if (value != field)
			{
				field = value;
				WakeBodies();
			}
		}
	}

	/// <summary>
	/// Gets or sets the bias factor.
	/// Defaults to 0.2
	/// </summary>
	public float BiasFactor { get; set; }

	/// <summary>
	/// Gets or sets the maximum impulse
	/// Defaults to float.MaxValue
	/// </summary>
	public float MaxImpulse { get; set; }

	/// <summary>
	/// Gets or sets the softness of the joint
	/// Defaults to 0
	/// </summary>
	public float Softness { get; set; }

	internal AngleJoint()
	{
		JointType = JointType.Angle;
	}

	/// <summary>
	/// Constructor for AngleJoint
	/// </summary>
	/// <param name="bodyA">The first body</param>
	/// <param name="bodyB">The second body</param>
	public AngleJoint(Body bodyA, Body bodyB)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Angle;
		BiasFactor = 0.2f;
		MaxImpulse = float.MaxValue;
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		return Vector2.Zero;
	}

	public override float GetReactionTorque(float invDt)
	{
		return 0f;
	}

	internal override void InitVelocityConstraints(ref SolverData data)
	{
		int indexA = BodyA.IslandIndex;
		int indexB = BodyB.IslandIndex;
		float aW = data.positions[indexA].a;
		float bW = data.positions[indexB].a;
		_jointError = bW - aW - TargetAngle;
		_bias = (0f - BiasFactor) * data.step.inv_dt * _jointError;
		_massFactor = (1f - Softness) / (BodyA._invI + BodyB._invI);
	}

	internal override void SolveVelocityConstraints(ref SolverData data)
	{
		int indexA = BodyA.IslandIndex;
		int indexB = BodyB.IslandIndex;
		float p = (_bias - data.velocities[indexB].w + data.velocities[indexA].w) * _massFactor;
		float a = (float)Mathx.Sign(p) * Mathx.Min(Mathx.Abs(p), MaxImpulse);
		data.velocities[indexA].w -= BodyA._invI * a;
		data.velocities[indexB].w += BodyB._invI * a;
	}

	internal override bool SolvePositionConstraints(ref SolverData data)
	{
		return true;
	}
}
