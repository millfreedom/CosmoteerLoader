using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A weld joint essentially glues two bodies together. A weld joint may
/// distort somewhat because the island constraint solver is approximate.
///
/// The joint is soft constraint based, which means the two bodies will move
/// relative to each other, when a force is applied. To combine two bodies
/// in a rigid fashion, combine the fixtures to a single body instead.
/// </summary>
public class WeldJoint : Joint
{
	private Vector3 _impulse;

	private float _gamma;

	private float _bias;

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
	/// The bodyB angle minus bodyA angle in the reference state (radians).
	/// </summary>
	public float ReferenceAngle { get; set; }

	/// <summary>
	/// The frequency of the joint. A higher frequency means a stiffer joint, but
	/// a too high value can cause the joint to oscillate.
	/// Default is 0, which means the joint does no spring calculations.
	/// </summary>
	public float FrequencyHz { get; set; }

	/// <summary>
	/// The damping on the joint. The damping is only used when
	/// the joint has a frequency (&gt; 0). A higher value means more damping.
	/// </summary>
	public float DampingRatio { get; set; }

	internal WeldJoint()
	{
		JointType = JointType.Weld;
	}

	/// <summary>
	/// You need to specify an anchor point where they are attached.
	/// The position of the anchor point is important for computing the reaction torque.
	/// </summary>
	/// <param name="bodyA">The first body</param>
	/// <param name="bodyB">The second body</param>
	/// <param name="anchorA">The first body anchor.</param>
	/// <param name="anchorB">The second body anchor.</param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public WeldJoint(Body bodyA, Body bodyB, Vector2 anchorA, Vector2 anchorB, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Weld;
		if (useWorldCoordinates)
		{
			LocalAnchorA = bodyA.GetLocalPoint(anchorA);
			LocalAnchorB = bodyB.GetLocalPoint(anchorB);
		}
		else
		{
			LocalAnchorA = anchorA;
			LocalAnchorB = anchorB;
		}
		ReferenceAngle = BodyB.Rotation - BodyA.Rotation;
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		return invDt * new Vector2(_impulse.X, _impulse.Y);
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
		Mat33 K = default;
		K.ex.X = mA + mB + _rA.Y * _rA.Y * iA + _rB.Y * _rB.Y * iB;
		K.ey.X = (0f - _rA.Y) * _rA.X * iA - _rB.Y * _rB.X * iB;
		K.ez.X = (0f - _rA.Y) * iA - _rB.Y * iB;
		K.ex.Y = K.ey.X;
		K.ey.Y = mA + mB + _rA.X * _rA.X * iA + _rB.X * _rB.X * iB;
		K.ez.Y = _rA.X * iA + _rB.X * iB;
		K.ex.Z = K.ez.X;
		K.ey.Z = K.ez.Y;
		K.ez.Z = iA + iB;
		if (FrequencyHz > 0f)
		{
			K.GetInverse22(ref _mass);
			float invM = iA + iB;
			float m = ((invM > 0f) ? (1f / invM) : 0f);
			float C = aB - aA - ReferenceAngle;
			float omega = (float)Math.PI * 2f * FrequencyHz;
			float d = 2f * m * DampingRatio * omega;
			float k = m * omega * omega;
			float h = data.step.dt;
			_gamma = h * (d + h * k);
			_gamma = ((_gamma != 0f) ? (1f / _gamma) : 0f);
			_bias = C * h * k * _gamma;
			invM += _gamma;
			_mass.ez.Z = ((invM != 0f) ? (1f / invM) : 0f);
		}
		else if (K.ez.Z == 0f)
		{
			K.GetInverse22(ref _mass);
			_gamma = 0f;
			_bias = 0f;
		}
		else
		{
			K.GetSymInverse33(ref _mass);
			_gamma = 0f;
			_bias = 0f;
		}
		if (data.step.warmStarting)
		{
			_impulse *= data.step.dtRatio;
			Vector2 P = new Vector2(_impulse.X, _impulse.Y);
			vA -= mA * P;
			wA -= iA * (MathUtils.Cross(ref _rA, ref P) + _impulse.Z);
			vB += mB * P;
			wB += iB * (MathUtils.Cross(ref _rB, ref P) + _impulse.Z);
		}
		else
		{
			_impulse = Vector3.Zero;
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
		if (FrequencyHz > 0f)
		{
			float Cdot2 = wB - wA;
			float impulse2 = (0f - _mass.ez.Z) * (Cdot2 + _bias + _gamma * _impulse.Z);
			_impulse.Z += impulse2;
			wA -= iA * impulse2;
			wB += iB * impulse2;
			Vector2 Cdot3 = vB + MathUtils.Cross(wB, ref _rB) - vA - MathUtils.Cross(wA, ref _rA);
			Vector2 impulse3 = -MathUtils.Mul22(_mass, Cdot3);
			_impulse.X += impulse3.X;
			_impulse.Y += impulse3.Y;
			Vector2 P = impulse3;
			vA -= mA * P;
			wA -= iA * MathUtils.Cross(ref _rA, ref P);
			vB += mB * P;
			wB += iB * MathUtils.Cross(ref _rB, ref P);
		}
		else
		{
			Vector2 Cdot4 = vB + MathUtils.Cross(wB, ref _rB) - vA - MathUtils.Cross(wA, ref _rA);
			float Cdot5 = wB - wA;
			Vector3 impulse4 = -MathUtils.Mul(v: new Vector3(Cdot4.X, Cdot4.Y, Cdot5), A: _mass);
			_impulse += impulse4;
			Vector2 P2 = new Vector2(impulse4.X, impulse4.Y);
			vA -= mA * P2;
			wA -= iA * (MathUtils.Cross(ref _rA, ref P2) + impulse4.Z);
			vB += mB * P2;
			wB += iB * (MathUtils.Cross(ref _rB, ref P2) + impulse4.Z);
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
		Mat33 K = default;
		K.ex.X = mA + mB + rA.Y * rA.Y * iA + rB.Y * rB.Y * iB;
		K.ey.X = (0f - rA.Y) * rA.X * iA - rB.Y * rB.X * iB;
		K.ez.X = (0f - rA.Y) * iA - rB.Y * iB;
		K.ex.Y = K.ey.X;
		K.ey.Y = mA + mB + rA.X * rA.X * iA + rB.X * rB.X * iB;
		K.ez.Y = rA.X * iA + rB.X * iB;
		K.ex.Z = K.ez.X;
		K.ey.Z = K.ez.Y;
		K.ez.Z = iA + iB;
		float positionError;
		float angularError;
		if (FrequencyHz > 0f)
		{
			Vector2 C1 = cB + rB - cA - rA;
			positionError = C1.Length();
			angularError = 0f;
			Vector2 P = -K.Solve22(C1);
			cA -= mA * P;
			aA -= iA * MathUtils.Cross(ref rA, ref P);
			cB += mB * P;
			aB += iB * MathUtils.Cross(ref rB, ref P);
		}
		else
		{
			Vector2 C2 = cB + rB - cA - rA;
			float C3 = aB - aA - ReferenceAngle;
			positionError = C2.Length();
			angularError = Mathx.Abs(C3);
			Vector3 C4 = new Vector3(C2.X, C2.Y, C3);
			Vector3 impulse3;
			if (K.ez.Z <= 0f)
			{
				Vector2 impulse2 = -K.Solve22(C2);
				impulse3 = new Vector3(impulse2.X, impulse2.Y, 0f);
			}
			else
			{
				impulse3 = -K.Solve33(C4);
			}
			Vector2 P2 = new Vector2(impulse3.X, impulse3.Y);
			cA -= mA * P2;
			aA -= iA * (MathUtils.Cross(ref rA, ref P2) + impulse3.Z);
			cB += mB * P2;
			aB += iB * (MathUtils.Cross(ref rB, ref P2) + impulse3.Z);
		}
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
