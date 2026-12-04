using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// Friction joint. This is used for top-down friction.
/// It provides 2D translational friction and angular friction.
/// </summary>
public class FrictionJoint : Joint
{
	private Vector2 _linearImpulse;

	private float _angularImpulse;

	private int _indexA;

	private int _indexB;

	private Vector2 _rA;

	private Vector2 _rB;

	private Vector2 _localCenterA;

	private Vector2 _localCenterB;

	private float _invMassA;

	private float _invMassB;

	private float _invIA;

	private float _invIB;

	private float _angularMass;

	private Mat22 _linearMass;

	/// <summary>
	/// The local anchor point on BodyA
	/// </summary>
	public Vector2 LocalAnchorA { get; set; }

	/// <summary>
	/// The local anchor point on BodyB
	/// </summary>
	public Vector2 LocalAnchorB { get; set; }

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
			return BodyB.GetWorldPoint(LocalAnchorB);
		}
		set
		{
			LocalAnchorB = BodyB.GetLocalPoint(value);
		}
	}

	/// <summary>
	/// The maximum friction force in N.
	/// </summary>
	public float MaxForce { get; set; }

	/// <summary>
	/// The maximum friction torque in N-m.
	/// </summary>
	public float MaxTorque { get; set; }

	internal FrictionJoint()
	{
		JointType = JointType.Friction;
	}

	/// <summary>
	/// Constructor for FrictionJoint.
	/// </summary>
	/// <param name="bodyA"></param>
	/// <param name="bodyB"></param>
	/// <param name="anchor"></param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public FrictionJoint(Body bodyA, Body bodyB, Vector2 anchor, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Friction;
		if (useWorldCoordinates)
		{
			LocalAnchorA = BodyA.GetLocalPoint(anchor);
			LocalAnchorB = BodyB.GetLocalPoint(anchor);
		}
		else
		{
			LocalAnchorA = anchor;
			LocalAnchorB = anchor;
		}
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		return invDt * _linearImpulse;
	}

	public override float GetReactionTorque(float invDt)
	{
		return invDt * _angularImpulse;
	}

	internal override void InitVelocityConstraints(ref SolverData data)
	{
		_indexA = BodyA.IslandIndex;
		_indexB = BodyB.IslandIndex;
		_localCenterA = BodyA._sweep.LocalCenter;
		_localCenterB = BodyB._sweep.LocalCenter;
		_invMassA = BodyA._invMass;
		_invMassB = BodyB._invMass;
		_invIA = BodyA._invI;
		_invIB = BodyB._invI;
		float aA = data.positions[_indexA].a;
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		float aB = data.positions[_indexB].a;
		Vector2 vB = data.velocities[_indexB].v;
		float wB = data.velocities[_indexB].w;
		Complex qA = Complex.FromAngle(aA);
		Complex qB = Complex.FromAngle(aB);
		_rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		_rB = Complex.Multiply(LocalAnchorB - _localCenterB, ref qB);
		float mA = _invMassA;
		float mB = _invMassB;
		float iA = _invIA;
		float iB = _invIB;
		Mat22 K = default;
		K.ex.X = mA + mB + iA * _rA.Y * _rA.Y + iB * _rB.Y * _rB.Y;
		K.ex.Y = (0f - iA) * _rA.X * _rA.Y - iB * _rB.X * _rB.Y;
		K.ey.X = K.ex.Y;
		K.ey.Y = mA + mB + iA * _rA.X * _rA.X + iB * _rB.X * _rB.X;
		_linearMass = K.Inverse;
		_angularMass = iA + iB;
		if (_angularMass > 0f)
		{
			_angularMass = 1f / _angularMass;
		}
		if (data.step.warmStarting)
		{
			_linearImpulse *= data.step.dtRatio;
			_angularImpulse *= data.step.dtRatio;
			Vector2 P = new Vector2(_linearImpulse.X, _linearImpulse.Y);
			vA -= mA * P;
			wA -= iA * (MathUtils.Cross(ref _rA, ref P) + _angularImpulse);
			vB += mB * P;
			wB += iB * (MathUtils.Cross(ref _rB, ref P) + _angularImpulse);
		}
		else
		{
			_linearImpulse = Vector2.Zero;
			_angularImpulse = 0f;
		}
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
		data.velocities[_indexB].v = vB;
		data.velocities[_indexB].w = wB;
	}

	internal override void SolveVelocityConstraints(ref SolverData data)
	{
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		Vector2 vB = data.velocities[_indexB].v;
		float wB = data.velocities[_indexB].w;
		float mA = _invMassA;
		float mB = _invMassB;
		float iA = _invIA;
		float iB = _invIB;
		float h = data.step.dt;
		float Cdot = wB - wA;
		float impulse = (0f - _angularMass) * Cdot;
		float oldImpulse = _angularImpulse;
		float maxImpulse = h * MaxTorque;
		_angularImpulse = Mathx.Clamp(_angularImpulse + impulse, 0f - maxImpulse, maxImpulse);
		impulse = _angularImpulse - oldImpulse;
		wA -= iA * impulse;
		wB += iB * impulse;
		Vector2 Cdot2 = vB + MathUtils.Cross(wB, ref _rB) - vA - MathUtils.Cross(wA, ref _rA);
		Vector2 impulse2 = -MathUtils.Mul(ref _linearMass, ref Cdot2);
		Vector2 oldImpulse2 = _linearImpulse;
		_linearImpulse += impulse2;
		float maxImpulse2 = h * MaxForce;
		if (_linearImpulse.LengthSquared() > maxImpulse2 * maxImpulse2)
		{
			_linearImpulse = Vector2.Normalize(_linearImpulse);
			_linearImpulse *= maxImpulse2;
		}
		impulse2 = _linearImpulse - oldImpulse2;
		vA -= mA * impulse2;
		wA -= iA * MathUtils.Cross(ref _rA, ref impulse2);
		vB += mB * impulse2;
		wB += iB * MathUtils.Cross(ref _rB, ref impulse2);
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
		data.velocities[_indexB].v = vB;
		data.velocities[_indexB].w = wB;
	}

	internal override bool SolvePositionConstraints(ref SolverData data)
	{
		return true;
	}
}
