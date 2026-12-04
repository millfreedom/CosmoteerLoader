using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Scene2D;
using Halfling.Scene2D.Physics;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships;

/// <summary>
/// Manages the physical properties of a ship.
/// </summary>
internal class ShipPhysics : PermanentShipComponent
{
	/// <summary>
	/// Abstract base class for storing info about ship physics fixtures.
	/// </summary>
	private abstract class FixtureInfo
	{
		public readonly Fixture Fixture;

		public int TreeKey;

		protected FixtureInfo(Fixture fixture)
		{
			Fixture = fixture;
		}

		/// <summary>
		/// Returns the part that has been collided with.
		/// </summary>
		public abstract Part? GetContactPart(Halfling.Geometry.Vector2 shipPoint, Ship ship);
	}

	/// <summary>
	/// Contains fixture information for rectangular fixtures covering multiple ship parts.
	/// </summary>
	private class CellsFixtureInfo : FixtureInfo
	{
		public readonly IntRect Rect;

		public readonly float Density;

		public CellsFixtureInfo(IntRect rect, float density, Fixture fixture)
			: base(fixture)
		{
			Rect = rect;
			Density = density;
		}

		/// <summary>
		/// Returns the part that has been collided with.
		/// </summary>
		public override Part? GetContactPart(Halfling.Geometry.Vector2 shipPoint, Ship ship)
		{
			shipPoint.X = Mathx.Clamp(shipPoint.X, (float)Rect.Left + 0.1f, (float)Rect.Right - 0.1f);
			shipPoint.Y = Mathx.Clamp(shipPoint.Y, (float)Rect.Top + 0.1f, (float)Rect.Bottom - 0.1f);
			return ship.Parts.GetPartUnderShipPoint(shipPoint);
		}
	}

	/// <summary>
	/// Contains fixture information about a circular fixture attached to a particular part.
	/// </summary>
	private class CustomFixtureInfo : FixtureInfo
	{
		public readonly Part Part;

		public readonly BaseCollider Collider;

		public CustomFixtureInfo(Part part, BaseCollider collider, Fixture fixture)
			: base(fixture)
		{
			Part = part;
			Collider = collider;
		}

		/// <summary>
		/// Returns the part that has been collided with.
		/// </summary>
		public override Part GetContactPart(Halfling.Geometry.Vector2 shipPoint, Ship ship)
		{
			return Part;
		}
	}

	private const int MAX_FIXTURE_WIDTH = 10;

	private const int MAX_FIXTURE_HEIGHT = 10;

	private readonly Dictionary<IntVector2, CellsFixtureInfo> _fixturesByCell = new Dictionary<IntVector2, CellsFixtureInfo>();

	private readonly Dictionary<BaseCollider, CustomFixtureInfo> _customFixtures = new Dictionary<BaseCollider, CustomFixtureInfo>();

	private readonly Dictionary<Part, List<Fixture>> _partCustomFixtures = new Dictionary<Part, List<Fixture>>();

	private readonly List<FixtureInfo> _fixturesToDestroy = new List<FixtureInfo>();

	private readonly GeoTree<FixtureInfo, IBounded2DShape> _fixtureTree = new GeoTree<FixtureInfo, IBounded2DShape>();

	private readonly Dictionary<IntVector2, (float Density, Category Categories)> _newCells = new Dictionary<IntVector2, (float, Category)>();

	private readonly List<Fixture> _newCustomFixtures = new List<Fixture>();

	private readonly CustomFixedUpdateProxy _updateFixtures2Proxy;

	private bool _updatedFixtures;

	/// <summary>
	/// Gets the actual Farseer physics body, or null if this component is disabled.
	/// This will assert if not called on the main thread.
	/// </summary>
	[Editable]
	public Body? Body => PhysicsWrapper.Body;

	/// <summary>
	/// Property to return ship rules without Ship.
	/// </summary>
	[Editable]
	public ShipRules Rules => Ship.Rules;

	/// <summary>
	/// Gets the ScenePhysicsWrapper that wraps the underlying Farseer physics body.
	/// </summary>
	[Editable]
	public ScenePhysicsWrapper PhysicsWrapper { get; }

	/// <summary>
	/// Gets the current mass of the ship for display purposes.
	/// When used for displaying mass, this should be called instead of Body.Mass because Body.Mass will be 1.0 if the body doesn't have any fixtures.
	/// </summary>
	public float DisplayMass
	{
		get
		{
			Body body = Body;
			if (body != null)
			{
				List<Fixture> fixtureList = body.FixtureList;
				if (fixtureList != null && fixtureList.Count > 0)
				{
					return Body.Mass;
				}
			}
			return 0f;
		}
	}

	/// <summary>
	/// Invoked when a collision Fixture has been added to the ship's physics Body.
	/// </summary>
	public event EventHandler<Fixture>? FixtureAdded;

	/// <summary>
	/// Invoked when a collision Fixture has been removed from the ship's physics Body.
	/// </summary>
	public event EventHandler<Fixture>? FixtureRemoved;

	/// <summary>
	/// Creates a new ship physics component.
	/// </summary>
	public ShipPhysics(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = -20;
		_updateFixtures2Proxy = new CustomFixedUpdateProxy(10, FixedUpdate, ship);
		ship.Components.Add(_updateFixtures2Proxy);
		PhysicsWrapper = new ScenePhysicsWrapper(CreateBody)
		{
			Interpolate = true,
			FixedUpdateBucket = 0,
			MaxAbsLinearVelocity = ship.Rules.MaxAbsLinearVelocity,
			MaxAbsAngularVelocity = ship.Rules.MaxAbsAngularVelocity
		};
		ship.Components.Add(PhysicsWrapper);
		PhysicsWrapper.CreatedBody += OnCreatedBody;
		PhysicsWrapper.DestroyingBody += OnDestroyingBody;
		ship.Parts.PartAdded += OnPartAdded;
		ship.Parts.PartRemoved += OnPartRemoved;
		ship.Components.Add(this);
	}

	/// <summary>
	/// Generates the integrity hash for the ship's physics state.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		FixedUpdatingEnabled.GetIntegrityHash(iHash);
		((Halfling.Geometry.Vector2)Body.LocalCenter).GetIntegrityHash(iHash);
		((Halfling.Geometry.Vector2)Body.WorldCenter).GetIntegrityHash(iHash);
		Body.Mass.GetIntegrityHash(iHash);
		Body.Inertia.GetIntegrityHash(iHash);
		((Halfling.Geometry.Vector2)Body.Position).GetIntegrityHash(iHash);
		Body.Rotation.GetIntegrityHash(iHash);
		((Halfling.Geometry.Vector2)Body.LinearVelocity).GetIntegrityHash(iHash);
		Body.AngularVelocity.GetIntegrityHash(iHash);
		ILinearDragSolver lds = Body.LinearDragSolver;
		if (lds != null)
		{
			((Halfling.Geometry.Vector2)lds.BasisVelocity).GetIntegrityHash(iHash);
		}
		Body.AngularDragSolver?.BasisVelocity.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether any of the ship's parts intersect with the specified world-relative shape.
	/// </summary>
	public bool IntersectsWithWorldShape<T>(T worldShape) where T : I2DShape, IShapeMethods<IBounded2DShape>
	{
		T localShape = PhysicsWrapper.TransformShapeFromWorld(worldShape);
		return _fixtureTree.HasIntersectsWith(localShape);
	}

	/// <summary>
	/// Returns the part whose collision geometry contains the specified world-relative point,
	/// or null if there is no such part.
	/// </summary>
	public Part? GetPartUnderWorldPoint(Halfling.Geometry.Vector2 worldPoint)
	{
		Halfling.Geometry.Vector2 shipPoint = Ship.DetTransformPointFromWorld(worldPoint);
		Halfling.Geometry.Vector2 physicsPoint = PhysicsWrapper.TransformPointFromWorld(worldPoint);
		Part part = (from geo in _fixtureTree.FindContains(physicsPoint)
			select geo.Object).FirstOrDefault()?.GetContactPart(shipPoint, Ship);
		if (part == null || part.Ship != Ship)
		{
			return null;
		}
		return part;
	}

	/// <summary>
	/// Returns the part hit by the specified contact,
	/// or null if there was no contact with a part.
	/// </summary>
	public Part? GetContactPart(Fixture contactFixture, Halfling.Geometry.Vector2 worldContactPoint, out BaseCollider? hitCollider)
	{
		return GetLocalContactPart(contactFixture, Ship.DetTransformPointFromWorld(worldContactPoint), out hitCollider);
	}

	/// <summary>
	/// Returns the part hit by the specified contact,
	/// or null if there was no contact with a part.
	/// </summary>
	public Part? GetLocalContactPart(Fixture contactFixture, Halfling.Geometry.Vector2 localContactPoint, out BaseCollider? hitCollider)
	{
		if (contactFixture == null)
		{
			throw new ArgumentNullException("contactFixture");
		}
		if (!(contactFixture.UserData is FixtureInfo fi))
		{
			hitCollider = null;
			return null;
		}
		Part part = fi.GetContactPart(localContactPoint, Ship);
		if (part?.Ship != null)
		{
			hitCollider = (fi as CustomFixtureInfo)?.Collider;
			return part;
		}
		hitCollider = null;
		return null;
	}

	/// <summary>
	/// Adds a circular collider to the ship.
	/// </summary>
	public void AddCustomCollider(BaseCollider collider, Circle shipCircle, float density, Category collisionCategories, Part part)
	{
		if (collider == null)
		{
			throw new ArgumentNullException("collider");
		}
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Circle physicsCircle = new Circle(in shipCircle.Center, shipCircle.Radius);
		CircleShape shape = new CircleShape(physicsCircle.Radius, density);
		shape.Position = physicsCircle.Center;
		Fixture fixture = new Fixture(shape);
		fixture.CollisionCategories = collisionCategories;
		fixture.Restitution = Rules.Restitution;
		CustomFixtureInfo cfi = (CustomFixtureInfo)(fixture.UserData = new CustomFixtureInfo(part, collider, fixture));
		cfi.TreeKey = _fixtureTree.AddGetKey(cfi, physicsCircle);
		_customFixtures.Add(collider, cfi);
		_newCustomFixtures.Add(fixture);
		if (!_partCustomFixtures.TryGetValue(part, out List<Fixture> partFixtures))
		{
			_partCustomFixtures.Add(part, partFixtures = new List<Fixture>());
		}
		partFixtures.Add(fixture);
		SetFixedUpdatingEnabled(enabled: true);
	}

	/// <summary>
	/// Adds a custom collider to the ship.
	/// </summary>
	public void AddCustomCollider(BaseCollider collider, Vertices vertices, float density, Category collisionCategories, Part part)
	{
		if (collider == null)
		{
			throw new ArgumentNullException("collider");
		}
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		float left = float.MaxValue;
		float right = float.MinValue;
		float top = float.MaxValue;
		float bottom = float.MinValue;
		foreach (System.Numerics.Vector2 vertex in vertices)
		{
			Halfling.Geometry.Vector2 p = vertex;
			left = Mathx.Min(p.X, left);
			right = Mathx.Max(p.X, right);
			top = Mathx.Min(p.Y, top);
			bottom = Mathx.Max(p.Y, bottom);
		}
		PolygonShape shape = new PolygonShape(vertices, density);
		Fixture fixture = new Fixture(shape);
		fixture.CollisionCategories = collisionCategories;
		fixture.Restitution = Rules.Restitution;
		CustomFixtureInfo cfi = (CustomFixtureInfo)(fixture.UserData = new CustomFixtureInfo(part, collider, fixture));
		cfi.TreeKey = _fixtureTree.AddGetKey(cfi, Rect.FromEdges(left, top, right, bottom));
		_customFixtures.Add(collider, cfi);
		_newCustomFixtures.Add(fixture);
		if (!_partCustomFixtures.TryGetValue(part, out List<Fixture> partFixtures))
		{
			_partCustomFixtures.Add(part, partFixtures = new List<Fixture>());
		}
		partFixtures.Add(fixture);
		SetFixedUpdatingEnabled(enabled: true);
	}

	/// <summary>
	/// Removes the specified custom collider that was previously added to the ship.
	/// </summary>
	public void RemoveCustomCollider(BaseCollider collider)
	{
		if (collider == null)
		{
			throw new ArgumentNullException("collider");
		}
		CustomFixtureInfo cfi = _customFixtures[collider];
		_newCustomFixtures.Remove(cfi.Fixture);
		cfi.Fixture.UserData = null;
		_customFixtures.Remove(collider);
		List<Fixture> partFixtures = _partCustomFixtures[cfi.Part];
		partFixtures.Remove(cfi.Fixture);
		if (partFixtures.Count == 0)
		{
			_partCustomFixtures.Remove(cfi.Part);
		}
		_fixturesToDestroy.Add(cfi);
		_updatedFixtures = true;
		SetFixedUpdatingEnabled(enabled: true);
	}

	/// <summary>
	/// Returns the custom fixture associated with the specified collider.
	/// </summary>
	public Fixture GetCustomFixture(BaseCollider collider)
	{
		if (collider == null)
		{
			throw new ArgumentNullException("collider");
		}
		return _customFixtures[collider].Fixture;
	}

	/// <summary>
	/// Returns all of the custom fixtures currently attached to the specified part, or null if there are none.
	/// </summary>
	public IReadOnlyList<Fixture>? GetCustomFixtures(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		_partCustomFixtures.TryGetValue(part, out List<Fixture> list);
		return list;
	}

	/// <summary>
	/// Forces an immediate physics fixture update.
	/// </summary>
	public void ForceUpdateFixtures()
	{
		for (int i = 0; i < _fixturesToDestroy.Count; i++)
		{
			FixtureInfo fi = _fixturesToDestroy[i];
			fi.Fixture.Body?.Remove(fi.Fixture);
			_fixtureTree.Remove(fi.TreeKey);
			FixtureRemoved?.Invoke(this, fi.Fixture);
			_updatedFixtures = true;
		}
		_fixturesToDestroy.Clear();
		if (Body != null)
		{
			ProcessUpdatedParts();
		}
		SetFixedUpdatingEnabled(enabled: false);
	}

	/// <summary>
	/// Writes the current state of the ship's physics to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Position", PhysicsWrapper.Location);
		writer.WriteToPath("Rotation", PhysicsWrapper.Rotation);
		writer.WriteToPath("LinearVelocity", PhysicsWrapper.LinearVelocity);
		writer.WriteToPath("AngularVelocity", PhysicsWrapper.AngularVelocity);
		writer.WriteToPath("LinearBasisVelocity", PhysicsWrapper.LinearDragBasisVelocity);
		writer.WriteToPath("AngularBasisVelocity", PhysicsWrapper.AngularDragBasisVelocity);
	}

	/// <summary>
	/// Reads the current state of the ship's physics from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Ship.Location = reader.ReadFromPath<Halfling.Geometry.Vector2>("Position");
		Ship.Rotation = reader.ReadFromPath<Direction>("Rotation");
		PhysicsWrapper.LinearVelocity = reader.ReadFromPath<Halfling.Geometry.Vector2>("LinearVelocity");
		PhysicsWrapper.AngularVelocity = reader.ReadFromPath<Angle>("AngularVelocity");
		PhysicsWrapper.LinearDragBasisVelocity = reader.ReadOptionalFromPath("LinearBasisVelocity", Halfling.Geometry.Vector2.Zero);
		PhysicsWrapper.AngularDragBasisVelocity = reader.ReadOptionalFromPath("AngularBasisVelocity", 0f);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		ForceUpdateFixtures();
	}

	/// <summary>
	/// Creates the physics body.
	/// </summary>
	private Body CreateBody(ScenePhysicsWrapper spw, Halfling.Geometry.Vector2 pos, Direction rot)
	{
		Body body = Sim.PhysicsWorld.CreateBody(pos, rot, BodyType.Dynamic);
		body.UseWholeBodyBroadPhase = true;
		body.LinearDragSolver = Ship.Rules.LinearDrag?.CreateLinearDragSolver();
		body.AngularDragSolver = Ship.Rules.AngularDrag?.CreateAngularDragSolver();
		body.DragFactorSource = Ship.Nebulas;
		body.UserData = Ship;
		body.AutoResetMassData = false;
		body.IsBullet = true;
		body.CCDThresholdVelocity = GameApp.Rules.Simulation.CCDThresholdVelocity * Ship.UniformScale;
		return body;
	}

	/// <summary>
	/// Called when the Body object has been created.
	/// </summary>
	private void OnCreatedBody(object? sender, EventArgs e)
	{
		Halfling.Geometry.Vector2 linearVelocity = Body.LinearVelocity;
		float angularVelocity = Body.AngularVelocity;
		foreach (Part part in Ship.Parts)
		{
			OnPartAdded(part);
		}
		ForceUpdateFixtures();
		Body.LinearVelocity = linearVelocity;
		Body.AngularVelocity = angularVelocity;
	}

	/// <summary>
	/// Called when the body object is about to be destroyed.
	/// </summary>
	private void OnDestroyingBody(object? sender, EventArgs e)
	{
		foreach (Part part in Ship.Parts)
		{
			OnPartRemoved(part);
		}
	}

	/// <summary>
	/// Called when a part is added to the ship.
	/// </summary>
	private void OnPartAdded(Part part)
	{
		if (Body == null || !part.Rules.GenerateRectCollider)
		{
			return;
		}
		foreach (IntVector2 cell in part.GetCells(part.Rules.RectColliderRectType))
		{
			AddCell(cell, part.Rules.Density, CollisionCategories.GetCollisionCategoriesFor(part.Rules, isHigh: false));
		}
	}

	/// <summary>
	/// Called when a part is removed from the ship.
	/// </summary>
	private void OnPartRemoved(Part part)
	{
		if (Body == null || !part.Rules.GenerateRectCollider)
		{
			return;
		}
		foreach (IntVector2 cell in part.GetCells(part.Rules.RectColliderRectType))
		{
			RemoveCell(cell);
		}
	}

	/// <summary>
	/// Adds the specified cell as one needing coverage by a fixture.
	/// </summary>
	private void AddCell(IntVector2 cell, float density, Category collisionCategories)
	{
		_newCells.Add(cell, (density, collisionCategories));
		SetFixedUpdatingEnabled(enabled: true);
	}

	/// <summary>
	/// Removes the specified cell as one needing coverage by a fixture.
	/// </summary>
	private void RemoveCell(IntVector2 cell)
	{
		if (_fixturesByCell.TryGetValue(cell, out CellsFixtureInfo cfi))
		{
			foreach (IntVector2 item in cfi.Rect)
			{
				IntVector2 cell2 = item;
				_fixturesByCell.Remove(cell2);
				if (cell2 != cell)
				{
					_newCells.Add(cell2, (cfi.Density, cfi.Fixture.CollisionCategories));
				}
			}
			_fixturesToDestroy.Add(cfi);
		}
		_newCells.Remove(cell);
		SetFixedUpdatingEnabled(enabled: true);
	}

	/// <summary>
	/// Processes all newly added or removed parts, combining them with other parts into physics fixtures.
	/// </summary>
	private void ProcessUpdatedParts()
	{
		while (_newCells.Count > 0)
		{
			var (cell, cellInfo) = _newCells.GetAnyItem();
			(float, Category) tuple2 = cellInfo;
			float density = tuple2.Item1;
			Category collisionCategories = tuple2.Item2;
			IntRect r = new IntRect(cell.X, cell.Y, 1, 1);
			bool expandingLeft = true;
			bool expandingUp = true;
			bool expandingRight = true;
			bool expandingDown = true;
			while (expandingLeft | expandingUp | expandingRight | expandingDown)
			{
				if (expandingLeft)
				{
					for (int y = r.Top; y < r.Bottom; y++)
					{
						if (!_newCells.Contains(new IntVector2(r.X - 1, y), cellInfo))
						{
							expandingLeft = false;
							break;
						}
					}
					if (expandingLeft)
					{
						r.Left--;
						if (r.Width >= 10)
						{
							expandingLeft = false;
							expandingRight = false;
						}
					}
				}
				if (expandingUp)
				{
					for (int x = r.Left; x < r.Right; x++)
					{
						if (!_newCells.Contains(new IntVector2(x, r.Y - 1), cellInfo))
						{
							expandingUp = false;
							break;
						}
					}
					if (expandingUp)
					{
						r.Top--;
						if (r.Height >= 10)
						{
							expandingUp = false;
							expandingDown = false;
						}
					}
				}
				if (expandingRight)
				{
					for (int i = r.Top; i < r.Bottom; i++)
					{
						if (!_newCells.Contains(new IntVector2(r.Right, i), cellInfo))
						{
							expandingRight = false;
							break;
						}
					}
					if (expandingRight)
					{
						r.Right++;
						if (r.Width >= 10)
						{
							expandingLeft = false;
							expandingRight = false;
						}
					}
				}
				if (!expandingDown)
				{
					continue;
				}
				for (int j = r.Left; j < r.Right; j++)
				{
					if (!_newCells.Contains(new IntVector2(j, r.Bottom), cellInfo))
					{
						expandingDown = false;
						break;
					}
				}
				if (expandingDown)
				{
					r.Bottom++;
					if (r.Height >= 10)
					{
						expandingUp = false;
						expandingDown = false;
					}
				}
			}
			if (!CombineWithExistingFixture(r, density, collisionCategories))
			{
				Rect fixtureRect = r;
				fixtureRect.Location *= Ship.Scale;
				fixtureRect.Size *= Ship.Scale;
				Fixture fixture = Body.CreateRectangle(fixtureRect.Width, fixtureRect.Height, density, fixtureRect.Center);
				fixture.CollisionCategories = collisionCategories;
				fixture.Restitution = Rules.Restitution;
				CellsFixtureInfo cfi = (CellsFixtureInfo)(fixture.UserData = new CellsFixtureInfo(r, density, fixture));
				cfi.TreeKey = _fixtureTree.AddGetKey(cfi, fixtureRect);
				foreach (IntVector2 cell2 in r)
				{
					_newCells.Remove(cell2);
					_fixturesByCell.Add(cell2, cfi);
				}
				FixtureAdded?.Invoke(this, fixture);
			}
			_updatedFixtures = true;
		}
		if (_newCustomFixtures.Count > 0)
		{
			foreach (Fixture fixture2 in _newCustomFixtures)
			{
				Body.Add(fixture2);
				FixtureAdded?.Invoke(this, fixture2);
			}
			_newCustomFixtures.Clear();
			_updatedFixtures = true;
		}
		if (_updatedFixtures)
		{
			Body.ResetMassData(1f, Rules.RotationalInertiaFactor);
			_updatedFixtures = false;
		}
	}

	/// <summary>
	/// Attempts to combine the specified new fixture rect with any existing fixture.
	/// </summary>
	/// <returns>Whether the fixtures were able to be combined.</returns>
	private bool CombineWithExistingFixture(IntRect newFixture, float density, Category collisionCategories)
	{
		IntVector2 fixtureCell = new IntVector2(newFixture.Left - 1, newFixture.Top);
		if (_fixturesByCell.TryGetValue(fixtureCell, out CellsFixtureInfo cfi) && cfi.Rect.Width < 10 && cfi.Density.Equals(density) && cfi.Rect.Y == newFixture.Y && cfi.Rect.Height == newFixture.Height && cfi.Fixture.CollisionCategories == collisionCategories)
		{
			_ReAddFixture(cfi);
			return true;
		}
		IntVector2 fixtureCell2 = new IntVector2(newFixture.Right, newFixture.Top);
		if (_fixturesByCell.TryGetValue(fixtureCell2, out CellsFixtureInfo cfi2) && cfi2.Rect.Width < 10 && cfi2.Density.Equals(density) && cfi2.Rect.Y == newFixture.Y && cfi2.Rect.Height == newFixture.Height && cfi2.Fixture.CollisionCategories == collisionCategories)
		{
			_ReAddFixture(cfi2);
			return true;
		}
		IntVector2 fixtureCell3 = new IntVector2(newFixture.Left, newFixture.Top - 1);
		if (_fixturesByCell.TryGetValue(fixtureCell3, out CellsFixtureInfo cfi3) && cfi3.Rect.Height < 10 && cfi3.Density.Equals(density) && cfi3.Rect.X == newFixture.X && cfi3.Rect.Width == newFixture.Width && cfi3.Fixture.CollisionCategories == collisionCategories)
		{
			_ReAddFixture(cfi3);
			return true;
		}
		IntVector2 fixtureCell4 = new IntVector2(newFixture.Left, newFixture.Bottom);
		if (_fixturesByCell.TryGetValue(fixtureCell4, out CellsFixtureInfo cfi4) && cfi4.Rect.Height < 10 && cfi4.Density.Equals(density) && cfi4.Rect.X == newFixture.X && cfi4.Rect.Width == newFixture.Width && cfi4.Fixture.CollisionCategories == collisionCategories)
		{
			_ReAddFixture(cfi4);
			return true;
		}
		return false;
		void _ReAddFixture(CellsFixtureInfo fixture)
		{
			Body.Remove(fixture.Fixture);
			_fixtureTree.Remove(fixture.TreeKey);
			FixtureRemoved?.Invoke(this, fixture.Fixture);
			foreach (IntVector2 cell in fixture.Rect)
			{
				_fixturesByCell.Remove(cell);
				_newCells.Add(cell, (fixture.Density, fixture.Fixture.CollisionCategories));
			}
			_updatedFixtures = true;
		}
	}

	/// <summary>
	/// Sets whether fixed updating is enabled or disabled.
	/// </summary>
	private void SetFixedUpdatingEnabled(bool enabled)
	{
		FixedUpdatingEnabled = enabled;
		_updateFixtures2Proxy.FixedUpdatingEnabled = enabled;
	}
}
