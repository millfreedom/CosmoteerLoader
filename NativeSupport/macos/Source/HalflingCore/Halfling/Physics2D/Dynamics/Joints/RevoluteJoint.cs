using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A revolute joint constrains to bodies to share a common point while they
/// are free to rotate about the point. The relative rotation about the shared
/// point is the joint angle. You can limit the relative rotation with
/// a joint limit that specifies a lower and upper angle. You can use a motor
/// to drive the relative rotation about the shared point. A maximum motor torque
/// is provided so that infinite forces are not generated.
/// </summary>
public class RevoluteJoint : Joint
{
	private Vector3 _impulse;

	private float _motorImpulse;

	private bool _enableMotor;

	private float _maxMotorTorque;

	private float _motorSpeed;

	private bool _enableLimit;

	private float _lowerAngle;

	private float _upperAngle;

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

	private Mat33 _mass;

	private float _motorMass;

	private LimitState _limitState;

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
	/// The referance angle computed as BodyB angle minus BodyA angle.
	/// </summary>
	public float ReferenceAngle
	{
		get
		{
			return field;
		}
		set
		{
			WakeBodies();
			field = value;
		}
	}

	/// <summary>
	/// Get the current joint angle in radians.
	/// </summary>
	public float JointAngle => BodyB._sweep.A - BodyA._sweep.A - ReferenceAngle;

	/// <summary>
	/// Get the current joint angle speed in radians per second.
	/// </summary>
	public float JointSpeed => BodyB._angularVelocity - BodyA._angularVelocity;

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
			if (_enableLimit != value)
			{
				WakeBodies();
				_enableLimit = value;
				_impulse.Z = 0f;
			}
		}
	}

	/// <summary>
	/// Get the lower joint limit in radians.
	/// </summary>
	public float LowerLimit
	{
		get
		{
			return _lowerAngle;
		}
		set
		{
			if (_lowerAngle != value)
			{
				WakeBodies();
				_lowerAngle = value;
				_impulse.Z = 0f;
			}
		}
	}

	/// <summary>
	/// Get the upper joint limit in radians.
	/// </summary>
	public float UpperLimit
	{
		get
		{
			return _upperAngle;
		}
		set
		{
			if (_upperAngle != value)
			{
				WakeBodies();
				_upperAngle = value;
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
	/// Get or set the motor speed in radians per second.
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
	/// Get or set the maximum motor torque, usually in N-m.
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
	/// Get or set the current motor impulse, usually in N-m.
	/// </summary>
	public float MotorImpulse
	{
		get
		{
			return _motorImpulse;
		}
		set
		{
			WakeBodies();
			_motorImpulse = value;
		}
	}

	internal RevoluteJoint()
	{
		JointType = JointType.Revolute;
	}

	/// <summary>
	/// Constructor of RevoluteJoint. 
	/// </summary>
	/// <param name="bodyA">The first body.</param>
	/// <param name="bodyB">The second body.</param>
	/// <param name="anchorA">The first body anchor.</param>
	/// <param name="anchorB">The second anchor.</param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public RevoluteJoint(Body bodyA, Body bodyB, Vector2 anchorA, Vector2 anchorB, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Revolute;
		if (useWorldCoordinates)
		{
			LocalAnchorA = BodyA.GetLocalPoint(anchorA);
			LocalAnchorB = BodyB.GetLocalPoint(anchorB);
		}
		else
		{
			LocalAnchorA = anchorA;
			LocalAnchorB = anchorB;
		}
		ReferenceAngle = BodyB.Rotation - BodyA.Rotation;
		_impulse = Vector3.Zero;
		_limitState = LimitState.Inactive;
	}

	/// <summary>
	/// Constructor of RevoluteJoint. 
	/// </summary>
	/// <param name="bodyA">The first body.</param>
	/// <param name="bodyB">The second body.</param>
	/// <param name="anchor">The shared anchor.</param>
	/// <param name="useWorldCoordinates"></param>
	public RevoluteJoint(Body bodyA, Body bodyB, Vector2 anchor, bool useWorldCoordinates = false)
		: this(bodyA, bodyB, anchor, anchor, useWorldCoordinates)
	{
	}

	/// <summary>
	/// Set the joint limits, usually in meters.
	/// </summary>
	/// <param name="lower">The lower limit</param>
	/// <param name="upper">The upper limit</param>
	public void SetLimits(float lower, float upper)
	{
		if (lower != _lowerAngle || upper != _upperAngle)
		{
			WakeBodies();
			_upperAngle = upper;
			_lowerAngle = lower;
			_impulse.Z = 0f;
		}
	}

	/// <summary>
	/// Gets the motor torque in N-m.
	/// </summary>
	/// <param name="invDt">The inverse delta time</param>
	public float GetMotorTorque(float invDt)
	{
		return invDt * _motorImpulse;
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		Vector2 p = new Vector2(_impulse.X, _impulse.Y);
		return invDt * p;
	}

	public override float GetReactionTorque(float invDt)
	{
		return invDt * _impulse.Z;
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
		bool fixedRotation = iA + iB == 0f;
		_mass.ex.X = mA + mB + _rA.Y * _rA.Y * iA + _rB.Y * _rB.Y * iB;
		_mass.ey.X = (0f - _rA.Y) * _rA.X * iA - _rB.Y * _rB.X * iB;
		_mass.ez.X = (0f - _rA.Y) * iA - _rB.Y * iB;
		_mass.ex.Y = _mass.ey.X;
		_mass.ey.Y = mA + mB + _rA.X * _rA.X * iA + _rB.X * _rB.X * iB;
		_mass.ez.Y = _rA.X * iA + _rB.X * iB;
		_mass.ex.Z = _mass.ez.X;
		_mass.ey.Z = _mass.ez.Y;
		_mass.ez.Z = iA + iB;
		_motorMass = iA + iB;
		if (_motorMass > 0f)
		{
			_motorMass = 1f / _motorMass;
		}
		if (!_enableMotor | fixedRotation)
		{
			_motorImpulse = 0f;
		}
		if (_enableLimit && !fixedRotation)
		{
			float jointAngle = aB - aA - ReferenceAngle;
			if (Mathx.Abs(_upperAngle - _lowerAngle) < 2f * Settings.AngularSlop)
			{
				_limitState = LimitState.Equal;
			}
			else if (jointAngle <= _lowerAngle)
			{
				if (_limitState != LimitState.AtLower)
				{
					_impulse.Z = 0f;
				}
				_limitState = LimitState.AtLower;
			}
			else if (jointAngle >= _upperAngle)
			{
				if (_limitState != LimitState.AtUpper)
				{
					_impulse.Z = 0f;
				}
				_limitState = LimitState.AtUpper;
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
		}
		if (data.step.warmStarting)
		{
			_impulse *= data.step.dtRatio;
			_motorImpulse *= data.step.dtRatio;
			Vector2 P = new Vector2(_impulse.X, _impulse.Y);
			vA -= mA * P;
			wA -= iA * (MathUtils.Cross(ref _rA, ref P) + MotorImpulse + _impulse.Z);
			vB += mB * P;
			wB += iB * (MathUtils.Cross(ref _rB, ref P) + MotorImpulse + _impulse.Z);
		}
		else
		{
			_impulse = Vector3.Zero;
			_motorImpulse = 0f;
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
		bool fixedRotation = iA + iB == 0f;
		if (_enableMotor && _limitState != LimitState.Equal && !fixedRotation)
		{
			float Cdot = wB - wA - _motorSpeed;
			float impulse = _motorMass * (0f - Cdot);
			float oldImpulse = _motorImpulse;
			float maxImpulse = data.step.dt * _maxMotorTorque;
			_motorImpulse = Mathx.Clamp(_motorImpulse + impulse, 0f - maxImpulse, maxImpulse);
			impulse = _motorImpulse - oldImpulse;
			wA -= iA * impulse;
			wB += iB * impulse;
		}
		if (_enableLimit && _limitState != LimitState.Inactive && !fixedRotation)
		{
			Vector2 Cdot2 = vB + MathUtils.Cross(wB, ref _rB) - vA - MathUtils.Cross(wA, ref _rA);
			float Cdot3 = wB - wA;
			Vector3 Cdot4 = new Vector3(Cdot2.X, Cdot2.Y, Cdot3);
			Vector3 impulse2 = -_mass.Solve33(Cdot4);
			if (_limitState == LimitState.Equal)
			{
				_impulse += impulse2;
			}
			else if (_limitState == LimitState.AtLower)
			{
				float newImpulse = _impulse.Z + impulse2.Z;
				if (newImpulse < 0f)
				{
					Vector2 rhs = -Cdot2 + _impulse.Z * new Vector2(_mass.ez.X, _mass.ez.Y);
					Vector2 reduced = _mass.Solve22(rhs);
					impulse2.X = reduced.X;
					impulse2.Y = reduced.Y;
					impulse2.Z = 0f - _impulse.Z;
					_impulse.X += reduced.X;
					_impulse.Y += reduced.Y;
					_impulse.Z = 0f;
				}
				else
				{
					_impulse += impulse2;
				}
			}
			else if (_limitState == LimitState.AtUpper)
			{
				float newImpulse2 = _impulse.Z + impulse2.Z;
				if (newImpulse2 > 0f)
				{
					Vector2 rhs2 = -Cdot2 + _impulse.Z * new Vector2(_mass.ez.X, _mass.ez.Y);
					Vector2 reduced2 = _mass.Solve22(rhs2);
					impulse2.X = reduced2.X;
					impulse2.Y = reduced2.Y;
					impulse2.Z = 0f - _impulse.Z;
					_impulse.X += reduced2.X;
					_impulse.Y += reduced2.Y;
					_impulse.Z = 0f;
				}
				else
				{
					_impulse += impulse2;
				}
			}
			Vector2 P = new Vector2(impulse2.X, impulse2.Y);
			vA -= mA * P;
			wA -= iA * (MathUtils.Cross(ref _rA, ref P) + impulse2.Z);
			vB += mB * P;
			wB += iB * (MathUtils.Cross(ref _rB, ref P) + impulse2.Z);
		}
		else
		{
			Vector2 Cdot5 = vB + MathUtils.Cross(wB, ref _rB) - vA - MathUtils.Cross(wA, ref _rA);
			Vector2 impulse3 = _mass.Solve22(-Cdot5);
			_impulse.X += impulse3.X;
			_impulse.Y += impulse3.Y;
			vA -= mA * impulse3;
			wA -= iA * MathUtils.Cross(ref _rA, ref impulse3);
			vB += mB * impulse3;
			wB += iB * MathUtils.Cross(ref _rB, ref impulse3);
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
		float angularError = 0f;
		bool fixedRotation = _invIA + _invIB == 0f;
		if (_enableLimit && _limitState != LimitState.Inactive && !fixedRotation)
		{
			float angle = aB - aA - ReferenceAngle;
			float limitImpulse = 0f;
			if (_limitState == LimitState.Equal)
			{
				float C = Mathx.Clamp(angle - _lowerAngle, 0f - Settings.MaxAngularCorrection, Settings.MaxAngularCorrection);
				limitImpulse = (0f - _motorMass) * C;
				angularError = Mathx.Abs(C);
			}
			else if (_limitState == LimitState.AtLower)
			{
				float C2 = angle - _lowerAngle;
				angularError = 0f - C2;
				C2 = Mathx.Clamp(C2 + Settings.AngularSlop, 0f - Settings.MaxAngularCorrection, 0f);
				limitImpulse = (0f - _motorMass) * C2;
			}
			else if (_limitState == LimitState.AtUpper)
			{
				float C3 = angle - _upperAngle;
				angularError = C3;
				C3 = Mathx.Clamp(C3 - Settings.AngularSlop, 0f, Settings.MaxAngularCorrection);
				limitImpulse = (0f - _motorMass) * C3;
			}
			aA -= _invIA * limitImpulse;
			aB += _invIB * limitImpulse;
		}
		Complex qA = Complex.FromAngle(aA);
		Complex qB = Complex.FromAngle(aB);
		Vector2 rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		Vector2 rB = Complex.Multiply(LocalAnchorB - _localCenterB, ref qB);
		Vector2 C4 = cB + rB - cA - rA;
		float positionError = C4.Length();
		float mA = _invMassA;
		float mB = _invMassB;
		float iA = _invIA;
		float iB = _invIB;
		Mat22 K = default;
		K.ex.X = mA + mB + iA * rA.Y * rA.Y + iB * rB.Y * rB.Y;
		K.ex.Y = (0f - iA) * rA.X * rA.Y - iB * rB.X * rB.Y;
		K.ey.X = K.ex.Y;
		K.ey.Y = mA + mB + iA * rA.X * rA.X + iB * rB.X * rB.X;
		Vector2 impulse = -K.Solve(C4);
		cA -= mA * impulse;
		aA -= iA * MathUtils.Cross(ref rA, ref impulse);
		cB += mB * impulse;
		aB += iB * MathUtils.Cross(ref rB, ref impulse);
		data.positions[_indexA].c = cA;
		data.positions[_indexA].a = aA;
		data.positions[_indexB].c = cB;
		data.positions[_indexB].a = aB;
		if (positionError <= Settings.LinearSlop)
		{
			return angularError <= Settings.AngularSlop;
		}
		return false;
	}
}
