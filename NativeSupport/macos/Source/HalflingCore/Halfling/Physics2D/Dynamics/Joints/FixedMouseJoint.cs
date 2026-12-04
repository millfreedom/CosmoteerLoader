using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A mouse joint is used to make a point on a body track a
/// specified world point. This a soft constraint with a maximum
/// force. This allows the constraint to stretch and without
/// applying huge forces.
/// NOTE: this joint is not documented in the manual because it was
/// developed to be used in the testbed. If you want to learn how to
/// use the mouse joint, look at the testbed.
/// </summary>
public class FixedMouseJoint : Joint
{
	private Vector2 _worldAnchor;

	private float _beta;

	private Vector2 _impulse;

	private float _gamma;

	private int _indexA;

	private Vector2 _rA;

	private Vector2 _localCenterA;

	private float _invMassA;

	private float _invIA;

	private Mat22 _mass;

	private Vector2 _C;

	/// <summary>
	/// The local anchor point on BodyA
	/// </summary>
	public Vector2 LocalAnchorA { get; set; }

	public override Vector2 WorldAnchorA
	{
		get
		{
			return BodyA.GetWorldPoint(LocalAnchorA);
		}
		set
		{
			LocalAnchorA = BodyA.GetLocalPoint(value);
		}
	}

	public override Vector2 WorldAnchorB
	{
		get
		{
			return _worldAnchor;
		}
		set
		{
			WakeBodies();
			_worldAnchor = value;
		}
	}

	/// <summary>
	/// The maximum constraint force that can be exerted
	/// to move the candidate body. Usually you will express
	/// as some multiple of the weight (multiplier * mass * gravity).
	/// </summary>
	public float MaxForce
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
		}
	}

	/// <summary>
	/// The response speed.
	/// </summary>
	public float Frequency
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
		}
	}

	/// <summary>
	/// The damping ratio. 0 = no damping, 1 = critical damping.
	/// </summary>
	public float DampingRatio
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
		}
	}

	/// <summary>
	/// This requires a world target point,
	/// tuning parameters, and the time step.
	/// </summary>
	/// <param name="body">The body.</param>
	/// <param name="worldAnchor">The target.</param>
	public FixedMouseJoint(Body body, Vector2 worldAnchor)
		: base(body)
	{
		JointType = JointType.FixedMouse;
		Frequency = 5f;
		DampingRatio = 0.7f;
		MaxForce = 1000f * body.Mass;
		_worldAnchor = worldAnchor;
		LocalAnchorA = Transform.Divide(ref worldAnchor, ref BodyA._xf);
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		return invDt * _impulse;
	}

	public override float GetReactionTorque(float invDt)
	{
		return invDt * 0f;
	}

	internal override void InitVelocityConstraints(ref SolverData data)
	{
		_indexA = BodyA.IslandIndex;
		_localCenterA = BodyA._sweep.LocalCenter;
		_invMassA = BodyA._invMass;
		_invIA = BodyA._invI;
		Vector2 cA = data.positions[_indexA].c;
		float aA = data.positions[_indexA].a;
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		Complex qA = Complex.FromAngle(aA);
		float mass = BodyA.Mass;
		float omega = (float)Math.PI * 2f * Frequency;
		float d = 2f * mass * DampingRatio * omega;
		float k = mass * (omega * omega);
		float h = data.step.dt;
		_gamma = h * (d + h * k);
		if (_gamma != 0f)
		{
			_gamma = 1f / _gamma;
		}
		_beta = h * k * _gamma;
		_rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		Mat22 K = default;
		K.ex.X = _invMassA + _invIA * _rA.Y * _rA.Y + _gamma;
		K.ex.Y = (0f - _invIA) * _rA.X * _rA.Y;
		K.ey.X = K.ex.Y;
		K.ey.Y = _invMassA + _invIA * _rA.X * _rA.X + _gamma;
		_mass = K.Inverse;
		_C = cA + _rA - _worldAnchor;
		_C *= _beta;
		wA *= 0.98f;
		if (data.step.warmStarting)
		{
			_impulse *= data.step.dtRatio;
			vA += _invMassA * _impulse;
			wA += _invIA * MathUtils.Cross(ref _rA, ref _impulse);
		}
		else
		{
			_impulse = Vector2.Zero;
		}
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
	}

	internal override void SolveVelocityConstraints(ref SolverData data)
	{
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		Vector2 Cdot = vA + MathUtils.Cross(wA, ref _rA);
		Vector2 impulse = MathUtils.Mul(ref _mass, -(Cdot + _C + _gamma * _impulse));
		Vector2 oldImpulse = _impulse;
		_impulse += impulse;
		float maxImpulse = data.step.dt * MaxForce;
		if (_impulse.LengthSquared() > maxImpulse * maxImpulse)
		{
			_impulse *= maxImpulse / _impulse.Length();
		}
		impulse = _impulse - oldImpulse;
		vA += _invMassA * impulse;
		wA += _invIA * MathUtils.Cross(ref _rA, ref impulse);
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
	}

	internal override bool SolvePositionConstraints(ref SolverData data)
	{
		return true;
	}
}
