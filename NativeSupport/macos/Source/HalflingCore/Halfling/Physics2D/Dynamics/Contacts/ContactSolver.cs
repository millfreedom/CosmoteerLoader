using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Performance;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;
using Halfling.Pooling;

namespace Halfling.Physics2D.Dynamics.Contacts;

public class ContactSolver
{
	public static class WorldManifold
	{
		/// <summary>
		/// Evaluate the manifold with supplied transforms. This assumes
		/// modest motion from the original state. This does not change the
		/// point count, impulses, etc. The radii must come from the Shapes
		/// that generated the manifold.
		/// </summary>
		/// <param name="manifold">The manifold.</param>
		/// <param name="xfA">The transform for A.</param>
		/// <param name="radiusA">The radius for A.</param>
		/// <param name="xfB">The transform for B.</param>
		/// <param name="radiusB">The radius for B.</param>
		/// <param name="normal">World vector pointing from A to B</param>
		/// <param name="points">Torld contact point (point of intersection).</param>
		public static void Initialize(ref Manifold manifold, ref Transform xfA, float radiusA, ref Transform xfB, float radiusB, out Vector2 normal, out FixedArray2<Vector2> points)
		{
			normal = Vector2.Zero;
			points = default;
			if (manifold.PointCount == 0)
			{
				return;
			}
			switch (manifold.Type)
			{
			case ManifoldType.Circles:
			{
				normal = new Vector2(1f, 0f);
				Vector2 pointA = Transform.Multiply(ref manifold.LocalPoint, ref xfA);
				Vector2 pointB = Transform.Multiply(manifold.Points[0].LocalPoint, ref xfB);
				if (Vector2.DistanceSquared(pointA, pointB) > 1.4210855E-14f)
				{
					normal = pointB - pointA;
					normal = Vector2.Normalize(normal);
				}
				Vector2 cA3 = pointA + radiusA * normal;
				Vector2 cB3 = pointB - radiusB * normal;
				points[0] = 0.5f * (cA3 + cB3);
				break;
			}
			case ManifoldType.FaceA:
			{
				normal = Complex.Multiply(ref manifold.LocalNormal, ref xfA.q);
				Vector2 planePoint2 = Transform.Multiply(ref manifold.LocalPoint, ref xfA);
				for (int j = 0; j < manifold.PointCount; j++)
				{
					Vector2 clipPoint2 = Transform.Multiply(manifold.Points[j].LocalPoint, ref xfB);
					Vector2 cA2 = clipPoint2 + (radiusA - Vector2.Dot(clipPoint2 - planePoint2, normal)) * normal;
					Vector2 cB2 = clipPoint2 - radiusB * normal;
					points[j] = 0.5f * (cA2 + cB2);
				}
				break;
			}
			case ManifoldType.FaceB:
			{
				normal = Complex.Multiply(ref manifold.LocalNormal, ref xfB.q);
				Vector2 planePoint = Transform.Multiply(ref manifold.LocalPoint, ref xfB);
				for (int i = 0; i < manifold.PointCount; i++)
				{
					Vector2 clipPoint = Transform.Multiply(manifold.Points[i].LocalPoint, ref xfA);
					Vector2 cB = clipPoint + (radiusB - Vector2.Dot(clipPoint - planePoint, normal)) * normal;
					Vector2 cA = clipPoint - radiusA * normal;
					points[i] = 0.5f * (cA + cB);
				}
				normal = -normal;
				break;
			}
			}
		}
	}

	private static class PositionSolverManifold
	{
		public static void Initialize(ContactPositionConstraint pc, ref Transform xfA, ref Transform xfB, int index, out Vector2 normal, out Vector2 point, out float separation)
		{
			switch (pc.type)
			{
			case ManifoldType.Circles:
			{
				Vector2 pointA = Transform.Multiply(ref pc.localPoint, ref xfA);
				Vector2 pointB = Transform.Multiply(pc.localPoints[0], ref xfB);
				normal = pointB - pointA;
				if (normal != Vector2.Zero)
				{
					normal = Vector2.Normalize(normal);
				}
				point = 0.5f * (pointA + pointB);
				separation = Vector2.Dot(pointB - pointA, normal) - pc.radiusA - pc.radiusB;
				break;
			}
			case ManifoldType.FaceA:
			{
				Complex.Multiply(ref pc.localNormal, ref xfA.q, out normal);
				Vector2 planePoint2 = Transform.Multiply(ref pc.localPoint, ref xfA);
				Vector2 clipPoint2 = Transform.Multiply(pc.localPoints[index], ref xfB);
				separation = Vector2.Dot(clipPoint2 - planePoint2, normal) - pc.radiusA - pc.radiusB;
				point = clipPoint2;
				break;
			}
			case ManifoldType.FaceB:
			{
				Complex.Multiply(ref pc.localNormal, ref xfB.q, out normal);
				Vector2 planePoint = Transform.Multiply(ref pc.localPoint, ref xfB);
				Vector2 clipPoint = Transform.Multiply(pc.localPoints[index], ref xfA);
				separation = Vector2.Dot(clipPoint - planePoint, normal) - pc.radiusA - pc.radiusB;
				point = clipPoint;
				normal = -normal;
				break;
			}
			default:
				normal = Vector2.Zero;
				point = Vector2.Zero;
				separation = 0f;
				break;
			}
		}
	}

	public Position[] _positions;

	public Velocity[] _velocities;

	public ContactPositionConstraint[] _positionConstraints;

	public ContactVelocityConstraint[] _velocityConstraints;

	public Contact[] _contacts;

	public int _count;

	private int _velocityConstraintsMultithreadThreshold;

	private int _positionConstraintsMultithreadThreshold;

	public void Reset(ref TimeStep step, int count, Contact[] contacts, Position[] positions, Velocity[] velocities, int velocityConstraintsMultithreadThreshold, int positionConstraintsMultithreadThreshold)
	{
		_count = count;
		_positions = positions;
		_velocities = velocities;
		_contacts = contacts;
		_velocityConstraintsMultithreadThreshold = velocityConstraintsMultithreadThreshold;
		_positionConstraintsMultithreadThreshold = positionConstraintsMultithreadThreshold;
		if (_velocityConstraints == null || _velocityConstraints.Length < count)
		{
			_velocityConstraints = new ContactVelocityConstraint[count * 2];
			_positionConstraints = new ContactPositionConstraint[count * 2];
			for (int i = 0; i < _velocityConstraints.Length; i++)
			{
				_velocityConstraints[i] = new ContactVelocityConstraint();
			}
			for (int j = 0; j < _positionConstraints.Length; j++)
			{
				_positionConstraints[j] = new ContactPositionConstraint();
			}
		}
		for (int k = 0; k < _count; k++)
		{
			Contact contact = contacts[k];
			if (contact.FixtureA == null || contact.FixtureB == null)
			{
				_count--;
				Array.Copy(contacts, k + 1, contacts, k, _count - k);
				k--;
				continue;
			}
			Fixture fixtureA = contact.FixtureA;
			Fixture fixtureB = contact.FixtureB;
			Shape shapeA = fixtureA.Shape;
			Shape shapeB = fixtureB.Shape;
			float radiusA = shapeA.Radius;
			float radiusB = shapeB.Radius;
			Body bodyA = fixtureA.Body;
			Body bodyB = fixtureB.Body;
			Manifold manifold = contact.Manifold;
			int pointCount = manifold.PointCount;
			ContactVelocityConstraint vc = _velocityConstraints[k];
			vc.friction = contact.Friction;
			vc.restitution = contact.Restitution;
			vc.tangentSpeed = contact.TangentSpeed;
			vc.indexA = bodyA.IslandIndex;
			vc.indexB = bodyB.IslandIndex;
			vc.invMassA = bodyA._invMass;
			vc.invMassB = bodyB._invMass;
			vc.invIA = bodyA._invI;
			vc.invIB = bodyB._invI;
			vc.contactIndex = k;
			vc.pointCount = pointCount;
			vc.K.SetZero();
			vc.normalMass.SetZero();
			ContactPositionConstraint pc = _positionConstraints[k];
			pc.indexA = bodyA.IslandIndex;
			pc.indexB = bodyB.IslandIndex;
			pc.invMassA = bodyA._invMass;
			pc.invMassB = bodyB._invMass;
			pc.localCenterA = bodyA._sweep.LocalCenter;
			pc.localCenterB = bodyB._sweep.LocalCenter;
			pc.invIA = bodyA._invI;
			pc.invIB = bodyB._invI;
			pc.localNormal = manifold.LocalNormal;
			pc.localPoint = manifold.LocalPoint;
			pc.pointCount = pointCount;
			pc.radiusA = radiusA;
			pc.radiusB = radiusB;
			pc.type = manifold.Type;
			for (int l = 0; l < pointCount; l++)
			{
				ManifoldPoint cp = manifold.Points[l];
				VelocityConstraintPoint vcp = vc.points[l];
				if (step.warmStarting)
				{
					vcp.normalImpulse = step.dtRatio * cp.NormalImpulse;
					vcp.tangentImpulse = step.dtRatio * cp.TangentImpulse;
				}
				else
				{
					vcp.normalImpulse = 0f;
					vcp.tangentImpulse = 0f;
				}
				vcp.rA = Vector2.Zero;
				vcp.rB = Vector2.Zero;
				vcp.normalMass = 0f;
				vcp.tangentMass = 0f;
				vcp.velocityBias = 0f;
				pc.localPoints[l] = cp.LocalPoint;
			}
		}
	}

	public void InitializeVelocityConstraints()
	{
		for (int i = 0; i < _count; i++)
		{
			ContactVelocityConstraint vc = _velocityConstraints[i];
			ContactPositionConstraint pc = _positionConstraints[i];
			float radiusA = pc.radiusA;
			float radiusB = pc.radiusB;
			Manifold manifold = _contacts[vc.contactIndex].Manifold;
			int indexA = vc.indexA;
			int indexB = vc.indexB;
			float mA = vc.invMassA;
			float mB = vc.invMassB;
			float iA = vc.invIA;
			float iB = vc.invIB;
			Vector2 localCenterA = pc.localCenterA;
			Vector2 localCenterB = pc.localCenterB;
			Vector2 cA = _positions[indexA].c;
			float aA = _positions[indexA].a;
			Vector2 vA = _velocities[indexA].v;
			float wA = _velocities[indexA].w;
			Vector2 cB = _positions[indexB].c;
			float aB = _positions[indexB].a;
			Vector2 vB = _velocities[indexB].v;
			float wB = _velocities[indexB].w;
			Transform xfA = new Transform(Vector2.Zero, aA);
			Transform xfB = new Transform(Vector2.Zero, aB);
			xfA.p = cA - Complex.Multiply(ref localCenterA, ref xfA.q);
			xfB.p = cB - Complex.Multiply(ref localCenterB, ref xfB.q);
			WorldManifold.Initialize(ref manifold, ref xfA, radiusA, ref xfB, radiusB, out var normal, out var points);
			vc.normal = normal;
			Vector2 tangent = MathUtils.Rot270(ref vc.normal);
			int pointCount = vc.pointCount;
			for (int j = 0; j < pointCount; j++)
			{
				VelocityConstraintPoint vcp = vc.points[j];
				vcp.rA = points[j] - cA;
				vcp.rB = points[j] - cB;
				float rnA = MathUtils.Cross(ref vcp.rA, ref vc.normal);
				float rnB = MathUtils.Cross(ref vcp.rB, ref vc.normal);
				float kNormal = mA + mB + iA * rnA * rnA + iB * rnB * rnB;
				vcp.normalMass = ((kNormal > 0f) ? (1f / kNormal) : 0f);
				float rtA = MathUtils.Cross(ref vcp.rA, ref tangent);
				float rtB = MathUtils.Cross(ref vcp.rB, ref tangent);
				float kTangent = mA + mB + iA * rtA * rtA + iB * rtB * rtB;
				vcp.tangentMass = ((kTangent > 0f) ? (1f / kTangent) : 0f);
				vcp.velocityBias = 0f;
				float vRel = Vector2.Dot(vc.normal, vB + MathUtils.Cross(wB, ref vcp.rB) - vA - MathUtils.Cross(wA, ref vcp.rA));
				if (vRel < 0f - Settings.VelocityThreshold)
				{
					vcp.velocityBias = (0f - vc.restitution) * vRel;
				}
			}
			if (vc.pointCount == 2)
			{
				VelocityConstraintPoint vcp2 = vc.points[0];
				VelocityConstraintPoint vcp3 = vc.points[1];
				float rn1A = MathUtils.Cross(ref vcp2.rA, ref vc.normal);
				float rn1B = MathUtils.Cross(ref vcp2.rB, ref vc.normal);
				float rn2A = MathUtils.Cross(ref vcp3.rA, ref vc.normal);
				float rn2B = MathUtils.Cross(ref vcp3.rB, ref vc.normal);
				float k11 = mA + mB + iA * rn1A * rn1A + iB * rn1B * rn1B;
				float k22 = mA + mB + iA * rn2A * rn2A + iB * rn2B * rn2B;
				float k23 = mA + mB + iA * rn1A * rn2A + iB * rn1B * rn2B;
				if (k11 * k11 < 1000f * (k11 * k22 - k23 * k23))
				{
					vc.K.ex = new Vector2(k11, k23);
					vc.K.ey = new Vector2(k23, k22);
					vc.normalMass = vc.K.Inverse;
				}
				else
				{
					vc.pointCount = 1;
				}
			}
		}
	}

	public void WarmStart()
	{
		for (int i = 0; i < _count; i++)
		{
			ContactVelocityConstraint vc = _velocityConstraints[i];
			int indexA = vc.indexA;
			int indexB = vc.indexB;
			float mA = vc.invMassA;
			float iA = vc.invIA;
			float mB = vc.invMassB;
			float iB = vc.invIB;
			int pointCount = vc.pointCount;
			Vector2 vA = _velocities[indexA].v;
			float wA = _velocities[indexA].w;
			Vector2 vB = _velocities[indexB].v;
			float wB = _velocities[indexB].w;
			Vector2 normal = vc.normal;
			Vector2 tangent = MathUtils.Rot270(ref normal);
			for (int j = 0; j < pointCount; j++)
			{
				VelocityConstraintPoint vcp = vc.points[j];
				Vector2 P = vcp.normalImpulse * normal + vcp.tangentImpulse * tangent;
				wA -= iA * MathUtils.Cross(ref vcp.rA, ref P);
				vA -= mA * P;
				wB += iB * MathUtils.Cross(ref vcp.rB, ref P);
				vB += mB * P;
			}
			_velocities[indexA].v = vA;
			_velocities[indexA].w = wA;
			_velocities[indexB].v = vB;
			_velocities[indexB].w = wB;
		}
	}

	public void SolveVelocityConstraints()
	{
		if (_count == 0)
		{
			return;
		}
		if (_count >= _velocityConstraintsMultithreadThreshold && FastParallel.IsRunning && FastParallel.ThreadCount > 0)
		{
			FastParallel.For(0, _count, (int start, int end, object? data) =>
			{
				((ContactSolver)data).SolveVelocityConstraints(start, end);
			}, this, copyStackData: false, null, "SolveVelocityConstraints");
		}
		else
		{
			SolveVelocityConstraints(0, _count);
		}
	}

	private void SolveVelocityConstraints(int start, int end)
	{
		for (int i = start; i < end; i++)
		{
			ContactVelocityConstraint vc = _velocityConstraints[i];
			int indexA = vc.indexA;
			int indexB = vc.indexB;
			float mA = vc.invMassA;
			float iA = vc.invIA;
			float mB = vc.invMassB;
			float iB = vc.invIB;
			int pointCount = vc.pointCount;
			Vector2 vA = _velocities[indexA].v;
			float wA = _velocities[indexA].w;
			Vector2 vB = _velocities[indexB].v;
			float wB = _velocities[indexB].w;
			Vector2 normal = vc.normal;
			Vector2 tangent = MathUtils.Rot270(ref normal);
			float friction = vc.friction;
			for (int j = 0; j < pointCount; j++)
			{
				VelocityConstraintPoint vcp = vc.points[j];
				Vector2 dv = vB + MathUtils.Cross(wB, ref vcp.rB) - vA - MathUtils.Cross(wA, ref vcp.rA);
				float vt = Vector2.Dot(dv, tangent) - vc.tangentSpeed;
				float lambda = vcp.tangentMass * (0f - vt);
				float maxFriction = friction * vcp.normalImpulse;
				float newImpulse = Mathx.Clamp(vcp.tangentImpulse + lambda, 0f - maxFriction, maxFriction);
				lambda = newImpulse - vcp.tangentImpulse;
				vcp.tangentImpulse = newImpulse;
				Vector2 P = lambda * tangent;
				vA -= mA * P;
				wA -= iA * MathUtils.Cross(ref vcp.rA, ref P);
				vB += mB * P;
				wB += iB * MathUtils.Cross(ref vcp.rB, ref P);
			}
			if (vc.pointCount == 1)
			{
				VelocityConstraintPoint vcp2 = vc.points[0];
				Vector2 dv2 = vB + MathUtils.Cross(wB, ref vcp2.rB) - vA - MathUtils.Cross(wA, ref vcp2.rA);
				float vn = Vector2.Dot(dv2, normal);
				float lambda2 = (0f - vcp2.normalMass) * (vn - vcp2.velocityBias);
				float newImpulse2 = Mathx.Max(vcp2.normalImpulse + lambda2, 0f);
				lambda2 = newImpulse2 - vcp2.normalImpulse;
				vcp2.normalImpulse = newImpulse2;
				Vector2 P2 = lambda2 * normal;
				vA -= mA * P2;
				wA -= iA * MathUtils.Cross(ref vcp2.rA, ref P2);
				vB += mB * P2;
				wB += iB * MathUtils.Cross(ref vcp2.rB, ref P2);
			}
			else
			{
				VelocityConstraintPoint cp1 = vc.points[0];
				VelocityConstraintPoint cp2 = vc.points[1];
				Vector2 a = new Vector2(cp1.normalImpulse, cp2.normalImpulse);
				Vector2 dv3 = vB + MathUtils.Cross(wB, ref cp1.rB) - vA - MathUtils.Cross(wA, ref cp1.rA);
				Vector2 dv4 = vB + MathUtils.Cross(wB, ref cp2.rB) - vA - MathUtils.Cross(wA, ref cp2.rA);
				float vn2 = Vector2.Dot(dv3, normal);
				float vn3 = Vector2.Dot(dv4, normal);
				Vector2 b = new Vector2
				{
					X = vn2 - cp1.velocityBias,
					Y = vn3 - cp2.velocityBias
				};
				b -= MathUtils.Mul(ref vc.K, ref a);
				Vector2 x = -MathUtils.Mul(ref vc.normalMass, ref b);
				if (x.X >= 0f && x.Y >= 0f)
				{
					Vector2 d = x - a;
					Vector2 P3 = d.X * normal;
					Vector2 P4 = d.Y * normal;
					vA -= mA * (P3 + P4);
					wA -= iA * (MathUtils.Cross(ref cp1.rA, ref P3) + MathUtils.Cross(ref cp2.rA, ref P4));
					vB += mB * (P3 + P4);
					wB += iB * (MathUtils.Cross(ref cp1.rB, ref P3) + MathUtils.Cross(ref cp2.rB, ref P4));
					cp1.normalImpulse = x.X;
					cp2.normalImpulse = x.Y;
				}
				else
				{
					x.X = (0f - cp1.normalMass) * b.X;
					x.Y = 0f;
					vn2 = 0f;
					vn3 = vc.K.ex.Y * x.X + b.Y;
					if (x.X >= 0f && vn3 >= 0f)
					{
						Vector2 d2 = x - a;
						Vector2 P5 = d2.X * normal;
						Vector2 P6 = d2.Y * normal;
						vA -= mA * (P5 + P6);
						wA -= iA * (MathUtils.Cross(ref cp1.rA, ref P5) + MathUtils.Cross(ref cp2.rA, ref P6));
						vB += mB * (P5 + P6);
						wB += iB * (MathUtils.Cross(ref cp1.rB, ref P5) + MathUtils.Cross(ref cp2.rB, ref P6));
						cp1.normalImpulse = x.X;
						cp2.normalImpulse = x.Y;
					}
					else
					{
						x.X = 0f;
						x.Y = (0f - cp2.normalMass) * b.Y;
						vn2 = vc.K.ey.X * x.Y + b.X;
						vn3 = 0f;
						if (x.Y >= 0f && vn2 >= 0f)
						{
							Vector2 d3 = x - a;
							Vector2 P7 = d3.X * normal;
							Vector2 P8 = d3.Y * normal;
							vA -= mA * (P7 + P8);
							wA -= iA * (MathUtils.Cross(ref cp1.rA, ref P7) + MathUtils.Cross(ref cp2.rA, ref P8));
							vB += mB * (P7 + P8);
							wB += iB * (MathUtils.Cross(ref cp1.rB, ref P7) + MathUtils.Cross(ref cp2.rB, ref P8));
							cp1.normalImpulse = x.X;
							cp2.normalImpulse = x.Y;
						}
						else
						{
							x.X = 0f;
							x.Y = 0f;
							vn2 = b.X;
							vn3 = b.Y;
							if (vn2 >= 0f && vn3 >= 0f)
							{
								Vector2 d4 = x - a;
								Vector2 P9 = d4.X * normal;
								Vector2 P10 = d4.Y * normal;
								vA -= mA * (P9 + P10);
								wA -= iA * (MathUtils.Cross(ref cp1.rA, ref P9) + MathUtils.Cross(ref cp2.rA, ref P10));
								vB += mB * (P9 + P10);
								wB += iB * (MathUtils.Cross(ref cp1.rB, ref P9) + MathUtils.Cross(ref cp2.rB, ref P10));
								cp1.normalImpulse = x.X;
								cp2.normalImpulse = x.Y;
							}
						}
					}
				}
			}
			_velocities[indexA].v = vA;
			_velocities[indexA].w = wA;
			_velocities[indexB].v = vB;
			_velocities[indexB].w = wB;
		}
	}

	public void StoreImpulses()
	{
		for (int i = 0; i < _count; i++)
		{
			ContactVelocityConstraint vc = _velocityConstraints[i];
			Manifold manifold = _contacts[vc.contactIndex].Manifold;
			for (int j = 0; j < vc.pointCount; j++)
			{
				ManifoldPoint point = manifold.Points[j];
				point.NormalImpulse = vc.points[j].normalImpulse;
				point.TangentImpulse = vc.points[j].tangentImpulse;
				manifold.Points[j] = point;
			}
			_contacts[vc.contactIndex].Manifold = manifold;
		}
	}

	public bool SolvePositionConstraints()
	{
		if (_count >= _positionConstraintsMultithreadThreshold && FastParallel.IsRunning && FastParallel.ThreadCount > 0)
		{
			using (TempWrapper<bool> contactsOkay = TempWrapper<bool>.Alloc(value: true))
			{
				using TempWrapper<(ContactSolver, TempWrapper<bool>)> data = TempWrapper<(ContactSolver, TempWrapper<bool>)>.Alloc((this, contactsOkay));
				FastParallel.For(0, _count, (int from, int to, object? obj) =>
				{
					var (contactSolver, tempWrapper) = ((TempWrapper<(ContactSolver, TempWrapper<bool>)>)obj).Value;
					if (!contactSolver.SolvePositionConstraints(from, to))
					{
						tempWrapper.Value = false;
					}
				}, data, copyStackData: false, null, "SolvePositionConstraints");
				return contactsOkay;
			}
		}
		return SolvePositionConstraints(0, _count);
	}

	private bool SolvePositionConstraints(int start, int end)
	{
		float minSeparation = 0f;
		for (int i = start; i < end; i++)
		{
			ContactPositionConstraint pc = _positionConstraints[i];
			int indexA = pc.indexA;
			int indexB = pc.indexB;
			Vector2 localCenterA = pc.localCenterA;
			float mA = pc.invMassA;
			float iA = pc.invIA;
			Vector2 localCenterB = pc.localCenterB;
			float mB = pc.invMassB;
			float iB = pc.invIB;
			int pointCount = pc.pointCount;
			Vector2 cA = _positions[indexA].c;
			float aA = _positions[indexA].a;
			Vector2 cB = _positions[indexB].c;
			float aB = _positions[indexB].a;
			for (int j = 0; j < pointCount; j++)
			{
				Transform xfA = new Transform(Vector2.Zero, aA);
				Transform xfB = new Transform(Vector2.Zero, aB);
				xfA.p = cA - Complex.Multiply(ref localCenterA, ref xfA.q);
				xfB.p = cB - Complex.Multiply(ref localCenterB, ref xfB.q);
				PositionSolverManifold.Initialize(pc, ref xfA, ref xfB, j, out var normal, out var point, out var separation);
				Vector2 rA = point - cA;
				Vector2 rB = point - cB;
				minSeparation = Mathx.Min(minSeparation, separation);
				float C = Mathx.Clamp(0.2f * (separation + Settings.LinearSlop), 0f - Settings.MaxLinearCorrection, 0f);
				float rnA = MathUtils.Cross(ref rA, ref normal);
				float rnB = MathUtils.Cross(ref rB, ref normal);
				float K = mA + mB + iA * rnA * rnA + iB * rnB * rnB;
				float impulse = ((K > 0f) ? ((0f - C) / K) : 0f);
				Vector2 P = impulse * normal;
				cA -= mA * P;
				aA -= iA * MathUtils.Cross(ref rA, ref P);
				cB += mB * P;
				aB += iB * MathUtils.Cross(ref rB, ref P);
			}
			_positions[indexA].c = cA;
			_positions[indexA].a = aA;
			_positions[indexB].c = cB;
			_positions[indexB].a = aB;
		}
		return minSeparation >= -3f * Settings.LinearSlop;
	}

	public bool SolveTOIPositionConstraints(int toiIndexA, int toiIndexB)
	{
		float minSeparation = 0f;
		for (int i = 0; i < _count; i++)
		{
			ContactPositionConstraint pc = _positionConstraints[i];
			int indexA = pc.indexA;
			int indexB = pc.indexB;
			Vector2 localCenterA = pc.localCenterA;
			Vector2 localCenterB = pc.localCenterB;
			int pointCount = pc.pointCount;
			float mA = 0f;
			float iA = 0f;
			if (indexA == toiIndexA || indexA == toiIndexB)
			{
				mA = pc.invMassA;
				iA = pc.invIA;
			}
			float mB = 0f;
			float iB = 0f;
			if (indexB == toiIndexA || indexB == toiIndexB)
			{
				mB = pc.invMassB;
				iB = pc.invIB;
			}
			Vector2 cA = _positions[indexA].c;
			float aA = _positions[indexA].a;
			Vector2 cB = _positions[indexB].c;
			float aB = _positions[indexB].a;
			for (int j = 0; j < pointCount; j++)
			{
				Transform xfA = new Transform(Vector2.Zero, aA);
				Transform xfB = new Transform(Vector2.Zero, aB);
				xfA.p = cA - Complex.Multiply(ref localCenterA, ref xfA.q);
				xfB.p = cB - Complex.Multiply(ref localCenterB, ref xfB.q);
				PositionSolverManifold.Initialize(pc, ref xfA, ref xfB, j, out var normal, out var point, out var separation);
				Vector2 rA = point - cA;
				Vector2 rB = point - cB;
				minSeparation = Mathx.Min(minSeparation, separation);
				float C = Mathx.Clamp(0.2f * (separation + Settings.LinearSlop), 0f - Settings.MaxLinearCorrection, 0f);
				float rnA = MathUtils.Cross(ref rA, ref normal);
				float rnB = MathUtils.Cross(ref rB, ref normal);
				float K = mA + mB + iA * rnA * rnA + iB * rnB * rnB;
				float impulse = ((K > 0f) ? ((0f - C) / K) : 0f);
				Vector2 P = impulse * normal;
				cA -= mA * P;
				aA -= iA * MathUtils.Cross(ref rA, ref P);
				cB += mB * P;
				aB += iB * MathUtils.Cross(ref rB, ref P);
			}
			_positions[indexA].c = cA;
			_positions[indexA].a = aA;
			_positions[indexB].c = cB;
			_positions[indexB].a = aB;
		}
		return minSeparation >= -1.5f * Settings.LinearSlop;
	}
}
