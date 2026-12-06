using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A wheel joint. This joint provides two degrees of freedom: translation
/// along an axis fixed in bodyA and rotation in the plane. You can use a
/// joint limit to restrict the range of motion and a joint motor to drive
/// the rotation or to model rotational friction.
/// This joint is designed for vehicle suspensions.
/// </summary>
public class WheelJoint : Joint
{
	private Vector2 _localXAxis;

	private Vector2 _localYAxis;

	private float _impulse;

	private float _motorImpulse;

	private float _springImpulse;

	private float _maxMotorTorque;

	private float _motorSpeed;

	private bool _enableMotor;

	private int _indexA;

	private int _indexB;

	private Vector2 _localCenterA;

	private Vector2 _localCenterB;

	private float _invMassA;

	private float _invMassB;

	private float _invIA;

	private float _invIB;

	private Vector2 _ax;

	private Vector2 _ay;

	private float _sAx;

	private float _sBx;

	private float _sAy;

	private float _sBy;

	private float _mass;

	private float _motorMass;

	private float _springMass;

	private float _bias;

	private float _gamma;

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
	/// The axis at which the suspension moves.
	/// </summary>
	public Vector2 Axis
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
			_localXAxis = BodyA.GetLocalVector(field);
			_localYAxis = MathUtils.Rot90(ref _localXAxis);
		}
	}

	/// <summary>
	/// The axis in local coordinates relative to BodyA
	/// </summary>
	public Vector2 LocalXAxis => _localXAxis;

	/// <summary>
	/// The desired motor speed in radians per second.
	/// </summary>
	public float MotorSpeed
	{
		get
		{
			return _motorSpeed;
		}
		set
		{
			WakeBodies();
			_motorSpeed = value;
		}
	}

	/// <summary>
	/// The maximum motor torque, usually in N-m.
	/// </summary>
	public float MaxMotorTorque
	{
		get
		{
			return _maxMotorTorque;
		}
		set
		{
			WakeBodies();
			_maxMotorTorque = value;
		}
	}

	/// <summary>
	/// Suspension frequency, zero indicates no suspension
	/// </summary>
	public float Frequency { get; set; }

	/// <summary>
	/// Suspension damping ratio, one indicates critical damping
	/// </summary>
	public float DampingRatio { get; set; }

	/// <summary>
	/// Gets the translation along the axis
	/// </summary>
	public float JointTranslation
	{
		get
		{
			Body bA = BodyA;
			Body bB = BodyB;
			Vector2 pA = bA.GetWorldPoint(LocalAnchorA);
			Vector2 pB = bB.GetWorldPoint(LocalAnchorB);
			Vector2 d = pB - pA;
			Vector2 axis = bA.GetWorldVector(ref _localXAxis);
			return Vector2.Dot(d, axis);
		}
	}

	/// <summary>
	/// Gets the angular velocity of the joint
	/// </summary>
	public float JointSpeed
	{
		get
		{
			float wA = BodyA.AngularVelocity;
			float wB = BodyB.AngularVelocity;
			return wB - wA;
		}
	}

	/// <summary>
	/// Enable/disable the joint motor.
	/// </summary>
	public bool MotorEnabled
	{
		get
		{
			return _enableMotor;
		}
		set
		{
			WakeBodies();
			_enableMotor = value;
		}
	}

	internal WheelJoint()
	{
		JointType = JointType.Wheel;
	}

	/// <summary>
	/// Constructor for WheelJoint
	/// </summary>
	/// <param name="bodyA">The first body</param>
	/// <param name="bodyB">The second body</param>
	/// <param name="anchor">The anchor point</param>
	/// <param name="axis">The axis</param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public WheelJoint(Body bodyA, Body bodyB, Vector2 anchor, Vector2 axis, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Wheel;
		if (useWorldCoordinates)
		{
			LocalAnchorA = bodyA.GetLocalPoint(anchor);
			LocalAnchorB = bodyB.GetLocalPoint(anchor);
		}
		else
		{
			LocalAnchorA = bodyA.GetLocalPoint(bodyB.GetWorldPoint(anchor));
			LocalAnchorB = anchor;
		}
		Axis = axis;
	}

	/// <summary>
	/// Gets the torque of the motor
	/// </summary>
	/// <param name="invDt">inverse delta time</param>
	public float GetMotorTorque(float invDt)
	{
		return invDt * _motorImpulse;
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		return invDt * (_impulse * _ay + _springImpulse * _ax);
	}

	public override float GetReactionTorque(float invDt)
	{
		return invDt * _motorImpulse;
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
		float mA = _invMassA;
		float mB = _invMassB;
		float iA = _invIA;
		float iB = _invIB;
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
		Vector2 rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		Vector2 rB = Complex.Multiply(LocalAnchorB - _localCenterB, ref qB);
		Vector2 d1 = cB + rB - cA - rA;
		_ay = Complex.Multiply(ref _localYAxis, ref qA);
		_sAy = MathUtils.Cross(d1 + rA, _ay);
		_sBy = MathUtils.Cross(ref rB, ref _ay);
		_mass = mA + mB + iA * _sAy * _sAy + iB * _sBy * _sBy;
		if (_mass > 0f)
		{
			_mass = 1f / _mass;
		}
		_springMass = 0f;
		_bias = 0f;
		_gamma = 0f;
		if (Frequency > 0f)
		{
			_ax = Complex.Multiply(ref _localXAxis, ref qA);
			_sAx = MathUtils.Cross(d1 + rA, _ax);
			_sBx = MathUtils.Cross(ref rB, ref _ax);
			float invMass = mA + mB + iA * _sAx * _sAx + iB * _sBx * _sBx;
			if (invMass > 0f)
			{
				_springMass = 1f / invMass;
				float C = Vector2.Dot(d1, _ax);
				float omega = (float)Math.PI * 2f * Frequency;
				float d2 = 2f * _springMass * DampingRatio * omega;
				float k = _springMass * omega * omega;
				float h = data.step.dt;
				_gamma = h * (d2 + h * k);
				if (_gamma > 0f)
				{
					_gamma = 1f / _gamma;
				}
				_bias = C * h * k * _gamma;
				_springMass = invMass + _gamma;
				if (_springMass > 0f)
				{
					_springMass = 1f / _springMass;
				}
			}
		}
		else
		{
			_springImpulse = 0f;
		}
		if (_enableMotor)
		{
			_motorMass = iA + iB;
			if (_motorMass > 0f)
			{
				_motorMass = 1f / _motorMass;
			}
		}
		else
		{
			_motorMass = 0f;
			_motorImpulse = 0f;
		}
		if (data.step.warmStarting)
		{
			_impulse *= data.step.dtRatio;
			_springImpulse *= data.step.dtRatio;
			_motorImpulse *= data.step.dtRatio;
			Vector2 P = _impulse * _ay + _springImpulse * _ax;
			float LA = _impulse * _sAy + _springImpulse * _sAx + _motorImpulse;
			float LB = _impulse * _sBy + _springImpulse * _sBx + _motorImpulse;
			vA -= _invMassA * P;
			wA -= _invIA * LA;
			vB += _invMassB * P;
			wB += _invIB * LB;
		}
		else
		{
			_impulse = 0f;
			_springImpulse = 0f;
			_motorImpulse = 0f;
		}
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
		data.velocities[_indexB].v = vB;
		data.velocities[_indexB].w = wB;
	}

	internal override void SolveVelocityConstraints(ref SolverData data)
	{
		float mA = _invMassA;
		float mB = _invMassB;
		float iA = _invIA;
		float iB = _invIB;
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		Vector2 vB = data.velocities[_indexB].v;
		float wB = data.velocities[_indexB].w;
		float Cdot = Vector2.Dot(_ax, vB - vA) + _sBx * wB - _sAx * wA;
		float impulse = (0f - _springMass) * (Cdot + _bias + _gamma * _springImpulse);
		_springImpulse += impulse;
		Vector2 P = impulse * _ax;
		float LA = impulse * _sAx;
		float LB = impulse * _sBx;
		vA -= mA * P;
		wA -= iA * LA;
		vB += mB * P;
		wB += iB * LB;
		float Cdot2 = wB - wA - _motorSpeed;
		float impulse2 = (0f - _motorMass) * Cdot2;
		float oldImpulse = _motorImpulse;
		float maxImpulse = data.step.dt * _maxMotorTorque;
		_motorImpulse = Mathx.Clamp(_motorImpulse + impulse2, 0f - maxImpulse, maxImpulse);
		impulse2 = _motorImpulse - oldImpulse;
		wA -= iA * impulse2;
		wB += iB * impulse2;
		float Cdot3 = Vector2.Dot(_ay, vB - vA) + _sBy * wB - _sAy * wA;
		float impulse3 = (0f - _mass) * Cdot3;
		_impulse += impulse3;
		Vector2 P2 = impulse3 * _ay;
		float LA2 = impulse3 * _sAy;
		float LB2 = impulse3 * _sBy;
		vA -= mA * P2;
		wA -= iA * LA2;
		vB += mB * P2;
		wB += iB * LB2;
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
		data.velocities[_indexB].v = vB;
		data.velocities[_indexB].w = wB;
	}

	internal override bool SolvePositionConstraints(ref SolverData data)
	{
		Vector2 cA = data.positions[_indexA].c;
		float aA = data.positions[_indexA].a;
		Vector2 cB = data.positions[_indexB].c;
		float aB = data.positions[_indexB].a;
		Complex qA = Complex.FromAngle(aA);
		Complex qB = Complex.FromAngle(aB);
		Vector2 rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		Vector2 rB = Complex.Multiply(LocalAnchorB - _localCenterB, ref qB);
		Vector2 d = cB - cA + rB - rA;
		Vector2 ay = Complex.Multiply(ref _localYAxis, ref qA);
		float sAy = MathUtils.Cross(d + rA, ay);
		float sBy = MathUtils.Cross(ref rB, ref ay);
		float C = Vector2.Dot(d, ay);
		float k = _invMassA + _invMassB + _invIA * _sAy * _sAy + _invIB * _sBy * _sBy;
		float impulse = ((k == 0f) ? 0f : ((0f - C) / k));
		Vector2 P = impulse * ay;
		float LA = impulse * sAy;
		float LB = impulse * sBy;
		cA -= _invMassA * P;
		aA -= _invIA * LA;
		cB += _invMassB * P;
		aB += _invIB * LB;
		data.positions[_indexA].c = cA;
		data.positions[_indexA].a = aA;
		data.positions[_indexB].c = cB;
		data.positions[_indexB].a = aB;
		return Mathx.Abs(C) <= Settings.LinearSlop;
	}
}
