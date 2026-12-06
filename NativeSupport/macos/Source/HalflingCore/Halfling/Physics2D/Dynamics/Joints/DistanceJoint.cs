using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A distance joint rains two points on two bodies
/// to remain at a fixed distance from each other. You can view
/// this as a massless, rigid rod.
/// </summary>
public class DistanceJoint : Joint
{
	private float _bias;

	private float _gamma;

	private float _impulse;

	private int _indexA;

	private int _indexB;

	private Vector2 _u;

	private Vector2 _rA;

	private Vector2 _rB;

	private Vector2 _localCenterA;

	private Vector2 _localCenterB;

	private float _invMassA;

	private float _invMassB;

	private float _invIA;

	private float _invIB;

	private float _mass;

	/// <summary>
	/// The local anchor point relative to bodyA's origin.
	/// </summary>
	public Vector2 LocalAnchorA { get; set; }

	/// <summary>
	/// The local anchor point relative to bodyB's origin.
	/// </summary>
	public Vector2 LocalAnchorB { get; set; }

	public sealed override Vector2 WorldAnchorA
	{
		get
		{
			return BodyA.GetWorldPoint(LocalAnchorA);
		}
		set
		{
		}
	}

	public sealed override Vector2 WorldAnchorB
	{
		get
		{
			return BodyB.GetWorldPoint(LocalAnchorB);
		}
		set
		{
		}
	}

	/// <summary>
	/// The natural length between the anchor points.
	/// Manipulating the length can lead to non-physical behavior when the frequency is zero.
	/// </summary>
	public float Length { get; set; }

	/// <summary>
	/// The mass-spring-damper frequency in Hertz. A value of 0
	/// disables softness.
	/// </summary>
	public float Frequency { get; set; }

	/// <summary>
	/// The damping ratio. 0 = no damping, 1 = critical damping.
	/// </summary>
	public float DampingRatio { get; set; }

	internal DistanceJoint()
	{
		JointType = JointType.Distance;
	}

	/// <summary>
	/// This requires defining an
	/// anchor point on both bodies and the non-zero length of the
	/// distance joint. If you don't supply a length, the local anchor points
	/// is used so that the initial configuration can violate the constraint
	/// slightly. This helps when saving and loading a game.
	/// Warning Do not use a zero or short length.
	/// </summary>
	/// <param name="bodyA">The first body</param>
	/// <param name="bodyB">The second body</param>
	/// <param name="anchorA">The first body anchor</param>
	/// <param name="anchorB">The second body anchor</param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public DistanceJoint(Body bodyA, Body bodyB, Vector2 anchorA, Vector2 anchorB, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Distance;
		if (useWorldCoordinates)
		{
			LocalAnchorA = bodyA.GetLocalPoint(ref anchorA);
			LocalAnchorB = bodyB.GetLocalPoint(ref anchorB);
			Length = (anchorB - anchorA).Length();
		}
		else
		{
			LocalAnchorA = anchorA;
			LocalAnchorB = anchorB;
			Length = (BodyB.GetWorldPoint(ref anchorB) - BodyA.GetWorldPoint(ref anchorA)).Length();
		}
	}

	/// <summary>
	/// Get the reaction force given the inverse time step. Unit is N.
	/// </summary>
	/// <param name="invDt"></param>
	/// <returns></returns>
	public override Vector2 GetReactionForce(float invDt)
	{
		return invDt * _impulse * _u;
	}

	/// <summary>
	/// Get the reaction torque given the inverse time step.
	/// Unit is N*m. This is always zero for a distance joint.
	/// </summary>
	/// <param name="invDt"></param>
	/// <returns></returns>
	public override float GetReactionTorque(float invDt)
	{
		return 0f;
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
		_rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		_rB = Complex.Multiply(LocalAnchorB - _localCenterB, ref qB);
		_u = cB + _rB - cA - _rA;
		float length = _u.Length();
		if (length > Settings.LinearSlop)
		{
			_u *= 1f / length;
		}
		else
		{
			_u = Vector2.Zero;
		}
		float crAu = MathUtils.Cross(ref _rA, ref _u);
		float crBu = MathUtils.Cross(ref _rB, ref _u);
		float invMass = _invMassA + _invIA * crAu * crAu + _invMassB + _invIB * crBu * crBu;
		_mass = ((invMass != 0f) ? (1f / invMass) : 0f);
		if (Frequency > 0f)
		{
			float C = length - Length;
			float omega = (float)Math.PI * 2f * Frequency;
			float d = 2f * _mass * DampingRatio * omega;
			float k = _mass * omega * omega;
			float h = data.step.dt;
			_gamma = h * (d + h * k);
			_gamma = ((_gamma != 0f) ? (1f / _gamma) : 0f);
			_bias = C * h * k * _gamma;
			invMass += _gamma;
			_mass = ((invMass != 0f) ? (1f / invMass) : 0f);
		}
		else
		{
			_gamma = 0f;
			_bias = 0f;
		}
		if (data.step.warmStarting)
		{
			_impulse *= data.step.dtRatio;
			Vector2 P = _impulse * _u;
			vA -= _invMassA * P;
			wA -= _invIA * MathUtils.Cross(ref _rA, ref P);
			vB += _invMassB * P;
			wB += _invIB * MathUtils.Cross(ref _rB, ref P);
		}
		else
		{
			_impulse = 0f;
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
		Vector2 vpA = vA + MathUtils.Cross(wA, ref _rA);
		Vector2 vpB = vB + MathUtils.Cross(wB, ref _rB);
		float Cdot = Vector2.Dot(_u, vpB - vpA);
		float impulse = (0f - _mass) * (Cdot + _bias + _gamma * _impulse);
		_impulse += impulse;
		Vector2 P = impulse * _u;
		vA -= _invMassA * P;
		wA -= _invIA * MathUtils.Cross(ref _rA, ref P);
		vB += _invMassB * P;
		wB += _invIB * MathUtils.Cross(ref _rB, ref P);
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
		data.velocities[_indexB].v = vB;
		data.velocities[_indexB].w = wB;
	}

	internal override bool SolvePositionConstraints(ref SolverData data)
	{
		if (Frequency > 0f)
		{
			return true;
		}
		Vector2 cA = data.positions[_indexA].c;
		float aA = data.positions[_indexA].a;
		Vector2 cB = data.positions[_indexB].c;
		float aB = data.positions[_indexB].a;
		Complex qA = Complex.FromAngle(aA);
		Complex qB = Complex.FromAngle(aB);
		Vector2 rA = Complex.Multiply(LocalAnchorA - _localCenterA, ref qA);
		Vector2 rB = Complex.Multiply(LocalAnchorB - _localCenterB, ref qB);
		Vector2 u = cB + rB - cA - rA;
		float length = u.Length();
		u = Vector2.Normalize(u);
		float C = length - Length;
		C = Mathx.Clamp(C, 0f - Settings.MaxLinearCorrection, Settings.MaxLinearCorrection);
		float impulse = (0f - _mass) * C;
		Vector2 P = impulse * u;
		cA -= _invMassA * P;
		aA -= _invIA * MathUtils.Cross(ref rA, ref P);
		cB += _invMassB * P;
		aB += _invIB * MathUtils.Cross(ref rB, ref P);
		data.positions[_indexA].c = cA;
		data.positions[_indexA].a = aA;
		data.positions[_indexB].c = cB;
		data.positions[_indexB].a = aB;
		return Mathx.Abs(C) < Settings.LinearSlop;
	}
}
