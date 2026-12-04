using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using Halfling.Performance;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Dynamics.Contacts;

namespace Halfling.Physics2D.Dynamics;

public class ContactManager
{
	/// <summary>
	/// Allows a bi-directional contact to be retrieved using its fixtures and indexes.
	/// Works bi-directionally so that either fixture/index pair may be specified first.
	/// </summary>
	private struct ContactKey(Fixture fixtureA, Fixture fixtureB, int indexA, int indexB) : IEquatable<ContactKey>
	{
		private Fixture _fixtureA = fixtureA;

		private Fixture _fixtureB = fixtureB;

		private int _indexA = indexA;

		private int _indexB = indexB;

		public bool Equals(ContactKey other)
		{
			if (_fixtureA != other._fixtureA || _fixtureB != other._fixtureB || _indexA != other._indexA || _indexB != other._indexB)
			{
				if (_fixtureA == other._fixtureB && _fixtureB == other._fixtureA && _indexA == other._indexB)
				{
					return _indexB == other._indexA;
				}
				return false;
			}
			return true;
		}

		public override bool Equals(object? obj)
		{
			if (obj is ContactKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(_fixtureA, _indexA) ^ HashCode.Combine(_fixtureB, _indexB);
		}

		public static bool operator ==(ContactKey left, ContactKey right)
		{
			return left.Equals(right);
		}

		public static bool operator !=(ContactKey left, ContactKey right)
		{
			return !left.Equals(right);
		}
	}

	/// <summary>
	/// A threshold for activating multiple cores to solve VelocityConstraints.
	/// An Island with a contact count above this threshold will use multiple threads to solve VelocityConstraints.
	/// A value of 0 will always use multithreading. A value of (int.MaxValue) will never use multithreading.
	/// Typical values are {128 or 256}.
	/// </summary>
	public int VelocityConstraintsMultithreadThreshold = int.MaxValue;

	/// <summary>
	/// A threshold for activating multiple cores to solve PositionConstraints.
	/// An Island with a contact count above this threshold will use multiple threads to solve PositionConstraints.
	/// A value of 0 will always use multithreading. A value of (int.MaxValue) will never use multithreading.
	/// Typical values are {128 or 256}.
	/// </summary>
	public int PositionConstraintsMultithreadThreshold = int.MaxValue;

	/// <summary>
	/// A threshold for activating multiple cores to solve Collide.
	/// An World with a contact count above this threshold will use multiple threads to solve Collide.
	/// A value of 0 will always use multithreading. A value of (int.MaxValue) will never use multithreading.
	/// Typical values are {128 or 256}.
	/// </summary>
	public int CollideMultithreadThreshold = int.MaxValue;

	/// <summary>
	/// Fires when a contact is created
	/// </summary>
	public BeginContactDelegate BeginContact;

	public IBroadPhase<BodyFixtureProxy> BroadPhase;

	public readonly ContactListHead ContactList;

	internal readonly ContactListHead _contactPoolList;

	/// <summary>
	/// Fires when a contact is deleted
	/// </summary>
	public EndContactDelegate EndContact;

	/// <summary>
	/// Fires when the broadphase detects that two bodies are close to each other.
	/// </summary>
	public BroadphaseDelegate<BodyFixtureProxy> OnBroadphaseCollision;

	/// <summary>
	/// Fires after the solver has run
	/// </summary>
	public PostSolveDelegate PostSolve;

	/// <summary>
	/// Fires before the solver runs
	/// </summary>
	public PreSolveDelegate PreSolve;

	private readonly Func<AABB, Category, int, object, bool> _broadPhaseQueryCallback;

	private readonly Action<BodyFixtureProxy, BodyFixtureProxy> _onFixturePhaseCollision;

	[ThreadStatic]
	private static BodyFixtureProxy s_broadPhaseOtherProxy;

	private readonly Dictionary<ContactKey, Contact> _contactLookup = new Dictionary<ContactKey, Contact>();

	private readonly List<(BodyFixtureProxy ProxyA, BodyFixtureProxy ProxyB)> _broadPhaseCollisions = new List<(BodyFixtureProxy, BodyFixtureProxy)>();

	private List<(BodyFixtureProxy ProxyA, BodyFixtureProxy ProxyB)>?[] _fixturePhaseCollisions = new List<(BodyFixtureProxy, BodyFixtureProxy)>[32];

	[ThreadStatic]
	private static int s_curFixturePhaseIndex;

	/// <summary>
	/// A temporary list of contacts to be updated during Collide().
	/// </summary>
	private List<Contact> updateList = new List<Contact>();

	public int ContactCount { get; private set; }

	internal ContactManager(IBroadPhase<BodyFixtureProxy> broadPhase)
	{
		ContactList = new ContactListHead();
		ContactCount = 0;
		_contactPoolList = new ContactListHead();
		BroadPhase = broadPhase;
		OnBroadphaseCollision = BroadPhaseAddPair;
		_broadPhaseQueryCallback = BroadPhaseQueryCallback;
		_onFixturePhaseCollision = FixturePhaseAddPair;
	}

	private void BroadPhaseAddPair(ref BodyFixtureProxy proxyA, ref BodyFixtureProxy proxyB)
	{
		_broadPhaseCollisions.Add((proxyA, proxyB));
	}

	private void BroadPhaseHandlePair(ref BodyFixtureProxy proxyA, ref BodyFixtureProxy proxyB)
	{
		Body bodyA = proxyA.Body;
		Body bodyB = proxyB.Body;
		if (bodyA == bodyB || !bodyB.ShouldCollide(bodyA) || (!bodyA.Awake && !bodyB.Awake && bodyA._angularVelocity.Squared() <= Island.AngTolSqr && bodyB._angularVelocity.Squared() <= Island.AngTolSqr && bodyA._linearVelocity.LengthSquared() <= Island.LinTolSqr && bodyB._linearVelocity.LengthSquared() <= Island.LinTolSqr))
		{
			return;
		}
		Fixture fixtureA = proxyA.Fixture;
		Fixture fixtureB = proxyB.Fixture;
		bool proceeded;
		if (fixtureA != null)
		{
			if (fixtureB != null)
			{
				FixturePhaseAddPair(proxyA, proxyB);
				return;
			}
			BroadPhase.GetFatAABB(proxyA.ProxyId, out var aabbA);
			Vector2 displacement = _CalculateReverseDisplacement(aabbA, bodyB);
			aabbA.Displace(displacement);
			AABB.InvTransform(ref bodyB._xf, ref aabbA);
			s_broadPhaseOtherProxy = proxyA;
			bodyB.FixtureTree.Query(_broadPhaseQueryCallback, ref aabbA, fixtureA.CollidesWith, fixtureA.CollisionCategories, out proceeded, bodyB);
		}
		else if (fixtureB != null)
		{
			BroadPhase.GetFatAABB(proxyB.ProxyId, out var aabbB);
			Vector2 displacement2 = _CalculateReverseDisplacement(aabbB, bodyA);
			aabbB.Displace(displacement2);
			AABB.InvTransform(ref bodyA._xf, ref aabbB);
			s_broadPhaseOtherProxy = proxyB;
			bodyA.FixtureTree.Query(_broadPhaseQueryCallback, ref aabbB, fixtureB.CollidesWith, fixtureB.CollisionCategories, out proceeded, bodyA);
		}
		else
		{
			DynamicTree<BodyFixtureProxy>.QueryPairsBetween(bodyA.FixtureTree, bodyA._xf, bodyA, bodyB.FixtureTree, bodyB._xf, bodyB, _CalculateDisplacement, _CalculateReverseDisplacement, _onFixturePhaseCollision);
		}
		static Vector2 _CalculateDisplacement(AABB aabb, Body body)
		{
			Vector2 relativeCenter = aabb.Center - body.WorldCenter;
			return Transform.Multiply(relativeCenter, ref body._displacement) - relativeCenter;
		}
		static Vector2 _CalculateReverseDisplacement(AABB aabb, Body body)
		{
			Vector2 relativeCenter = aabb.Center - body.WorldCenter;
			return Transform.Divide(relativeCenter, ref body._displacement) - relativeCenter;
		}
	}

	private bool BroadPhaseQueryCallback(AABB aabb, Category categories, int proxyId, object userData)
	{
		Body body = (Body)userData;
		BodyFixtureProxy proxy = body.FixtureTree.GetUserData(proxyId);
		FixturePhaseAddPair(proxy, s_broadPhaseOtherProxy);
		return true;
	}

	private void FixturePhaseAddPair(BodyFixtureProxy proxyA, BodyFixtureProxy proxyB)
	{
		_fixturePhaseCollisions[s_curFixturePhaseIndex].Add((proxyA, proxyB));
	}

	private void FixturePhaseHandlePair(ref BodyFixtureProxy proxyA, ref BodyFixtureProxy proxyB)
	{
		Fixture fixtureA = proxyA.Fixture;
		Fixture fixtureB = proxyB.Fixture;
		int indexA = proxyA.ChildIndex;
		int indexB = proxyB.ChildIndex;
		Body bodyA = fixtureA.Body;
		Body bodyB = fixtureB.Body;
		ContactKey contactKey = new ContactKey(fixtureA, fixtureB, indexA, indexB);
		if (_contactLookup.ContainsKey(contactKey) || !ShouldCollide(fixtureA, fixtureB))
		{
			return;
		}
		Contact c = Contact.Create(this, fixtureA, indexA, fixtureB, indexB);
		if (c != null)
		{
			_contactLookup.Add(contactKey, c);
			fixtureA = c.FixtureA;
			fixtureB = c.FixtureB;
			bodyA = fixtureA.Body;
			bodyB = fixtureB.Body;
			c.Prev = ContactList;
			c.Next = c.Prev.Next;
			c.Prev.Next = c;
			c.Next.Prev = c;
			ContactCount++;
			c._nodeA.Contact = c;
			c._nodeA.Other = bodyB;
			c._nodeA.Prev = null;
			c._nodeA.Next = bodyA.ContactList;
			if (bodyA.ContactList != null)
			{
				bodyA.ContactList.Prev = c._nodeA;
			}
			bodyA.ContactList = c._nodeA;
			c._nodeB.Contact = c;
			c._nodeB.Other = bodyA;
			c._nodeB.Prev = null;
			c._nodeB.Next = bodyB.ContactList;
			if (bodyB.ContactList != null)
			{
				bodyB.ContactList.Prev = c._nodeB;
			}
			bodyB.ContactList = c._nodeB;
			if ((!bodyA.Awake || !bodyB.Awake) && !fixtureA.IsSensor && !fixtureB.IsSensor && (bodyA._angularVelocity.Squared() > Island.AngTolSqr || bodyB._angularVelocity.Squared() > Island.AngTolSqr || bodyA._linearVelocity.LengthSquared() > Island.LinTolSqr || bodyB._linearVelocity.LengthSquared() > Island.LinTolSqr))
			{
				bodyA.Awake = true;
				bodyB.Awake = true;
			}
		}
	}

	internal void FindNewContacts()
	{
		BroadPhase.UpdatePairs(OnBroadphaseCollision);
		Util.EnsureCapacity(ref _fixturePhaseCollisions, _broadPhaseCollisions.Count, keepData: true, 2f);
		if (_broadPhaseCollisions.Count > 1 && FastParallel.IsRunning && FastParallel.ThreadCount > 0)
		{
			FastParallel.For(0, _broadPhaseCollisions.Count, (int from, int to, object? data) =>
			{
				ContactManager contactManager = (ContactManager)data;
				for (int k = from; k < to; k++)
				{
					(BodyFixtureProxy ProxyA, BodyFixtureProxy ProxyB) tuple3 = contactManager._broadPhaseCollisions[k];
					BodyFixtureProxy proxyA3 = tuple3.ProxyA;
					BodyFixtureProxy proxyB3 = tuple3.ProxyB;
					List<(BodyFixtureProxy, BodyFixtureProxy)>[] fixturePhaseCollisions2 = contactManager._fixturePhaseCollisions;
					int num2 = k;
					if (fixturePhaseCollisions2[num2] == null)
					{
						fixturePhaseCollisions2[num2] = new List<(BodyFixtureProxy, BodyFixtureProxy)>();
					}
					s_curFixturePhaseIndex = k;
					contactManager.BroadPhaseHandlePair(ref proxyA3, ref proxyB3);
				}
			}, this, copyStackData: false, 1, "FindNewContacts");
		}
		else
		{
			for (int i = 0; i < _broadPhaseCollisions.Count; i++)
			{
				(BodyFixtureProxy ProxyA, BodyFixtureProxy ProxyB) tuple = _broadPhaseCollisions[i];
				BodyFixtureProxy proxyA = tuple.ProxyA;
				BodyFixtureProxy proxyB = tuple.ProxyB;
				List<(BodyFixtureProxy, BodyFixtureProxy)>[] fixturePhaseCollisions = _fixturePhaseCollisions;
				int num = i;
				if (fixturePhaseCollisions[num] == null)
				{
					fixturePhaseCollisions[num] = new List<(BodyFixtureProxy, BodyFixtureProxy)>();
				}
				s_curFixturePhaseIndex = i;
				BroadPhaseHandlePair(ref proxyA, ref proxyB);
			}
		}
		for (int i2 = 0; i2 < _broadPhaseCollisions.Count; i2++)
		{
			List<(BodyFixtureProxy, BodyFixtureProxy)> list = _fixturePhaseCollisions[i2];
			for (int j = 0; j < list.Count; j++)
			{
				var (proxyA2, proxyB2) = list[j];
				FixturePhaseHandlePair(ref proxyA2, ref proxyB2);
			}
			list.Clear();
		}
		_broadPhaseCollisions.Clear();
	}

	internal void Destroy(Contact contact)
	{
		Fixture fixtureA = contact.FixtureA;
		Fixture fixtureB = contact.FixtureB;
		Body bodyA = fixtureA.Body;
		Body bodyB = fixtureB.Body;
		_contactLookup.Remove(new ContactKey(fixtureA, fixtureB, contact.ChildIndexA, contact.ChildIndexB));
		if (contact.IsTouching)
		{
			if (fixtureA != null && fixtureA.OnSeparation != null)
			{
				fixtureA.OnSeparation(fixtureA, fixtureB, contact);
			}
			if (fixtureB != null && fixtureB.OnSeparation != null)
			{
				fixtureB.OnSeparation(fixtureB, fixtureA, contact);
			}
			if (fixtureA != null && fixtureA.Body != null && fixtureA.Body.onSeparationEventHandler != null)
			{
				fixtureA.Body.onSeparationEventHandler(fixtureA, fixtureB, contact);
			}
			if (fixtureB != null && fixtureB.Body != null && fixtureB.Body.onSeparationEventHandler != null)
			{
				fixtureB.Body.onSeparationEventHandler(fixtureB, fixtureA, contact);
			}
			if (EndContact != null)
			{
				EndContact(contact);
			}
		}
		contact.Prev.Next = contact.Next;
		contact.Next.Prev = contact.Prev;
		contact.Next = null;
		contact.Prev = null;
		ContactCount--;
		if (contact._nodeA == bodyA.ContactList)
		{
			bodyA.ContactList = contact._nodeA.Next;
		}
		if (contact._nodeA.Prev != null)
		{
			contact._nodeA.Prev.Next = contact._nodeA.Next;
		}
		if (contact._nodeA.Next != null)
		{
			contact._nodeA.Next.Prev = contact._nodeA.Prev;
		}
		if (contact._nodeB == bodyB.ContactList)
		{
			bodyB.ContactList = contact._nodeB.Next;
		}
		if (contact._nodeB.Prev != null)
		{
			contact._nodeB.Prev.Next = contact._nodeB.Next;
		}
		if (contact._nodeB.Next != null)
		{
			contact._nodeB.Next.Prev = contact._nodeB.Prev;
		}
		contact.Destroy();
		contact.Next = _contactPoolList.Next;
		_contactPoolList.Next = contact;
	}

	internal void Collide()
	{
		if (ContactCount > CollideMultithreadThreshold && Environment.ProcessorCount > 1)
		{
			CollideMultiCore();
			return;
		}
		Contact c = ContactList.Next;
		while (c != ContactList)
		{
			Fixture fixtureA = c.FixtureA;
			Fixture fixtureB = c.FixtureB;
			int indexA = c.ChildIndexA;
			int indexB = c.ChildIndexB;
			Body bodyA = fixtureA.Body;
			Body bodyB = fixtureB.Body;
			if (!bodyA.Enabled || !bodyB.Enabled)
			{
				c = c.Next;
				continue;
			}
			if (c.FilterFlag)
			{
				if (!bodyB.ShouldCollide(bodyA))
				{
					Contact cNuke = c;
					c = c.Next;
					Destroy(cNuke);
					continue;
				}
				if (!ShouldCollide(fixtureA, fixtureB))
				{
					Contact cNuke2 = c;
					c = c.Next;
					Destroy(cNuke2);
					continue;
				}
				c.FilterFlag = false;
			}
			bool activeA = bodyA.Awake && bodyA.BodyType != BodyType.Static;
			bool activeB = bodyB.Awake && bodyB.BodyType != BodyType.Static;
			if (!activeA && !activeB)
			{
				c = c.Next;
				continue;
			}
			int proxyIdA = fixtureA.Proxies[indexA].ProxyId;
			int proxyIdB = fixtureB.Proxies[indexB].ProxyId;
			AABB aabbA;
			if (fixtureA.Body.UseWholeBodyBroadPhase)
			{
				fixtureA.Body.FixtureTree.GetFatAABB(proxyIdA, out aabbA);
				AABB.Transform(ref fixtureA.Body._xf, ref aabbA);
				aabbA.Displace(-fixtureA.Body._displacement.p);
			}
			else
			{
				BroadPhase.GetFatAABB(proxyIdA, out aabbA);
			}
			AABB aabbB;
			if (fixtureB.Body.UseWholeBodyBroadPhase)
			{
				fixtureB.Body.FixtureTree.GetFatAABB(proxyIdB, out aabbB);
				AABB.Transform(ref fixtureB.Body._xf, ref aabbB);
				aabbB.Displace(-fixtureB.Body._displacement.p);
			}
			else
			{
				BroadPhase.GetFatAABB(proxyIdB, out aabbB);
			}
			if (!AABB.TestOverlap(ref aabbA, ref aabbB))
			{
				Contact cNuke3 = c;
				c = c.Next;
				Destroy(cNuke3);
			}
			else
			{
				c.Update(this);
				c = c.Next;
			}
		}
	}

	internal void CollideMultiCore()
	{
		int lockOrder = 0;
		Contact c = ContactList.Next;
		while (c != ContactList)
		{
			Fixture fixtureA = c.FixtureA;
			Fixture fixtureB = c.FixtureB;
			int indexA = c.ChildIndexA;
			int indexB = c.ChildIndexB;
			Body bodyA = fixtureA.Body;
			Body bodyB = fixtureB.Body;
			if (!bodyA.Enabled || !bodyB.Enabled)
			{
				c = c.Next;
				continue;
			}
			if (c.FilterFlag)
			{
				if (!bodyB.ShouldCollide(bodyA))
				{
					Contact cNuke = c;
					c = c.Next;
					Destroy(cNuke);
					continue;
				}
				if (!ShouldCollide(fixtureA, fixtureB))
				{
					Contact cNuke2 = c;
					c = c.Next;
					Destroy(cNuke2);
					continue;
				}
				c.FilterFlag = false;
			}
			bool activeA = bodyA.Awake && bodyA.BodyType != BodyType.Static;
			bool activeB = bodyB.Awake && bodyB.BodyType != BodyType.Static;
			if (!activeA && !activeB)
			{
				c = c.Next;
				continue;
			}
			int proxyIdA = fixtureA.Proxies[indexA].ProxyId;
			int proxyIdB = fixtureB.Proxies[indexB].ProxyId;
			if (!BroadPhase.TestOverlap(proxyIdA, proxyIdB))
			{
				Contact cNuke3 = c;
				c = c.Next;
				Destroy(cNuke3);
			}
			else
			{
				updateList.Add(c);
				bodyA._lockOrder = lockOrder++;
				bodyB._lockOrder = lockOrder++;
				c = c.Next;
			}
		}
		FastParallel.For(0, updateList.Count, (int from, int to, object? data) =>
		{
			ContactManager contactManager = (ContactManager)data;
			for (int i = from; i < to; i++)
			{
				Contact contact = contactManager.updateList[i];
				Fixture fixtureA2 = contact.FixtureA;
				Fixture fixtureB2 = contact.FixtureB;
				Body body = fixtureA2.Body;
				Body body2 = fixtureB2.Body;
				int lockOrder2 = body._lockOrder;
				int lockOrder3 = body2._lockOrder;
				if (lockOrder2 == lockOrder3)
				{
					throw new Exception();
				}
				if (lockOrder2 > lockOrder3)
				{
					body = fixtureB2.Body;
					body2 = fixtureA2.Body;
				}
				while (true)
				{
					if (Interlocked.CompareExchange(ref body._lock, 1, 0) == 0)
					{
						if (Interlocked.CompareExchange(ref body2._lock, 1, 0) == 0)
						{
							break;
						}
						Interlocked.Exchange(ref body._lock, 0);
					}
				}
				contact.Update(contactManager);
				Interlocked.Exchange(ref body2._lock, 0);
				Interlocked.Exchange(ref body._lock, 0);
			}
		}, this, copyStackData: false, null, "CollideMultiCore");
		updateList.Clear();
	}

	private static bool ShouldCollide(Fixture fixtureA, Fixture fixtureB)
	{
		if (fixtureA.CollisionGroup != 0 && fixtureA.CollisionGroup == fixtureB.CollisionGroup)
		{
			return fixtureA.CollisionGroup > 0;
		}
		return (fixtureA.CollidesWith & fixtureB.CollisionCategories) != 0 && (fixtureB.CollidesWith & fixtureA.CollisionCategories) != 0;
	}
}
