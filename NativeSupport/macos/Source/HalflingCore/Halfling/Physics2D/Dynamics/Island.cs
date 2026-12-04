using System;
using System.Diagnostics;
using System.Numerics;
using Halfling.Physics2D.Dynamics.Contacts;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Physics2D.Dynamics.Joints;

namespace Halfling.Physics2D.Dynamics;

/// <summary>
/// This is an internal class.
/// </summary>
public class Island
{
	private ContactManager _contactManager;

	private ContactSolver _contactSolver = new ContactSolver();

	private Contact[] _contacts;

	private Joint[] _joints;

	private Stopwatch _watch = new Stopwatch();

	public Body[] Bodies;

	public int BodyCount;

	public int ContactCount;

	public int JointCount;

	public Velocity[] _velocities;

	public Position[] _positions;

	public int BodyCapacity;

	public int ContactCapacity;

	public int JointCapacity;

	public TimeSpan JointUpdateTime;

	public static float LinTolSqr => Settings.LinearSleepTolerance * Settings.LinearSleepTolerance;

	public static float AngTolSqr => Settings.AngularSleepTolerance * Settings.AngularSleepTolerance;

	public void Reset(int bodyCapacity, int contactCapacity, int jointCapacity, ContactManager contactManager)
	{
		BodyCapacity = bodyCapacity;
		ContactCapacity = contactCapacity;
		JointCapacity = jointCapacity;
		BodyCount = 0;
		ContactCount = 0;
		JointCount = 0;
		_contactManager = contactManager;
		if (Bodies == null || Bodies.Length < bodyCapacity)
		{
			Bodies = new Body[bodyCapacity];
			_velocities = new Velocity[bodyCapacity];
			_positions = new Position[bodyCapacity];
		}
		else
		{
			Array.Clear(Bodies, 0, Bodies.Length);
		}
		if (_contacts == null || _contacts.Length < contactCapacity)
		{
			_contacts = new Contact[contactCapacity * 2];
		}
		if (_joints == null || _joints.Length < jointCapacity)
		{
			_joints = new Joint[jointCapacity * 2];
		}
	}

	public void Clear()
	{
		BodyCount = 0;
		ContactCount = 0;
		JointCount = 0;
	}

	public void Solve(ref TimeStep step, ref Vector2 gravity)
	{
		float h = step.dt;
		for (int i = 0; i < BodyCount; i++)
		{
			Body b = Bodies[i];
			Vector2 c = b._sweep.C;
			float a = b._sweep.A;
			float w = b._angularVelocity;
			b._sweep.C0 = b._sweep.C;
			b._sweep.A0 = b._sweep.A;
			if (b.BodyType == BodyType.Dynamic)
			{
				w += h * b._invI * b._torque;
				IAngularDragSolver dragSolver = b.AngularDragSolver;
				if (dragSolver != null)
				{
					float? num = b.DragFactorSource?.AngularDragFactor;
					if (num.HasValue)
					{
						float factor = num.GetValueOrDefault();
						w = dragSolver.SolveDrag(h, w, factor);
					}
					else
					{
						w = dragSolver.SolveDrag(h, w);
					}
				}
			}
			_positions[i].c = c;
			_positions[i].a = a;
			_velocities[i].v = SolveRawLinearVelocity(h, gravity, b);
			_velocities[i].w = w;
		}
		SolverData solverData = new SolverData
		{
			step = step,
			positions = _positions,
			velocities = _velocities
		};
		_contactSolver.Reset(ref step, ContactCount, _contacts, _positions, _velocities, _contactManager.VelocityConstraintsMultithreadThreshold, _contactManager.PositionConstraintsMultithreadThreshold);
		_contactSolver.InitializeVelocityConstraints();
		if (step.warmStarting)
		{
			_contactSolver.WarmStart();
		}
		_watch.Start();
		for (int j = 0; j < JointCount; j++)
		{
			if (_joints[j].Enabled)
			{
				_joints[j].InitVelocityConstraints(ref solverData);
			}
		}
		_watch.Stop();
		for (int k = 0; k < step.velocityIterations; k++)
		{
			for (int l = 0; l < JointCount; l++)
			{
				Joint joint = _joints[l];
				if (joint.Enabled)
				{
					_watch.Start();
					joint.SolveVelocityConstraints(ref solverData);
					joint.Validate(step.inv_dt);
					_watch.Stop();
				}
			}
			_contactSolver.SolveVelocityConstraints();
		}
		_contactSolver.StoreImpulses();
		for (int m = 0; m < BodyCount; m++)
		{
			Vector2 c2 = _positions[m].c;
			float a2 = _positions[m].a;
			Vector2 v = ConstrainLinearVelocity(h, _velocities[m].v);
			float w2 = _velocities[m].w;
			float rotation = h * w2;
			if (rotation * rotation > Settings.MaxRotationSquared)
			{
				float ratio = Settings.MaxRotation / Mathx.Abs(rotation);
				w2 *= ratio;
			}
			c2 += h * v;
			a2 += h * w2;
			_positions[m].c = c2;
			_positions[m].a = a2;
			_velocities[m].v = v;
			_velocities[m].w = w2;
		}
		for (int n = 0; n < step.positionIterations; n++)
		{
			bool contactsOkay = _contactSolver.SolvePositionConstraints();
			bool jointsOkay = true;
			for (int num2 = 0; num2 < JointCount; num2++)
			{
				Joint joint2 = _joints[num2];
				if (joint2.Enabled)
				{
					_watch.Start();
					bool jointOkay = joint2.SolvePositionConstraints(ref solverData);
					_watch.Stop();
					jointsOkay &= jointOkay;
				}
			}
			if (contactsOkay & jointsOkay)
			{
				break;
			}
		}
		JointUpdateTime = TimeSpan.FromTicks(_watch.ElapsedTicks);
		_watch.Reset();
		for (int num3 = 0; num3 < BodyCount; num3++)
		{
			Body body = Bodies[num3];
			body._sweep.C = _positions[num3].c;
			body._sweep.A = _positions[num3].a;
			body._linearVelocity = _velocities[num3].v;
			body._angularVelocity = _velocities[num3].w;
			body.SynchronizeTransform();
		}
		Report(_contactSolver._velocityConstraints);
		if (!Settings.AllowSleep)
		{
			return;
		}
		float minSleepTime = float.MaxValue;
		for (int num4 = 0; num4 < BodyCount; num4++)
		{
			Body b2 = Bodies[num4];
			if (b2.BodyType != BodyType.Static)
			{
				if (!b2.SleepingAllowed || b2._angularVelocity * b2._angularVelocity > AngTolSqr || Vector2.Dot(b2._linearVelocity, b2._linearVelocity) > LinTolSqr)
				{
					b2._sleepTime = 0f;
					minSleepTime = 0f;
				}
				else
				{
					b2._sleepTime += h;
					minSleepTime = Mathx.Min(minSleepTime, b2._sleepTime);
				}
			}
		}
		if (minSleepTime >= Settings.TimeToSleep)
		{
			for (int num5 = 0; num5 < BodyCount; num5++)
			{
				Body b3 = Bodies[num5];
				b3.Awake = false;
			}
		}
	}

	internal void SolveTOI(ref TimeStep subStep, int toiIndexA, int toiIndexB)
	{
		for (int i = 0; i < BodyCount; i++)
		{
			Body b = Bodies[i];
			_positions[i].c = b._sweep.C;
			_positions[i].a = b._sweep.A;
			_velocities[i].v = b._linearVelocity;
			_velocities[i].w = b._angularVelocity;
		}
		_contactSolver.Reset(ref subStep, ContactCount, _contacts, _positions, _velocities, _contactManager.VelocityConstraintsMultithreadThreshold, _contactManager.PositionConstraintsMultithreadThreshold);
		for (int j = 0; j < subStep.positionIterations; j++)
		{
			if (_contactSolver.SolveTOIPositionConstraints(toiIndexA, toiIndexB))
			{
				break;
			}
		}
		Bodies[toiIndexA]._sweep.C0 = _positions[toiIndexA].c;
		Bodies[toiIndexA]._sweep.A0 = _positions[toiIndexA].a;
		Bodies[toiIndexB]._sweep.C0 = _positions[toiIndexB].c;
		Bodies[toiIndexB]._sweep.A0 = _positions[toiIndexB].a;
		_contactSolver.InitializeVelocityConstraints();
		for (int k = 0; k < subStep.velocityIterations; k++)
		{
			_contactSolver.SolveVelocityConstraints();
		}
		float h = subStep.dt;
		for (int l = 0; l < BodyCount; l++)
		{
			Vector2 c = _positions[l].c;
			float a = _positions[l].a;
			Vector2 v = ConstrainLinearVelocity(h, _velocities[l].v);
			float w = _velocities[l].w;
			float rotation = h * w;
			if (rotation * rotation > Settings.MaxRotationSquared)
			{
				float ratio = Settings.MaxRotation / Mathx.Abs(rotation);
				w *= ratio;
			}
			c += h * v;
			a += h * w;
			_positions[l].c = c;
			_positions[l].a = a;
			_velocities[l].v = v;
			_velocities[l].w = w;
			Body body = Bodies[l];
			body._sweep.C = c;
			body._sweep.A = a;
			body._linearVelocity = v;
			body._angularVelocity = w;
			body.SynchronizeTransform();
		}
		Report(_contactSolver._velocityConstraints);
	}

	/// <summary>
	/// Solves for <paramref name="body" />'s linear velocity using its current state.
	/// </summary>
	public static Vector2 SolveLinearVelocity(float timeStep, Vector2 gravity, Body body)
	{
		Vector2 rawVelocity = SolveRawLinearVelocity(timeStep, gravity, body);
		return ConstrainLinearVelocity(timeStep, rawVelocity);
	}

	/// <summary>
	/// Solves for <paramref name="body" />'s linear velocity using its current state without constraining the result.
	/// </summary>
	public static Vector2 SolveRawLinearVelocity(float timeStep, Vector2 gravity, Body body)
	{
		Vector2 velocity = body._linearVelocity;
		if (body.BodyType != BodyType.Dynamic)
		{
			return velocity;
		}
		velocity += (body.IgnoreGravity ? (timeStep * (body._invMass * body._force)) : (timeStep * (gravity + body._invMass * body._force)));
		ILinearDragSolver dragSolver = body.LinearDragSolver;
		if (dragSolver != null)
		{
			float? num = body.DragFactorSource?.LinearDragFactor;
			if (num.HasValue)
			{
				float factor = num.GetValueOrDefault();
				velocity = dragSolver.SolveDrag(timeStep, velocity, factor);
			}
			else
			{
				velocity = dragSolver.SolveDrag(timeStep, velocity);
			}
		}
		return velocity;
	}

	/// <summary>
	/// Returns <paramref name="rawLinearVelocity" /> constrained by the maximum translation value.
	/// </summary>
	public static Vector2 ConstrainLinearVelocity(float timeStep, Vector2 rawLinearVelocity)
	{
		Vector2 translation = timeStep * rawLinearVelocity;
		Vector2 velocity = rawLinearVelocity;
		if (Vector2.Dot(translation, translation) > Settings.MaxTranslationSquared)
		{
			float ratio = Settings.MaxTranslation / translation.Length();
			velocity *= ratio;
		}
		return velocity;
	}

	public void Add(Body body)
	{
		body.IslandIndex = BodyCount;
		Bodies[BodyCount++] = body;
	}

	public void Add(Contact contact)
	{
		_contacts[ContactCount++] = contact;
	}

	public void Add(Joint joint)
	{
		_joints[JointCount++] = joint;
	}

	private void Report(ContactVelocityConstraint[] constraints)
	{
		if (_contactManager != null)
		{
			for (int i = 0; i < ContactCount; i++)
			{
				Contact c = _contacts[i];
				_contactManager.PostSolve?.Invoke(c, constraints[i]);
			}
		}
	}
}
