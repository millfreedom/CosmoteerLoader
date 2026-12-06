using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// The pulley joint is connected to two bodies and two fixed world points.
/// The pulley supports a ratio such that:
/// <![CDATA[length1 + ratio * length2 <= constant]]>
/// Yes, the force transmitted is scaled by the ratio.
///
/// Warning: the pulley joint can get a bit squirrelly by itself. They often
/// work better when combined with prismatic joints. You should also cover the
/// the anchor points with static shapes to prevent one side from going to zero length.
/// </summary>
public class PulleyJoint : Joint
{
	private float _impulse;

	private int _indexA;

	private int _indexB;

	private Vector2 _uA;

	private Vector2 _uB;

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
	/// The local anchor point on BodyA
	/// </summary>
	public Vector2 LocalAnchorA { get; set; }

	/// <summary>
	/// The local anchor point on BodyB
	/// </summary>
	public Vector2 LocalAnchorB { get; set; }

	/// <summary>
	/// Get the first world anchor.
	/// </summary>
	/// <value></value>
	public sealed override Vector2 WorldAnchorA { get; set; }

	/// <summary>
	/// Get the second world anchor.
	/// </summary>
	/// <value></value>
	public sealed override Vector2 WorldAnchorB { get; set; }

	/// <summary>
	/// Get the current length of the segment attached to body1.
	/// </summary>
	/// <value></value>
	public float LengthA { get; set; }

	/// <summary>
	/// Get the current length of the segment attached to body2.
	/// </summary>
	/// <value></value>
	public float LengthB { get; set; }

	/// <summary>
	/// The current length between the anchor point on BodyA and WorldAnchorA
	/// </summary>
	public float CurrentLengthA
	{
		get
		{
			Vector2 p = BodyA.GetWorldPoint(LocalAnchorA);
			Vector2 s = WorldAnchorA;
			return (p - s).Length();
		}
	}

	/// <summary>
	/// The current length between the anchor point on BodyB and WorldAnchorB
	/// </summary>
	public float CurrentLengthB
	{
		get
		{
			Vector2 p = BodyB.GetWorldPoint(LocalAnchorB);
			Vector2 s = WorldAnchorB;
			return (p - s).Length();
		}
	}

	/// <summary>
	/// Get the pulley ratio.
	/// </summary>
	/// <value></value>
	public float Ratio { get; set; }

	internal float Constant { get; set; }

	internal PulleyJoint()
	{
		JointType = JointType.Pulley;
	}

	/// <summary>
	/// Constructor for PulleyJoint.
	/// </summary>
	/// <param name="bodyA">The first body.</param>
	/// <param name="bodyB">The second body.</param>
	/// <param name="anchorA">The anchor on the first body.</param>
	/// <param name="anchorB">The anchor on the second body.</param>
	/// <param name="worldAnchorA">The world anchor for the first body.</param>
	/// <param name="worldAnchorB">The world anchor for the second body.</param>
	/// <param name="ratio">The ratio.</param>
	/// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
	public PulleyJoint(Body bodyA, Body bodyB, Vector2 anchorA, Vector2 anchorB, Vector2 worldAnchorA, Vector2 worldAnchorB, float ratio, bool useWorldCoordinates = false)
		: base(bodyA, bodyB)
	{
		JointType = JointType.Pulley;
		WorldAnchorA = worldAnchorA;
		WorldAnchorB = worldAnchorB;
		if (useWorldCoordinates)
		{
			LocalAnchorA = BodyA.GetLocalPoint(anchorA);
			LocalAnchorB = BodyB.GetLocalPoint(anchorB);
			LengthA = (anchorA - worldAnchorA).Length();
			LengthB = (anchorB - worldAnchorB).Length();
		}
		else
		{
			LocalAnchorA = anchorA;
			LocalAnchorB = anchorB;
			LengthA = (anchorA - BodyA.GetLocalPoint(worldAnchorA)).Length();
			LengthB = (anchorB - BodyB.GetLocalPoint(worldAnchorB)).Length();
		}
		Ratio = ratio;
		Constant = LengthA + ratio * LengthB;
		_impulse = 0f;
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		Vector2 P = _impulse * _uB;
		return invDt * P;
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
		_uA = cA + _rA - WorldAnchorA;
		_uB = cB + _rB - WorldAnchorB;
		float lengthA = _uA.Length();
		float lengthB = _uB.Length();
		if (lengthA > 10f * Settings.LinearSlop)
		{
			_uA *= 1f / lengthA;
		}
		else
		{
			_uA = Vector2.Zero;
		}
		if (lengthB > 10f * Settings.LinearSlop)
		{
			_uB *= 1f / lengthB;
		}
		else
		{
			_uB = Vector2.Zero;
		}
		float ruA = MathUtils.Cross(ref _rA, ref _uA);
		float ruB = MathUtils.Cross(ref _rB, ref _uB);
		float mA = _invMassA + _invIA * ruA * ruA;
		float mB = _invMassB + _invIB * ruB * ruB;
		_mass = mA + Ratio * Ratio * mB;
		if (_mass > 0f)
		{
			_mass = 1f / _mass;
		}
		if (data.step.warmStarting)
		{
			_impulse *= data.step.dtRatio;
			Vector2 PA = (0f - _impulse) * _uA;
			Vector2 PB = (0f - Ratio) * _impulse * _uB;
			vA += _invMassA * PA;
			wA += _invIA * MathUtils.Cross(ref _rA, ref PA);
			vB += _invMassB * PB;
			wB += _invIB * MathUtils.Cross(ref _rB, ref PB);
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
		float Cdot = 0f - Vector2.Dot(_uA, vpA) - Ratio * Vector2.Dot(_uB, vpB);
		float impulse = (0f - _mass) * Cdot;
		_impulse += impulse;
		Vector2 PA = (0f - impulse) * _uA;
		Vector2 PB = (0f - Ratio) * impulse * _uB;
		vA += _invMassA * PA;
		wA += _invIA * MathUtils.Cross(ref _rA, ref PA);
		vB += _invMassB * PB;
		wB += _invIB * MathUtils.Cross(ref _rB, ref PB);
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
		Vector2 uA = cA + rA - WorldAnchorA;
		Vector2 uB = cB + rB - WorldAnchorB;
		float lengthA = uA.Length();
		float lengthB = uB.Length();
		if (lengthA > 10f * Settings.LinearSlop)
		{
			uA *= 1f / lengthA;
		}
		else
		{
			uA = Vector2.Zero;
		}
		if (lengthB > 10f * Settings.LinearSlop)
		{
			uB *= 1f / lengthB;
		}
		else
		{
			uB = Vector2.Zero;
		}
		float ruA = MathUtils.Cross(ref rA, ref uA);
		float ruB = MathUtils.Cross(ref rB, ref uB);
		float mA = _invMassA + _invIA * ruA * ruA;
		float mB = _invMassB + _invIB * ruB * ruB;
		float mass = mA + Ratio * Ratio * mB;
		if (mass > 0f)
		{
			mass = 1f / mass;
		}
		float C = Constant - lengthA - Ratio * lengthB;
		float linearError = Mathx.Abs(C);
		float impulse = (0f - mass) * C;
		Vector2 PA = (0f - impulse) * uA;
		Vector2 PB = (0f - Ratio) * impulse * uB;
		cA += _invMassA * PA;
		aA += _invIA * MathUtils.Cross(ref rA, ref PA);
		cB += _invMassB * PB;
		aB += _invIB * MathUtils.Cross(ref rB, ref PB);
		data.positions[_indexA].c = cA;
		data.positions[_indexA].a = aA;
		data.positions[_indexB].c = cB;
		data.positions[_indexB].a = aB;
		return linearError < Settings.LinearSlop;
	}
}
