using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A rope joint enforces a maximum distance between two points on two bodies. It has no other effect.
/// It can be used on ropes that are made up of several connected bodies, and if there is a need to support a heavy body.
/// This joint is used for stabiliation of heavy objects on soft constraint joints.
///
/// Warning: if you attempt to change the maximum length during the simulation you will get some non-physical behavior.
/// Use the DistanceJoint instead if you want to dynamically control the length.
/// </summary>
public class RopeJoint : Joint
{
	private float _impulse;

	private float _length;

	private int _indexA;

	private int _indexB;

	private Vector2 _localCenterA;

	private Vector2 _localCenterB;

	private float _invMassA;

	private float _invMassB;

	private float _invIA;

	private float _invIB;

	private float _mass;

	private Vector2 _rA;

	private Vector2 _rB;

	private Vector2 _u;

	/// <summary>
	/// The local anchor point on BodyA
	/// </summary>
	public Vector2 LocalAnchorA { get; set; }

	/// <summary>
	/// The local anchor point on BodyB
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
			LocalAnchorA = BodyA.GetLocalPoint(value);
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
			LocalAnchorB = BodyB.GetLocalPoint(value);
		}
	}

	/// <summary>
	/// Get or set the maximum length of the rope.
	/// By default, it is the distance between the two anchor points.
	/// </summary>
	public float MaxLength { get; set; }

	/// <summary>
	/// Gets the state of the joint.
	/// </summary>
	public LimitState State { get; private set; }

	internal RopeJoint()
	{
		JointType = JointType.Rope;
	}

	/// <summary>
	/// Constructor for RopeJoint.
	/// </summary>
	/// <param name="bodyA">The first body</param>
	/// <param name="bodyB">The second body</param>
	/// <param name="anchorA">The anchor on the first body</param>
	/// <param name="anchorB">The anchor on the second body</param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public RopeJoint(Body bodyA, Body bodyB, Vector2 anchorA, Vector2 anchorB, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Rope;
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
		MaxLength = (WorldAnchorB - WorldAnchorA).Length();
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		return invDt * _impulse * _u;
	}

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
		_length = _u.Length();
		float C = _length - MaxLength;
		if (C > 0f)
		{
			State = LimitState.AtUpper;
		}
		else
		{
			State = LimitState.Inactive;
		}
		if (_length > Settings.LinearSlop)
		{
			_u *= 1f / _length;
			float crA = MathUtils.Cross(ref _rA, ref _u);
			float crB = MathUtils.Cross(ref _rB, ref _u);
			float invMass = _invMassA + _invIA * crA * crA + _invMassB + _invIB * crB * crB;
			_mass = ((invMass != 0f) ? (1f / invMass) : 0f);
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
		else
		{
			_u = Vector2.Zero;
			_mass = 0f;
			_impulse = 0f;
		}
	}

	internal override void SolveVelocityConstraints(ref SolverData data)
	{
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		Vector2 vB = data.velocities[_indexB].v;
		float wB = data.velocities[_indexB].w;
		Vector2 vpA = vA + MathUtils.Cross(wA, ref _rA);
		Vector2 vpB = vB + MathUtils.Cross(wB, ref _rB);
		float C = _length - MaxLength;
		float Cdot = Vector2.Dot(_u, vpB - vpA);
		if (C < 0f)
		{
			Cdot += data.step.inv_dt * C;
		}
		float impulse = (0f - _mass) * Cdot;
		float oldImpulse = _impulse;
		_impulse = Mathx.Min(0f, _impulse + impulse);
		impulse = _impulse - oldImpulse;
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
		float C = length - MaxLength;
		C = Mathx.Clamp(C, 0f, Settings.MaxLinearCorrection);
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
		return length - MaxLength < Settings.LinearSlop;
	}
}
