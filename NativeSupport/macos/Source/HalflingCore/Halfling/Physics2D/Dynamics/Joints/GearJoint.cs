using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Dynamics.Joints;

/// <summary>
/// A gear joint is used to connect two joints together.
/// Either joint can be a revolute or prismatic joint.
/// You specify a gear ratio to bind the motions together:
/// <![CDATA[coordinate1 + ratio * coordinate2 = ant]]>
/// The ratio can be negative or positive. If one joint is a revolute joint
/// and the other joint is a prismatic joint, then the ratio will have units
/// of length or units of 1/length.
///
/// Warning: You have to manually destroy the gear joint if jointA or jointB is destroyed.
/// </summary>
public class GearJoint : Joint
{
	private JointType _typeA;

	private JointType _typeB;

	private Body _bodyA;

	private Body _bodyB;

	private Body _bodyC;

	private Body _bodyD;

	private Vector2 _localAnchorA;

	private Vector2 _localAnchorB;

	private Vector2 _localAnchorC;

	private Vector2 _localAnchorD;

	private Vector2 _localAxisC;

	private Vector2 _localAxisD;

	private float _referenceAngleA;

	private float _referenceAngleB;

	private float _constant;

	private float _ratio;

	private float _impulse;

	private int _indexA;

	private int _indexB;

	private int _indexC;

	private int _indexD;

	private Vector2 _lcA;

	private Vector2 _lcB;

	private Vector2 _lcC;

	private Vector2 _lcD;

	private float _mA;

	private float _mB;

	private float _mC;

	private float _mD;

	private float _iA;

	private float _iB;

	private float _iC;

	private float _iD;

	private Vector2 _JvAC;

	private Vector2 _JvBD;

	private float _JwA;

	private float _JwB;

	private float _JwC;

	private float _JwD;

	private float _mass;

	public override Vector2 WorldAnchorA
	{
		get
		{
			return _bodyA.GetWorldPoint(_localAnchorA);
		}
		set
		{
		}
	}

	public override Vector2 WorldAnchorB
	{
		get
		{
			return _bodyB.GetWorldPoint(_localAnchorB);
		}
		set
		{
		}
	}

	/// <summary>
	/// The gear ratio.
	/// </summary>
	public float Ratio
	{
		get
		{
			return _ratio;
		}
		set
		{
			_ratio = value;
		}
	}

	/// <summary>
	/// The first revolute/prismatic joint attached to the gear joint.
	/// </summary>
	public Joint JointA { get; private set; }

	/// <summary>
	/// The second revolute/prismatic joint attached to the gear joint.
	/// </summary>
	public Joint JointB { get; private set; }

	/// <summary>
	/// Requires two existing revolute or prismatic joints (any combination will work).
	/// The provided joints must attach a dynamic body to a static body.
	/// </summary>
	/// <param name="jointA">The first joint.</param>
	/// <param name="jointB">The second joint.</param>
	/// <param name="ratio">The ratio.</param>
	/// <param name="bodyA">The first body</param>
	/// <param name="bodyB">The second body</param>
	public GearJoint(Body bodyA, Body bodyB, Joint jointA, Joint jointB, float ratio = 1f)
	{
		JointType = JointType.Gear;
		BodyA = bodyA;
		BodyB = bodyB;
		JointA = jointA;
		JointB = jointB;
		Ratio = ratio;
		_typeA = jointA.JointType;
		_typeB = jointB.JointType;
		_bodyC = JointA.BodyA;
		_bodyA = JointA.BodyB;
		Transform xfA = _bodyA._xf;
		float aA = _bodyA._sweep.A;
		Transform xfC = _bodyC._xf;
		float aC = _bodyC._sweep.A;
		float coordinateA;
		if (_typeA == JointType.Revolute)
		{
			RevoluteJoint revolute = (RevoluteJoint)jointA;
			_localAnchorC = revolute.LocalAnchorA;
			_localAnchorA = revolute.LocalAnchorB;
			_referenceAngleA = revolute.ReferenceAngle;
			_localAxisC = Vector2.Zero;
			coordinateA = aA - aC - _referenceAngleA;
		}
		else
		{
			PrismaticJoint prismatic = (PrismaticJoint)jointA;
			_localAnchorC = prismatic.LocalAnchorA;
			_localAnchorA = prismatic.LocalAnchorB;
			_referenceAngleA = prismatic.ReferenceAngle;
			_localAxisC = prismatic.LocalXAxis;
			Vector2 pC = _localAnchorC;
			Vector2 pA = Complex.Divide(Complex.Multiply(ref _localAnchorA, ref xfA.q) + (xfA.p - xfC.p), ref xfC.q);
			coordinateA = Vector2.Dot(pA - pC, _localAxisC);
		}
		_bodyD = JointB.BodyA;
		_bodyB = JointB.BodyB;
		Transform xfB = _bodyB._xf;
		float aB = _bodyB._sweep.A;
		Transform xfD = _bodyD._xf;
		float aD = _bodyD._sweep.A;
		float coordinateB;
		if (_typeB == JointType.Revolute)
		{
			RevoluteJoint revolute2 = (RevoluteJoint)jointB;
			_localAnchorD = revolute2.LocalAnchorA;
			_localAnchorB = revolute2.LocalAnchorB;
			_referenceAngleB = revolute2.ReferenceAngle;
			_localAxisD = Vector2.Zero;
			coordinateB = aB - aD - _referenceAngleB;
		}
		else
		{
			PrismaticJoint prismatic2 = (PrismaticJoint)jointB;
			_localAnchorD = prismatic2.LocalAnchorA;
			_localAnchorB = prismatic2.LocalAnchorB;
			_referenceAngleB = prismatic2.ReferenceAngle;
			_localAxisD = prismatic2.LocalXAxis;
			Vector2 pD = _localAnchorD;
			Vector2 pB = Complex.Divide(Complex.Multiply(ref _localAnchorB, ref xfB.q) + (xfB.p - xfD.p), ref xfD.q);
			coordinateB = Vector2.Dot(pB - pD, _localAxisD);
		}
		_ratio = ratio;
		_constant = coordinateA + _ratio * coordinateB;
		_impulse = 0f;
	}

	public override Vector2 GetReactionForce(float invDt)
	{
		Vector2 P = _impulse * _JvAC;
		return invDt * P;
	}

	public override float GetReactionTorque(float invDt)
	{
		float L = _impulse * _JwA;
		return invDt * L;
	}

	internal override void InitVelocityConstraints(ref SolverData data)
	{
		_indexA = _bodyA.IslandIndex;
		_indexB = _bodyB.IslandIndex;
		_indexC = _bodyC.IslandIndex;
		_indexD = _bodyD.IslandIndex;
		_lcA = _bodyA._sweep.LocalCenter;
		_lcB = _bodyB._sweep.LocalCenter;
		_lcC = _bodyC._sweep.LocalCenter;
		_lcD = _bodyD._sweep.LocalCenter;
		_mA = _bodyA._invMass;
		_mB = _bodyB._invMass;
		_mC = _bodyC._invMass;
		_mD = _bodyD._invMass;
		_iA = _bodyA._invI;
		_iB = _bodyB._invI;
		_iC = _bodyC._invI;
		_iD = _bodyD._invI;
		float aA = data.positions[_indexA].a;
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		float aB = data.positions[_indexB].a;
		Vector2 vB = data.velocities[_indexB].v;
		float wB = data.velocities[_indexB].w;
		float aC = data.positions[_indexC].a;
		Vector2 vC = data.velocities[_indexC].v;
		float wC = data.velocities[_indexC].w;
		float aD = data.positions[_indexD].a;
		Vector2 vD = data.velocities[_indexD].v;
		float wD = data.velocities[_indexD].w;
		Complex qA = Complex.FromAngle(aA);
		Complex qB = Complex.FromAngle(aB);
		Complex qC = Complex.FromAngle(aC);
		Complex qD = Complex.FromAngle(aD);
		_mass = 0f;
		if (_typeA == JointType.Revolute)
		{
			_JvAC = Vector2.Zero;
			_JwA = 1f;
			_JwC = 1f;
			_mass += _iA + _iC;
		}
		else
		{
			Vector2 u = Complex.Multiply(ref _localAxisC, ref qC);
			Vector2 rC = Complex.Multiply(_localAnchorC - _lcC, ref qC);
			Vector2 rA = Complex.Multiply(_localAnchorA - _lcA, ref qA);
			_JvAC = u;
			_JwC = MathUtils.Cross(ref rC, ref u);
			_JwA = MathUtils.Cross(ref rA, ref u);
			_mass += _mC + _mA + _iC * _JwC * _JwC + _iA * _JwA * _JwA;
		}
		if (_typeB == JointType.Revolute)
		{
			_JvBD = Vector2.Zero;
			_JwB = _ratio;
			_JwD = _ratio;
			_mass += _ratio * _ratio * (_iB + _iD);
		}
		else
		{
			Vector2 u2 = Complex.Multiply(ref _localAxisD, ref qD);
			Vector2 rD = Complex.Multiply(_localAnchorD - _lcD, ref qD);
			Vector2 rB = Complex.Multiply(_localAnchorB - _lcB, ref qB);
			_JvBD = _ratio * u2;
			_JwD = _ratio * MathUtils.Cross(ref rD, ref u2);
			_JwB = _ratio * MathUtils.Cross(ref rB, ref u2);
			_mass += _ratio * _ratio * (_mD + _mB) + _iD * _JwD * _JwD + _iB * _JwB * _JwB;
		}
		_mass = ((_mass > 0f) ? (1f / _mass) : 0f);
		if (data.step.warmStarting)
		{
			vA += _mA * _impulse * _JvAC;
			wA += _iA * _impulse * _JwA;
			vB += _mB * _impulse * _JvBD;
			wB += _iB * _impulse * _JwB;
			vC -= _mC * _impulse * _JvAC;
			wC -= _iC * _impulse * _JwC;
			vD -= _mD * _impulse * _JvBD;
			wD -= _iD * _impulse * _JwD;
		}
		else
		{
			_impulse = 0f;
		}
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
		data.velocities[_indexB].v = vB;
		data.velocities[_indexB].w = wB;
		data.velocities[_indexC].v = vC;
		data.velocities[_indexC].w = wC;
		data.velocities[_indexD].v = vD;
		data.velocities[_indexD].w = wD;
	}

	internal override void SolveVelocityConstraints(ref SolverData data)
	{
		Vector2 vA = data.velocities[_indexA].v;
		float wA = data.velocities[_indexA].w;
		Vector2 vB = data.velocities[_indexB].v;
		float wB = data.velocities[_indexB].w;
		Vector2 vC = data.velocities[_indexC].v;
		float wC = data.velocities[_indexC].w;
		Vector2 vD = data.velocities[_indexD].v;
		float wD = data.velocities[_indexD].w;
		float Cdot = Vector2.Dot(_JvAC, vA - vC) + Vector2.Dot(_JvBD, vB - vD);
		Cdot += _JwA * wA - _JwC * wC + (_JwB * wB - _JwD * wD);
		float impulse = (0f - _mass) * Cdot;
		_impulse += impulse;
		vA += _mA * impulse * _JvAC;
		wA += _iA * impulse * _JwA;
		vB += _mB * impulse * _JvBD;
		wB += _iB * impulse * _JwB;
		vC -= _mC * impulse * _JvAC;
		wC -= _iC * impulse * _JwC;
		vD -= _mD * impulse * _JvBD;
		wD -= _iD * impulse * _JwD;
		data.velocities[_indexA].v = vA;
		data.velocities[_indexA].w = wA;
		data.velocities[_indexB].v = vB;
		data.velocities[_indexB].w = wB;
		data.velocities[_indexC].v = vC;
		data.velocities[_indexC].w = wC;
		data.velocities[_indexD].v = vD;
		data.velocities[_indexD].w = wD;
	}

	internal override bool SolvePositionConstraints(ref SolverData data)
	{
		Vector2 cA = data.positions[_indexA].c;
		float aA = data.positions[_indexA].a;
		Vector2 cB = data.positions[_indexB].c;
		float aB = data.positions[_indexB].a;
		Vector2 cC = data.positions[_indexC].c;
		float aC = data.positions[_indexC].a;
		Vector2 cD = data.positions[_indexD].c;
		float aD = data.positions[_indexD].a;
		Complex qA = Complex.FromAngle(aA);
		Complex qB = Complex.FromAngle(aB);
		Complex qC = Complex.FromAngle(aC);
		Complex qD = Complex.FromAngle(aD);
		float mass = 0f;
		Vector2 JvAC;
		float JwA;
		float JwC;
		float coordinateA;
		if (_typeA == JointType.Revolute)
		{
			JvAC = Vector2.Zero;
			JwA = 1f;
			JwC = 1f;
			mass += _iA + _iC;
			coordinateA = aA - aC - _referenceAngleA;
		}
		else
		{
			Vector2 u = Complex.Multiply(ref _localAxisC, ref qC);
			Vector2 rC = Complex.Multiply(_localAnchorC - _lcC, ref qC);
			Vector2 rA = Complex.Multiply(_localAnchorA - _lcA, ref qA);
			JvAC = u;
			JwC = MathUtils.Cross(ref rC, ref u);
			JwA = MathUtils.Cross(ref rA, ref u);
			mass += _mC + _mA + _iC * JwC * JwC + _iA * JwA * JwA;
			Vector2 pC = _localAnchorC - _lcC;
			Vector2 pA = Complex.Divide(rA + (cA - cC), ref qC);
			coordinateA = Vector2.Dot(pA - pC, _localAxisC);
		}
		Vector2 JvBD;
		float JwB;
		float JwD;
		float coordinateB;
		if (_typeB == JointType.Revolute)
		{
			JvBD = Vector2.Zero;
			JwB = _ratio;
			JwD = _ratio;
			mass += _ratio * _ratio * (_iB + _iD);
			coordinateB = aB - aD - _referenceAngleB;
		}
		else
		{
			Vector2 u2 = Complex.Multiply(ref _localAxisD, ref qD);
			Vector2 rD = Complex.Multiply(_localAnchorD - _lcD, ref qD);
			Vector2 rB = Complex.Multiply(_localAnchorB - _lcB, ref qB);
			JvBD = _ratio * u2;
			JwD = _ratio * MathUtils.Cross(ref rD, ref u2);
			JwB = _ratio * MathUtils.Cross(ref rB, ref u2);
			mass += _ratio * _ratio * (_mD + _mB) + _iD * JwD * JwD + _iB * JwB * JwB;
			Vector2 pD = _localAnchorD - _lcD;
			Vector2 pB = Complex.Divide(rB + (cB - cD), ref qD);
			coordinateB = Vector2.Dot(pB - pD, _localAxisD);
		}
		float C = coordinateA + _ratio * coordinateB - _constant;
		float impulse = 0f;
		if (mass > 0f)
		{
			impulse = (0f - C) / mass;
		}
		cA += _mA * impulse * JvAC;
		aA += _iA * impulse * JwA;
		cB += _mB * impulse * JvBD;
		aB += _iB * impulse * JwB;
		cC -= _mC * impulse * JvAC;
		aC -= _iC * impulse * JwC;
		cD -= _mD * impulse * JvBD;
		aD -= _iD * impulse * JwD;
		data.positions[_indexA].c = cA;
		data.positions[_indexA].a = aA;
		data.positions[_indexB].c = cB;
		data.positions[_indexB].a = aB;
		data.positions[_indexC].c = cC;
		data.positions[_indexC].a = aC;
		data.positions[_indexD].c = cD;
		data.positions[_indexD].a = aD;
		return 0f < Settings.LinearSlop;
	}
}
