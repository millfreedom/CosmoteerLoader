using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A motor joint is used to control the relative motion
/// between two bodies. A typical usage is to control the movement
/// of a dynamic body with respect to the ground.
/// </summary>
public class MotorJoint : Joint
{
	private Vector2 _linearOffset;

	private float _angularOffset;

	private Vector2 _linearImpulse;

	private float _angularImpulse;

	private float _maxForce;

	private float _maxTorque;

	private int _indexA;

	private int _indexB;

	private Vector2 _rA;

	private Vector2 _rB;

	private Vector2 _localCenterA;

	private Vector2 _localCenterB;

	private Vector2 _linearError;

	private float _angularError;

	private float _invMassA;

	private float _invMassB;

	private float _invIA;

	private float _invIB;

	private Mat22 _linearMass;

	private float _angularMass;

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
	/// The maximum amount of force that can be applied to BodyA
	/// </summary>
	public float MaxForce
	{
		get
		{
			return _maxForce;
		}
		set
		{
			_maxForce = value;
		}
	}

	/// <summary>
	/// The maximum amount of torque that can be applied to BodyA
	/// </summary>
	public float MaxTorque
	{
		get
		{
			return _maxTorque;
		}
		set
		{
			_maxTorque = value;
		}
	}

	/// <summary>
	/// The linear (translation) offset.
	/// </summary>
	public Vector2 LinearOffset
	{
		get
		{
			return _linearOffset;
		}
		set
		{
			if (_linearOffset.X != value.X || _linearOffset.Y != value.Y)
			{
				WakeBodies();
				_linearOffset = value;
			}
		}
	}

	/// <summary>
	/// Get or set the angular offset.
	/// </summary>
	public float AngularOffset
	{
		get
		{
			return _angularOffset;
		}
		set
		{
			if (_angularOffset != value)
			{
				WakeBodies();
				_angularOffset = value;
			}
		}
	}

	internal float CorrectionFactor { get; set; }

	internal MotorJoint()
	{
		JointType = JointType.Motor;
	}

	/// <summary>
	/// Constructor for MotorJoint.
	/// </summary>
	/// <param name="bodyA">The first body</param>
	/// <param name="bodyB">The second body</param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public MotorJoint(Body bodyA, Body bodyB, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Motor;
		Vector2 xB = BodyB.Position;
		if (useWorldCoordinates)
		{
			_linearOffset = BodyA.GetLocalPoint(xB);
		}
		else
		{
			_linearOffset = xB;
		}
		_angularOffset = 0f;
		_maxForce = 1f;
		_maxTorque = 1f;
		CorrectionFactor = 0.3f;
		_angularOffset = BodyB.Rotation - BodyA.Rotation;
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
		Vector2 cA = data.positions[_indexA].c;
		float aA = data.positions[_indexA].a;
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		Vector2 cB = data.positions[_indexB].c;
		float aB = data.positions[_indexB].a;
		Vector2 vB = data.velocities[_indexB].v;
		float wB = data.velocities[_indexB].w;
		Complex qA = Complex.FromAngle(aA);
		Complex qB = Complex.FromAngle(aB);
		_rA = -Complex.Multiply(ref _localCenterA, ref qA);
		_rB = -Complex.Multiply(ref _localCenterB, ref qB);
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
		_linearError = cB + _rB - cA - _rA - Complex.Multiply(ref _linearOffset, ref qA);
		_angularError = aB - aA - _angularOffset;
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
		float inv_h = data.step.inv_dt;
		float Cdot = wB - wA + inv_h * CorrectionFactor * _angularError;
		float impulse = (0f - _angularMass) * Cdot;
		float oldImpulse = _angularImpulse;
		float maxImpulse = h * _maxTorque;
		_angularImpulse = Mathx.Clamp(_angularImpulse + impulse, 0f - maxImpulse, maxImpulse);
		impulse = _angularImpulse - oldImpulse;
		wA -= iA * impulse;
		wB += iB * impulse;
		Vector2 Cdot2 = vB + MathUtils.Cross(wB, ref _rB) - vA - MathUtils.Cross(wA, ref _rA) + inv_h * CorrectionFactor * _linearError;
		Vector2 impulse2 = -MathUtils.Mul(ref _linearMass, ref Cdot2);
		Vector2 oldImpulse2 = _linearImpulse;
		_linearImpulse += impulse2;
		float maxImpulse2 = h * _maxForce;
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
