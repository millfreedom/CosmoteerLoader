using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A prismatic joint. This joint provides one degree of freedom: translation
/// along an axis fixed in bodyA. Relative rotation is prevented. You can
/// use a joint limit to restrict the range of motion and a joint motor to
/// drive the motion or to model joint friction.
/// </summary>
public class PrismaticJoint : Joint
{
	private Vector2 _localXAxis;

	private Vector2 _localYAxisA;

	private Vector3 _impulse;

	private float _lowerTranslation;

	private float _upperTranslation;

	private float _maxMotorForce;

	private float _motorSpeed;

	private bool _enableLimit;

	private bool _enableMotor;

	private LimitState _limitState;

	private int _indexA;

	private int _indexB;

	private Vector2 _localCenterA;

	private Vector2 _localCenterB;

	private float _invMassA;

	private float _invMassB;

	private float _invIA;

	private float _invIB;

	private Vector2 _axis;

	private Vector2 _perp;

	private float _s1;

	private float _s2;

	private float _a1;

	private float _a2;

	private Mat33 _K;

	private float _motorMass;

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
	/// Get the current joint translation, usually in meters.
	/// </summary>
	/// <value></value>
	public float JointTranslation
	{
		get
		{
			Vector2 d = BodyB.GetWorldPoint(LocalAnchorB) - BodyA.GetWorldPoint(LocalAnchorA);
			Vector2 axis = BodyA.GetWorldVector(ref _localXAxis);
			return Vector2.Dot(d, axis);
		}
	}

	/// <summary>
	/// Get the current joint translation speed, usually in meters per second.
	/// </summary>
	/// <value></value>
	public float JointSpeed
	{
		get
		{
			Transform xf1 = BodyA.GetTransform();
			Transform xf2 = BodyB.GetTransform();
			Vector2 r1 = Complex.Multiply(LocalAnchorA - BodyA.LocalCenter, ref xf1.q);
			Vector2 r2 = Complex.Multiply(LocalAnchorB - BodyB.LocalCenter, ref xf2.q);
			Vector2 p1 = BodyA._sweep.C + r1;
			Vector2 p2 = BodyB._sweep.C + r2;
			Vector2 d = p2 - p1;
			Vector2 axis = BodyA.GetWorldVector(ref _localXAxis);
			Vector2 v1 = BodyA._linearVelocity;
			Vector2 v2 = BodyB._linearVelocity;
			float w1 = BodyA._angularVelocity;
			float w2 = BodyB._angularVelocity;
			return Vector2.Dot(d, MathUtils.Cross(w1, ref axis)) + Vector2.Dot(axis, v2 + MathUtils.Cross(w2, ref r2) - v1 - MathUtils.Cross(w1, ref r1));
		}
	}

	/// <summary>
	/// Is the joint limit enabled?
	/// </summary>
	/// <value><c>true</c> if [limit enabled]; otherwise, <c>false</c>.</value>
	public bool LimitEnabled
	{
		get
		{
			return _enableLimit;
		}
		set
		{
			if (value != _enableLimit)
			{
				WakeBodies();
				_enableLimit = value;
				_impulse.Z = 0f;
			}
		}
	}

	/// <summary>
	/// Get the lower joint limit, usually in meters.
	/// </summary>
	/// <value></value>
	public float LowerLimit
	{
		get
		{
			return _lowerTranslation;
		}
		set
		{
			if (value != _lowerTranslation)
			{
				WakeBodies();
				_lowerTranslation = value;
				_impulse.Z = 0f;
			}
		}
	}

	/// <summary>
	/// Get the upper joint limit, usually in meters.
	/// </summary>
	/// <value></value>
	public float UpperLimit
	{
		get
		{
			return _upperTranslation;
		}
		set
		{
			if (value != _upperTranslation)
			{
				WakeBodies();
				_upperTranslation = value;
				_impulse.Z = 0f;
			}
		}
	}

	/// <summary>
	/// Is the joint motor enabled?
	/// </summary>
	/// <value><c>true</c> if [motor enabled]; otherwise, <c>false</c>.</value>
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

	/// <summary>
	/// Set the motor speed, usually in meters per second.
	/// </summary>
	/// <value>The speed.</value>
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
	/// Set the maximum motor force, usually in N.
	/// </summary>
	/// <value>The force.</value>
	public float MaxMotorForce
	{
		get
		{
			return _maxMotorForce;
		}
		set
		{
			WakeBodies();
			_maxMotorForce = value;
		}
	}

	/// <summary>
	/// Get the current motor impulse, usually in N.
	/// </summary>
	/// <value></value>
	public float MotorImpulse { get; set; }

	/// <summary>
	/// The axis at which the joint moves.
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
			_localXAxis = Vector2.Normalize(_localXAxis);
			_localYAxisA = MathUtils.Cross(1f, ref _localXAxis);
		}
	}

	/// <summary>
	/// The axis in local coordinates relative to BodyA
	/// </summary>
	public Vector2 LocalXAxis => _localXAxis;

	/// <summary>
	/// The reference angle.
	/// </summary>
	public float ReferenceAngle { get; set; }

	internal PrismaticJoint()
	{
		JointType = JointType.Prismatic;
	}

	/// <summary>
	/// This requires defining a line of
	/// motion using an axis and an anchor point. The definition uses local
	/// anchor points and a local axis so that the initial configuration
	/// can violate the constraint slightly. The joint translation is zero
	/// when the local anchor points coincide in world space. Using local
	/// anchors and a local axis helps when saving and loading a game.
	/// </summary>
	/// <param name="bodyA">The first body.</param>
	/// <param name="bodyB">The second body.</param>
	/// <param name="anchorA">The first body anchor.</param>
	/// <param name="anchorB">The second body anchor.</param>
	/// <param name="axis">The axis.</param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public PrismaticJoint(Body bodyA, Body bodyB, Vector2 anchorA, Vector2 anchorB, Vector2 axis, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		Initialize(anchorA, anchorB, axis, useWorldCoordinates);
	}

	public PrismaticJoint(Body bodyA, Body bodyB, Vector2 anchor, Vector2 axis, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		Initialize(anchor, anchor, axis, useWorldCoordinates);
	}

	private void Initialize(Vector2 localAnchorA, Vector2 localAnchorB, Vector2 axis, bool useWorldCoordinates)
	{
		JointType = JointType.Prismatic;
		if (useWorldCoordinates)
		{
			LocalAnchorA = BodyA.GetLocalPoint(localAnchorA);
			LocalAnchorB = BodyB.GetLocalPoint(localAnchorB);
		}
		else
		{
			LocalAnchorA = localAnchorA;
			LocalAnchorB = localAnchorB;
		}
		Axis = axis;
		ReferenceAngle = BodyB.Rotation - BodyA.Rotation;
		_limitState = LimitState.Inactive;
	}

	/// <summary>
	/// Set the joint limits, usually in meters.
	/// </summary>
	/// <param name="lower">The lower limit</param>
	/// <param name="upper">The upper limit</param>
	public void SetLimits(float lower, float upper)
	{
		if (upper != _upperTranslation || lower != _lowerTranslation)
		{
			WakeBodies();
			_upperTranslation = upper;
			_lowerTranslation = lower;
			_impulse.Z = 0f;
		}
	}

	/// <summary>
	/// Gets the motor force.
	/// </summary>
	/// <param name="invDt">The inverse delta time</param>
	public float GetMotorForce(float invDt)
	{
		return invDt * MotorImpulse;
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		return invDt * (_impulse.X * _perp + (MotorImpulse + _impulse.Z) * _axis);
	}

	public override float GetReactionTorque(float invDt)
	{
		return invDt * _impulse.Y;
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
		Vector2 rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		Vector2 rB = Complex.Multiply(LocalAnchorB - _localCenterB, ref qB);
		Vector2 d = cB - cA + rB - rA;
		float mA = _invMassA;
		float mB = _invMassB;
		float iA = _invIA;
		float iB = _invIB;
		_axis = Complex.Multiply(ref _localXAxis, ref qA);
		_a1 = MathUtils.Cross(d + rA, _axis);
		_a2 = MathUtils.Cross(ref rB, ref _axis);
		_motorMass = mA + mB + iA * _a1 * _a1 + iB * _a2 * _a2;
		if (_motorMass > 0f)
		{
			_motorMass = 1f / _motorMass;
		}
		_perp = Complex.Multiply(ref _localYAxisA, ref qA);
		_s1 = MathUtils.Cross(d + rA, _perp);
		_s2 = MathUtils.Cross(ref rB, ref _perp);
		float k11 = mA + mB + iA * _s1 * _s1 + iB * _s2 * _s2;
		float k12 = iA * _s1 + iB * _s2;
		float k13 = iA * _s1 * _a1 + iB * _s2 * _a2;
		float k22 = iA + iB;
		if (k22 == 0f)
		{
			k22 = 1f;
		}
		float k23 = iA * _a1 + iB * _a2;
		float k33 = mA + mB + iA * _a1 * _a1 + iB * _a2 * _a2;
		_K.ex = new Vector3(k11, k12, k13);
		_K.ey = new Vector3(k12, k22, k23);
		_K.ez = new Vector3(k13, k23, k33);
		if (_enableLimit)
		{
			float jointTranslation = Vector2.Dot(_axis, d);
			if (Mathx.Abs(_upperTranslation - _lowerTranslation) < 2f * Settings.LinearSlop)
			{
				_limitState = LimitState.Equal;
			}
			else if (jointTranslation <= _lowerTranslation)
			{
				if (_limitState != LimitState.AtLower)
				{
					_limitState = LimitState.AtLower;
					_impulse.Z = 0f;
				}
			}
			else if (jointTranslation >= _upperTranslation)
			{
				if (_limitState != LimitState.AtUpper)
				{
					_limitState = LimitState.AtUpper;
					_impulse.Z = 0f;
				}
			}
			else
			{
				_limitState = LimitState.Inactive;
				_impulse.Z = 0f;
			}
		}
		else
		{
			_limitState = LimitState.Inactive;
			_impulse.Z = 0f;
		}
		if (!_enableMotor)
		{
			MotorImpulse = 0f;
		}
		if (data.step.warmStarting)
		{
			_impulse *= data.step.dtRatio;
			MotorImpulse *= data.step.dtRatio;
			Vector2 P = _impulse.X * _perp + (MotorImpulse + _impulse.Z) * _axis;
			float LA = _impulse.X * _s1 + _impulse.Y + (MotorImpulse + _impulse.Z) * _a1;
			float LB = _impulse.X * _s2 + _impulse.Y + (MotorImpulse + _impulse.Z) * _a2;
			vA -= mA * P;
			wA -= iA * LA;
			vB += mB * P;
			wB += iB * LB;
		}
		else
		{
			_impulse = Vector3.Zero;
			MotorImpulse = 0f;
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
		if (_enableMotor && _limitState != LimitState.Equal)
		{
			float Cdot = Vector2.Dot(_axis, vB - vA) + _a2 * wB - _a1 * wA;
			float impulse = _motorMass * (_motorSpeed - Cdot);
			float oldImpulse = MotorImpulse;
			float maxImpulse = data.step.dt * _maxMotorForce;
			MotorImpulse = Mathx.Clamp(MotorImpulse + impulse, 0f - maxImpulse, maxImpulse);
			impulse = MotorImpulse - oldImpulse;
			Vector2 P = impulse * _axis;
			float LA = impulse * _a1;
			float LB = impulse * _a2;
			vA -= mA * P;
			wA -= iA * LA;
			vB += mB * P;
			wB += iB * LB;
		}
		Vector2 Cdot2 = new Vector2
		{
			X = Vector2.Dot(_perp, vB - vA) + _s2 * wB - _s1 * wA,
			Y = wB - wA
		};
		if (_enableLimit && _limitState != LimitState.Inactive)
		{
			float Cdot3 = Vector2.Dot(_axis, vB - vA) + _a2 * wB - _a1 * wA;
			Vector3 Cdot4 = new Vector3(Cdot2.X, Cdot2.Y, Cdot3);
			Vector3 f1 = _impulse;
			Vector3 df = _K.Solve33(-Cdot4);
			_impulse += df;
			if (_limitState == LimitState.AtLower)
			{
				_impulse.Z = Mathx.Max(_impulse.Z, 0f);
			}
			else if (_limitState == LimitState.AtUpper)
			{
				_impulse.Z = Mathx.Min(_impulse.Z, 0f);
			}
			Vector2 b = -Cdot2 - (_impulse.Z - f1.Z) * new Vector2(_K.ez.X, _K.ez.Y);
			Vector2 f2r = _K.Solve22(b) + new Vector2(f1.X, f1.Y);
			_impulse.X = f2r.X;
			_impulse.Y = f2r.Y;
			df = _impulse - f1;
			Vector2 P2 = df.X * _perp + df.Z * _axis;
			float LA2 = df.X * _s1 + df.Y + df.Z * _a1;
			float LB2 = df.X * _s2 + df.Y + df.Z * _a2;
			vA -= mA * P2;
			wA -= iA * LA2;
			vB += mB * P2;
			wB += iB * LB2;
		}
		else
		{
			Vector2 df2 = _K.Solve22(-Cdot2);
			_impulse.X += df2.X;
			_impulse.Y += df2.Y;
			Vector2 P3 = df2.X * _perp;
			float LA3 = df2.X * _s1 + df2.Y;
			float LB3 = df2.X * _s2 + df2.Y;
			vA -= mA * P3;
			wA -= iA * LA3;
			vB += mB * P3;
			wB += iB * LB3;
		}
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
		float mA = _invMassA;
		float mB = _invMassB;
		float iA = _invIA;
		float iB = _invIB;
		Vector2 rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		Vector2 rB = Complex.Multiply(LocalAnchorB - _localCenterB, ref qB);
		Vector2 d = cB + rB - cA - rA;
		Vector2 axis = Complex.Multiply(ref _localXAxis, ref qA);
		float a1 = MathUtils.Cross(d + rA, axis);
		float a2 = MathUtils.Cross(ref rB, ref axis);
		Vector2 perp = Complex.Multiply(ref _localYAxisA, ref qA);
		float s1 = MathUtils.Cross(d + rA, perp);
		float s2 = MathUtils.Cross(ref rB, ref perp);
		Vector2 C1 = new Vector2
		{
			X = Vector2.Dot(perp, d),
			Y = aB - aA - ReferenceAngle
		};
		float linearError = Mathx.Abs(C1.X);
		float angularError = Mathx.Abs(C1.Y);
		bool active = false;
		float C2 = 0f;
		if (_enableLimit)
		{
			float translation = Vector2.Dot(axis, d);
			if (Mathx.Abs(_upperTranslation - _lowerTranslation) < 2f * Settings.LinearSlop)
			{
				C2 = Mathx.Clamp(translation, 0f - Settings.MaxLinearCorrection, Settings.MaxLinearCorrection);
				linearError = Mathx.Max(linearError, Mathx.Abs(translation));
				active = true;
			}
			else if (translation <= _lowerTranslation)
			{
				C2 = Mathx.Clamp(translation - _lowerTranslation + Settings.LinearSlop, 0f - Settings.MaxLinearCorrection, 0f);
				linearError = Mathx.Max(linearError, _lowerTranslation - translation);
				active = true;
			}
			else if (translation >= _upperTranslation)
			{
				C2 = Mathx.Clamp(translation - _upperTranslation - Settings.LinearSlop, 0f, Settings.MaxLinearCorrection);
				linearError = Mathx.Max(linearError, translation - _upperTranslation);
				active = true;
			}
		}
		Vector3 impulse;
		if (active)
		{
			float k11 = mA + mB + iA * s1 * s1 + iB * s2 * s2;
			float k12 = iA * s1 + iB * s2;
			float k13 = iA * s1 * a1 + iB * s2 * a2;
			float k22 = iA + iB;
			if (k22 == 0f)
			{
				k22 = 1f;
			}
			float k23 = iA * a1 + iB * a2;
			float k33 = mA + mB + iA * a1 * a1 + iB * a2 * a2;
			impulse = new Mat33
			{
				ex = new Vector3(k11, k12, k13),
				ey = new Vector3(k12, k22, k23),
				ez = new Vector3(k13, k23, k33)
			}.Solve33(-new Vector3
			{
				X = C1.X,
				Y = C1.Y,
				Z = C2
			});
		}
		else
		{
			float k34 = mA + mB + iA * s1 * s1 + iB * s2 * s2;
			float k35 = iA * s1 + iB * s2;
			float k36 = iA + iB;
			if (k36 == 0f)
			{
				k36 = 1f;
			}
			Vector2 impulse2 = new Mat22
			{
				ex = new Vector2(k34, k35),
				ey = new Vector2(k35, k36)
			}.Solve(-C1);
			impulse = new Vector3
			{
				X = impulse2.X,
				Y = impulse2.Y,
				Z = 0f
			};
		}
		Vector2 P = impulse.X * perp + impulse.Z * axis;
		float LA = impulse.X * s1 + impulse.Y + impulse.Z * a1;
		float LB = impulse.X * s2 + impulse.Y + impulse.Z * a2;
		cA -= mA * P;
		aA -= iA * LA;
		cB += mB * P;
		aB += iB * LB;
		data.positions[_indexA].c = cA;
		data.positions[_indexA].a = aA;
		data.positions[_indexB].c = cB;
		data.positions[_indexB].a = aB;
		if (linearError <= Settings.LinearSlop)
		{
			return angularError <= Settings.AngularSlop;
		}
		return false;
	}
}
