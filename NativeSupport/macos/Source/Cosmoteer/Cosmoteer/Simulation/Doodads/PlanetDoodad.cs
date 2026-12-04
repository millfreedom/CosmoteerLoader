using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Planets;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Creative.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// A doodad that renders a planet in the background.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Planet")]
internal class PlanetDoodad : Doodad, ITransformableSimObject, ISelectableSimObject, IDeletableSimObject, IConfigurableSimObject
{
	/// <summary>
	/// Renders the planet.
	/// </summary>
	private class PlanetRenderer : SceneComponent, IPlanetRenderer, IComparable<IPlanetRenderer>, IMinimapDoodad, IDisposable
	{
		private readonly PlanetDoodad _doodad;

		private readonly PlanetDoodadRules _rules;

		private readonly PlanetStyleRules _style;

		private readonly float _maxLayerScale;

		private readonly IntVector2 _textureSize;

		private Planet _planet;

		private readonly CancellationTokenSource _cancelSource = new CancellationTokenSource();

		private RenderTarget? _prerendered;

		/// <summary>
		/// Gets the circle of this planet.
		/// </summary>
		public Circle Circle => new Circle(Node.WorldLocation, Node.WorldUniformScale / 2f * _maxLayerScale);

		/// <summary>
		/// Creates the PlanetRenderer.
		/// </summary>
		public PlanetRenderer(PlanetDoodad doodad, PlanetDoodadRules rules, bool instant, float textureScale)
		{
			PlanetRenderer planetRenderer = this;
			if (doodad == null)
			{
				throw new ArgumentNullException("doodad");
			}
			if (rules == null)
			{
				throw new ArgumentNullException("rules");
			}
			RenderBucket = -1061;
			_doodad = doodad;
			_rules = rules;
			_style = GameApp.Rules.Planets.Styles[rules.StyleID];
			_maxLayerScale = _style.Layers.Max((PlanetLayerRules l) => l?.Scale ?? 0f);
			_textureSize = (IntVector2)ILSpyHelper_AsRefReadOnly((Vector2)rules.TextureSize * textureScale * Settings.PlanetResolutionScale);
			doodad.WorldTransformChanged += OnWorldTransformChanged;
			if (instant)
			{
				_planet = new Planet(_style, _textureSize, doodad._seed.Confirmed);
			}
			else
			{
				_planet = new Planet(_style, new IntVector2(4, 4), doodad._seed.Confirmed, _cancelSource.Token, multiThreaded: false, TextureSampleMode.Linear);
			}
			Activated += delegate
			{
				planetRenderer.RootNode.BeforeDraw += planetRenderer.OnBeforeSceneDraw;
				planetRenderer.RootNode.AfterDraw += planetRenderer.OnAfterSceneDraw;
				if (!instant)
				{
					planetRenderer.GeneratePlanetLODs();
				}
			};
			Deactivated += delegate
			{
				planetRenderer.RootNode.BeforeDraw -= planetRenderer.OnBeforeSceneDraw;
				planetRenderer.RootNode.AfterDraw -= planetRenderer.OnAfterSceneDraw;
			};
			static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
			{
				//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
				return ref temp;
			}
		}

		/// <summary>
		/// Releases any unmanaged resources allocated by this planet renderer.
		/// </summary>
		public void Dispose()
		{
			_cancelSource.Cancel();
			_planet.Dispose();
			_prerendered?.Dispose();
		}

		/// <summary>
		/// Renders the planet.
		/// </summary>
		public void Draw()
		{
			DrawGhost(Node.WorldLocation, Node.WorldRotation, Node.WorldUniformScale, Color.White);
		}

		/// <summary>
		/// Draws a planet ghost at the specified location.
		/// </summary>
		public void DrawGhost(Vector2 worldCenter, Direction worldRot, float worldScale, Color color)
		{
			if (Settings.AnimateBackgrounds)
			{
				_prerendered?.Dispose();
				_prerendered = null;
				RotRect rr = RotRect.CenteredOn(in worldCenter, Vector2.One * worldScale, worldRot);
				_planet.Draw(rr, _doodad.GetLightNormal(), _doodad.Sim.Clock.Time, color);
				return;
			}
			float maxLayerScale = _style.Layers.Max((PlanetLayerRules l) => l?.Scale ?? 0f);
			PrerenderPlanet(worldRot, maxLayerScale);
			App.Graphics.SetToMaterial(_prerendered);
			RotRect rr2 = RotRect.CenteredOn(in worldCenter, Vector2.One * worldScale * maxLayerScale, worldRot);
			App.Graphics.Draw<Quad>(new Quad(rr2, _prerendered));
		}

		/// <summary>
		/// Renders this object into the minimap in world space.
		/// </summary>
		void IMinimapDoodad.DrawOnMinimap(float pixelScale, Color colorScale, RotRect minimapWorldBounds)
		{
			if (minimapWorldBounds.IntersectsWith(Circle))
			{
				DrawGhost(_doodad._originLoc, _doodad.WorldRotation, _doodad._originScale, _rules.MinimapColorScale * colorScale);
			}
		}

		/// <summary>
		/// Compares this PlanetRenderer to the specified other PlanetRenderer.
		/// </summary>
		public int CompareTo(IPlanetRenderer? other)
		{
			if (other == null)
			{
				return 1;
			}
			float ourDist = _doodad._distance.Confirmed;
			float theirDist = ((PlanetRenderer)other)._doodad._distance.Confirmed;
			return theirDist.CompareTo(ourDist);
		}

		/// <summary>
		/// Called when this SceneComponent has been activated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentActivated()
		{
			if (_rules.MinimapColorScale.A > 0f)
			{
				_doodad.Sim.Doodads.AddMinimapDoodad(this);
			}
		}

		/// <summary>
		/// Called when this SceneComponent has been deactivated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentDeactivated()
		{
			if (_rules.MinimapColorScale.A > 0f)
			{
				_doodad.Sim.Doodads.RemoveMinimapDoodad(this);
			}
		}

		/// <summary>
		/// Called before the scene is rendered to update the transform of the planet.
		/// </summary>
		private void OnBeforeSceneDraw(object? sender, DrawEventArgs e)
		{
			SetTransformForCamera(e.Camera);
		}

		/// <summary>
		/// Called after teh scene is rendered to update the transform of the planet.
		/// </summary>
		private void OnAfterSceneDraw(object? sender, DrawEventArgs e)
		{
			if (e.Camera == _doodad.Game?.Gui.Miniview.Camera)
			{
				SetTransformForCamera(_doodad.Sim.Camera.Camera);
			}
		}

		/// <summary>
		/// Sets the transform of the node to match the specified camera.
		/// </summary>
		private void SetTransformForCamera(SceneCamera cam)
		{
			Node.UniformScale = GetScaleFactor(cam, _doodad._distance.Confirmed) * _doodad._originScale;
			Vector2 origin = _doodad._originLoc;
			Vector2 delta = cam.Node.WorldLocation - origin;
			Node.Location = origin + delta * GetParallax(cam, _doodad._distance.Confirmed);
		}

		/// <summary>
		/// Draws this component onto the screen. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
		/// </summary>
		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			((ISimDoodadsManagerMembers)_doodad.Sim.Doodads).QueuePlanetRender((IPlanetRenderer)this, (_doodad.Game != null) ? _rules.RenderStage : PlanetDoodadRules.PlanetRenderStage.Lower);
		}

		/// <summary>
		/// Returns the world-relative bounding rect containing the renderable portions of this component.
		/// Returns null if this component should not be rendered.
		/// </summary>
		protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			return Circle.BoundingRect;
		}

		/// <summary>
		/// Generates planet levels-of-detail on separate threads.
		/// </summary>
		private async void GeneratePlanetLODs()
		{
			int width = Mathx.Min(8, _textureSize.X);
			int height = Mathx.Min(8, _textureSize.Y);
			while (width <= _textureSize.X && height <= _textureSize.Y)
			{
				int w = Mathx.Min(width, _textureSize.X);
				int h = Mathx.Min(height, _textureSize.Y);
				bool isFinalSize = width == _textureSize.X && height == _textureSize.Y;
				TextureSampleMode? overrideSampleMode = (isFinalSize ? ((TextureSampleMode?)null) : new TextureSampleMode?(TextureSampleMode.Linear));
				Planet p;
				try
				{
					if (_doodad.Game != null)
					{
						ThreadedTaskQueue taskQueue = _doodad.Game.SingleThreadTaskQueue;
						p = await taskQueue.Run((ThreadedTaskQueue ttq) => _CreatePlanetObject(), int.MaxValue);
					}
					else
					{
						p = await Task.Run((Func<Planet>)_CreatePlanetObject);
					}
				}
				catch (TaskCanceledException)
				{
					break;
				}
				if (_cancelSource.IsCancellationRequested)
				{
					p.Dispose();
					break;
				}
				Planet old = _planet;
				App.Director.ExecuteOnMainThread(() =>
				{
					old.Dispose();
					_prerendered?.Dispose();
					_prerendered = null;
				});
				_planet = p;
				width *= 2;
				height *= 2;
				Planet _CreatePlanetObject()
				{
					return new Planet(_style, new IntVector2(w, h), _doodad._seed.Confirmed, _cancelSource.Token, multiThreaded: false, overrideSampleMode);
				}
			}
		}

		/// <summary>
		/// Pre-renders the planet to a texture.
		/// </summary>
		[MemberNotNull("_prerendered")]
		private void PrerenderPlanet(Direction rot, float maxLayerScale)
		{
			if (_prerendered != null)
			{
				return;
			}
			_prerendered = App.Graphics.CreateRenderTarget((IntVector2)ILSpyHelper_AsRefReadOnly((Vector2)_textureSize * maxLayerScale));
			_prerendered.SampleMode = TextureSampleMode.Linear;
			RotRect rr = new RotRect(0f, 0f, 1f, 1f, Direction.Zero);
			Vector3 lightNormal = _doodad.GetLightNormal();
			lightNormal.XY = lightNormal.XY.RotateAroundOrigin(0f - (float)rot);
			ChannelMask oldWriteMask = App.Graphics.ChannelWriteMask;
			DepthBufferMode oldDepthMode = App.Graphics.DepthBufferMode;
			StencilBufferMode oldStencilMode = App.Graphics.StencilBufferMode;
			App.Graphics.ChannelWriteMask = ChannelMask.All;
			App.Graphics.DepthBufferMode = DepthBufferMode.Disabled;
			App.Graphics.StencilBufferMode = StencilBufferMode.Disabled;
			using (App.Graphics.PushRenderTarget(_prerendered))
			{
				using (App.Graphics.PushViewport(null))
				{
					using (App.Graphics.PushClipper(null))
					{
						using (App.Graphics.PushTransform(Matrix.Scaling(1f / maxLayerScale, 1f / maxLayerScale) * Matrix.ProjectionOrthographic(1f, 1f)))
						{
							_planet.Draw(rr, lightNormal, Time.Zero);
						}
					}
				}
			}
			App.Graphics.ChannelWriteMask = oldWriteMask;
			App.Graphics.DepthBufferMode = oldDepthMode;
			App.Graphics.StencilBufferMode = oldStencilMode;
			static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
			{
				//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
				return ref temp;
			}
		}

		/// <summary>
		/// Called when the node's world transform has changed.
		/// </summary>
		private void OnWorldTransformChanged(object? sender, EventArgs e)
		{
			SetNeedsReBound();
		}
	}

	/// <summary>
	/// Makes the planet into a light source.
	/// </summary>
	private class PlanetLightSource : SceneComponent, ILightSource
	{
		private readonly PlanetDoodad _doodad;

		/// <summary>
		/// Gets the location of the light source.
		/// </summary>
		public Vector3 LightSource => new Vector3(in _doodad._originLoc, _doodad._distance.Displayed);

		/// <summary>
		/// Creates the PlanetLightSource component.
		/// </summary>
		public PlanetLightSource(PlanetDoodad doodad)
		{
			if (doodad == null)
			{
				throw new ArgumentNullException("doodad");
			}
			_doodad = doodad;
			Activated += OnActivated;
			Deactivated += OnDeactivated;
		}

		/// <summary>
		/// Called when this component is activated.
		/// </summary>
		private void OnActivated(object? sender, EventArgs e)
		{
			((SimRoot)Node.Root).Rendering.AddLightSource(this);
		}

		/// <summary>
		/// Called when this component is deactivated.
		/// </summary>
		private void OnDeactivated(object? sender, EventArgs e)
		{
			((SimRoot)Node.Root).Rendering.RemoveLightSource(this);
		}
	}

	/// <summary>
	/// Handles any proximity effects inflicted by the planet.
	/// </summary>
	private class ProximityEffects : SceneComponent, IMinimapDoodad, IDisposable
	{
		/// <summary>
		/// Implements ICustomEffectShape for the proximity damage effects.
		/// </summary>
		private class CustomEffectInfo : ICustomEffectShape
		{
			public readonly Ship Ship;

			public readonly MultiMediaEffectNode Node;

			public readonly List<Vector2> Points = new List<Vector2>();

			public CustomEffectInfo(Ship ship, MultiMediaEffectNode node)
			{
				Ship = ship;
				Node = node;
				node.Parameters.CustomShape = this;
			}

			/// <summary>
			/// Returns whether this custom effect shape intersects with the specified RotRect.
			/// </summary>
			bool ICustomEffectShape.IntersectsWith(RotRect rr)
			{
				return Ship.WorldBoundingCircle.IntersectsWith(in rr);
			}

			/// <summary>
			/// Returns whether this custom effect shape intersects with the specified Circle.
			/// </summary>
			bool ICustomEffectShape.IntersectsWith(Circle c)
			{
				return Ship.WorldBoundingCircle.IntersectsWith(in c);
			}

			/// <summary>
			/// Returns the point on this custom shape that is closest to the specified point.
			/// </summary>
			Vector2 ICustomEffectShape.FindClosestPoint(Vector2 point)
			{
				return point;
			}

			/// <summary>
			/// Returns a random point within this shape.
			/// </summary>
			Vector2 ICustomEffectShape.GetRandomPoint(Rand rand)
			{
				return rand.SelectElement(Points);
			}
		}

		private readonly PlanetDoodad _doodad;

		private readonly PlanetDoodadRules.ProximityEffectsRules _rules;

		private readonly DamageAvoider? _instantKillAvoider;

		private readonly DamageAvoider? _raycastAvoider;

		private readonly ConditionalWeakTable<Ship, CustomEffectInfo> _shipEffects = new ConditionalWeakTable<Ship, CustomEffectInfo>();

		private readonly CircleRenderer? _raycastDamageCircle;

		private readonly CircleRenderer? _raycastDamageMinimapCircle;

		/// <summary>
		/// Creates a new ProximityDamage component for the specified planet.
		/// </summary>
		public ProximityEffects(PlanetDoodad doodad, PlanetDoodadRules.ProximityEffectsRules rules)
		{
			if (doodad == null)
			{
				throw new ArgumentNullException("doodad");
			}
			if (rules == null)
			{
				throw new ArgumentNullException("rules");
			}
			_doodad = doodad;
			_rules = rules;
			float? instantKillRadiusFactor = rules.InstantKillRadiusFactor;
			if (instantKillRadiusFactor.HasValue)
			{
				float ikrf = instantKillRadiusFactor.GetValueOrDefault();
				_instantKillAvoider = new DamageAvoider(doodad, ikrf * _doodad._originScale / 2f);
			}
			instantKillRadiusFactor = rules.EffectsRadiusFactor;
			if (instantKillRadiusFactor.HasValue)
			{
				float erf = instantKillRadiusFactor.GetValueOrDefault();
				_raycastAvoider = new DamageAvoider(doodad, erf * _doodad._originScale / 2f);
			}
			doodad.WorldTransformChanged += OnWorldTransformChanged;
			FixedUpdateBucket = 7;
			RenderBucket = -1050;
			RenderingEnabled = rules.EffectsRadiusFactor.HasValue && rules.WarningCircle != null;
			if (rules.EffectsRadiusFactor.HasValue)
			{
				if (rules.WarningCircle != null)
				{
					_raycastDamageCircle = new CircleRenderer(rules.WarningCircle);
				}
				if (rules.WarningMinimapCircle != null)
				{
					_raycastDamageMinimapCircle = new CircleRenderer(rules.WarningMinimapCircle);
				}
			}
		}

		/// <summary>
		/// Releases the graphics memory allocated by this ProximityDamage component.
		/// </summary>
		public void Dispose()
		{
			_raycastDamageCircle?.Dispose();
			_raycastDamageMinimapCircle?.Dispose();
		}

		/// <summary>
		/// Renders this object into the minimap in world space.
		/// </summary>
		void IMinimapDoodad.DrawOnMinimap(float pixelScale, Color colorScale, RotRect minimapWorldBounds)
		{
			if (minimapWorldBounds.IntersectsWith(GetRenderCircle()))
			{
				float r = _rules.EffectsRadiusFactor.Value * _doodad._originScale / 2f;
				_raycastDamageMinimapCircle.Thickness = _rules.WarningMinimapCircle.Thickness * pixelScale;
				_raycastDamageMinimapCircle.InnerRadius = r - _raycastDamageMinimapCircle.Thickness;
				Rect newUVRect = _rules.WarningMinimapCircle.UVRect;
				newUVRect.Width = Mathx.Ceiling(newUVRect.Width * 2f * (float)Math.PI * r / _rules.WarningMinimapCircle.Thickness);
				_raycastDamageMinimapCircle.UVRect = newUVRect;
				_raycastDamageMinimapCircle.Draw(App.Graphics, _doodad._originLoc, colorScale);
			}
		}

		/// <summary>
		/// Called when this SceneComponent has been activated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentActivated()
		{
			if (_instantKillAvoider != null)
			{
				_doodad.Sim.Doodads.AddAvoidableDoodad(_instantKillAvoider);
			}
			if (_raycastAvoider != null)
			{
				_doodad.Sim.Doodads.AddAvoidableDoodad(_raycastAvoider);
			}
			if (_rules.EffectsRadiusFactor.HasValue && _rules.WarningMinimapCircle != null)
			{
				_doodad.Sim.Doodads.AddMinimapDoodad(this);
			}
		}

		/// <summary>
		/// Called when this SceneComponent has been deactivated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentDeactivated()
		{
			if (_instantKillAvoider != null)
			{
				_doodad.Sim.Doodads.RemoveAvoidableDoodad(_instantKillAvoider);
			}
			if (_raycastAvoider != null)
			{
				_doodad.Sim.Doodads.RemoveAvoidableDoodad(_raycastAvoider);
			}
			if (_rules.EffectsRadiusFactor.HasValue && _rules.WarningMinimapCircle != null)
			{
				_doodad.Sim.Doodads.RemoveMinimapDoodad(this);
			}
			foreach (var (ship2, info) in (IEnumerable<KeyValuePair<Ship, CustomEffectInfo>>)_shipEffects)
			{
				if (ship2.Sim != null)
				{
					info.Node.EndContinuous();
				}
			}
		}

		/// <summary>
		/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's FixedUpdateables collection.
		/// </summary>
		protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
		{
			float? instantKillRadiusFactor = _rules.InstantKillRadiusFactor;
			if (instantKillRadiusFactor.HasValue)
			{
				float ikr = instantKillRadiusFactor.GetValueOrDefault();
				float r = ikr * _doodad._originScale / 2f;
				Circle c = new Circle(in _doodad._originLoc, r);
				using TempList<Ship> ships = TempList<Ship>.Alloc();
				_doodad.Sim.Ships.DetFindIntersectingWith(c, ships);
				foreach (Ship ship in ships)
				{
					float damageFactor = _doodad.Sim.Mode.GetDamageFactor(-3, ship.Metadata.PlayerIndex);
					if (damageFactor <= 0f)
					{
						continue;
					}
					using TempList<Part> parts = TempList<Part>.Alloc();
					ship.Parts.DetFindIntersectsWithWorldShape(c, parts);
					foreach (Part part in parts)
					{
						if (!ship.IsInvulnerable)
						{
							part.OnHit(part.Health);
						}
					}
				}
			}
			if (!(_rules.RaycastsPerDiameterPerSecond > 0f))
			{
				return;
			}
			instantKillRadiusFactor = _rules.EffectsRadiusFactor;
			if (!instantKillRadiusFactor.HasValue)
			{
				return;
			}
			float erf = instantKillRadiusFactor.GetValueOrDefault();
			Circle c2 = new Circle(in _doodad._originLoc, erf * _doodad._originScale / 2f);
			using TempList<Ship> ships2 = TempList<Ship>.Alloc();
			_doodad.Sim.Ships.DetFindIntersectingWith(c2.Inflate(_rules.EffectsRadiusFactorShipQueryBuffer), ships2);
			foreach (Ship item in ships2)
			{
				Ship ship2 = item;
				HashSet<ID<ShipRules>>? ignoreShipTypes = _rules.IgnoreShipTypes;
				if (ignoreShipTypes != null && ignoreShipTypes.Contains(ship2.Rules.ID))
				{
					continue;
				}
				CustomEffectInfo fx = null;
				if (_rules.MediaEffects != null)
				{
					_shipEffects.TryGetValue(ship2, out fx);
					if (fx == null || fx.Node.Parent != ship2)
					{
						fx = new CustomEffectInfo(ship2, MultiMediaEffectNode.Alloc(_rules.MediaEffects, ship2, Vector2.Zero, Direction.Zero));
						_shipEffects.AddOrUpdate(ship2, fx);
						fx.Node.PlayContinuous();
					}
					fx.Node.Parameters.Intensity = 0f;
					fx.Points.Clear();
				}
				float radius = ship2.WorldBoundingRadius + ArcShield.GetAllOnShip(ship2).Max((Func<ArcShield, float?>)((ArcShield s) => s.WorldRadius)).GetValueOrDefault();
				float diameter = radius * 2f;
				int raycasts = (int)Mathx.Ceiling(diameter * _rules.RaycastsPerDiameterPerSecond * (float)fixedUpdater.Interval);
				for (int i = 0; i < raycasts; i++)
				{
					Arc arcToShip = Arc.FromCircleTangents(in c2.Center, new Circle(ship2.DetWorldCenter, radius)) ?? Arc.ThreeSixty;
					Direction dir = ship2.Sim.Rand.Direction(arcToShip);
					float distToShip = c2.Center.DistanceTo(ship2.DetWorldCenter);
					Vector2 worldRaycastStart = c2.Center;
					Vector2 worldRaycastEnd = c2.Center + Vector2.FromAngle(dir) * Mathx.Min(distToShip + radius, c2.Radius);
					worldRaycastStart = worldRaycastEnd.TranslateToward(in worldRaycastStart, diameter);
					Vector2 localRaycastStart = ship2.DetTransformPointFromWorld(worldRaycastStart);
					Vector2 localRaycastEnd = ship2.DetTransformPointFromWorld(worldRaycastEnd);
					_DoRaycast(Category.Cat2 | Category.Cat9);
					_DoRaycast(Category.Cat3);
					void _DoRaycast(Category collisionCategories)
					{
						Fixture f = ship2.Physics.Body.RayCastFirst(localRaycastStart, localRaycastEnd, out var localHitPoint, out var _, collisionCategories, 0f, _ValidateFixture);
						if (f != null)
						{
							Vector2 worldHitPoint = ship2.DetTransformPointToWorld(localHitPoint);
							float dist = c2.Center.DistanceTo(in worldHitPoint);
							float ikr2 = (_rules.InstantKillRadiusFactor * _doodad._originScale / 2f).GetValueOrDefault();
							float t = Mathx.Pow(Mathx.InverseLerp(ikr2, c2.Radius, dist), _rules.EffectsDistanceExponent);
							float effectScale = Mathx.Lerp(_rules.EffectsScaleOverDistance, t);
							worldRaycastEnd = worldHitPoint;
							localRaycastEnd = localHitPoint;
							if (fx != null)
							{
								fx.Points.Add(localHitPoint);
								fx.Node.Parameters.Intensity += effectScale;
							}
							BaseCollider hitCollider = null;
							if (_rules.HitOperationalEffects != null || _rules.HitStructuralEffects != null)
							{
								Part part2 = ship2.Physics.GetContactPart(f, worldHitPoint, out hitCollider);
								if (part2 != null)
								{
									if (_rules.HitOperationalEffects != null && part2.Rules.HealthType == HealthType.Operational)
									{
										using (HitEffectParams ep = _AllocHitEffectParams(worldHitPoint, effectScale, hitCollider))
										{
											ep.HitPart = part2;
											ep.Target = part2;
											_rules.HitOperationalEffects.DoEffect(ep);
											return;
										}
									}
									if (_rules.HitStructuralEffects != null && part2.Rules.HealthType == HealthType.Structural)
									{
										using (HitEffectParams ep2 = _AllocHitEffectParams(worldHitPoint, effectScale, hitCollider))
										{
											ep2.HitPart = part2;
											ep2.Target = part2;
											_rules.HitStructuralEffects.DoEffect(ep2);
											return;
										}
									}
									return;
								}
							}
							if (_rules.HitShieldEffects != null && f.UserData is ArcShield shield)
							{
								using HitEffectParams ep3 = _AllocHitEffectParams(worldHitPoint, effectScale, hitCollider);
								ep3.HitPart = shield.Part;
								ep3.HitShield = shield;
								ep3.Target = shield.Part;
								_rules.HitShieldEffects.DoEffect(ep3);
							}
						}
					}
					bool _ValidateFixture(Fixture f2, Vector2 p)
					{
						if (f2.UserData is ArcShield shield)
						{
							Vector2 worldPoint = ship2.DetTransformPointToWorld(p);
							Vector2 offset = ship2.DetTransformVectorToWorld(localRaycastEnd - localRaycastStart);
							Vector2 shipVel = (shield.Ship?.Physics.Body?.GetLinearVelocityFromWorldPoint(worldPoint)).GetValueOrDefault();
							return shield.ValidateShieldHit(worldPoint, offset + shipVel);
						}
						return true;
					}
				}
				HitEffectParams _AllocHitEffectParams(Vector2 worldHitPoint, float effectScale, BaseCollider? hitCollider)
				{
					HitEffectParams ep = HitEffectParams.Alloc(_doodad.Sim, worldHitPoint);
					ep.EffectScale = effectScale;
					ep.WorldDirection = _doodad._originLoc.DirectionTo(in worldHitPoint);
					ep.HitShip = ship2;
					ep.HitCollider = hitCollider;
					ep.TargetShip = ship2;
					return ep;
				}
			}
			using TempList<SpaceCrew> crew = TempList<SpaceCrew>.Alloc();
			_doodad.Sim.Crew.DetFindSpaceCrewIntersectingWith(c2, crew);
			foreach (SpaceCrew sc in crew)
			{
				sc.Soul.Kill(DeathCause.Fire);
			}
		}

		/// <summary>
		/// Draws this component onto the screen. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
		/// </summary>
		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			if (_doodad.Game != null && _doodad.Game.Gui.RootWidget.SelfActive)
			{
				float r = _rules.EffectsRadiusFactor.Value * _doodad._originScale / 2f;
				_raycastDamageCircle.Thickness = _rules.WarningCircle.Thickness * Mathx.Pow(camera.Node.WorldUniformScale, _rules.WarningCircleThicknessZoomExponent);
				_raycastDamageCircle.InnerRadius = r - _raycastDamageCircle.Thickness;
				Rect newUVRect = _rules.WarningCircle.UVRect;
				newUVRect.Width = Mathx.Ceiling(newUVRect.Width * 2f * (float)Math.PI * r / _rules.WarningCircle.Thickness);
				_raycastDamageCircle.UVRect = newUVRect;
				_raycastDamageCircle.Draw(App.Graphics, _doodad._originLoc, Color.White);
			}
		}

		/// <summary>
		/// Returns the world-relative bounding rect containing the renderable portions of this component.
		/// Returns null if this component should not be rendered.
		/// </summary>
		protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			return GetRenderCircle().BoundingRect;
		}

		/// <summary>
		/// Returns the world-relative circle in which in the damage area will be rendered.
		/// </summary>
		private Circle GetRenderCircle()
		{
			return new Circle(in _doodad._originLoc, _rules.EffectsRadiusFactor.Value * _doodad._originScale / 2f);
		}

		/// <summary>
		/// Called when the node's world transform has changed.
		/// </summary>
		private void OnWorldTransformChanged(object? sender, EventArgs e)
		{
			SetNeedsReBound();
		}
	}

	/// <summary>
	/// Implements IAvoidableDoodad to keep ships away from a planet's damage zone.
	/// </summary>
	private class DamageAvoider : IAvoidableDoodad
	{
		private readonly PlanetDoodad _doodad;

		private readonly float _radius;

		/// <summary>
		/// Gets the circular area that ships should avoid.
		/// </summary>
		public Circle WorldCircle => new Circle(in _doodad._originLoc, _radius);

		/// <summary>
		/// Gets the mass of this doodad.
		/// </summary>
		float IAvoidableDoodad.Mass => float.PositiveInfinity;

		/// <summary>
		/// Gets the velocity at which this doodad is moving.
		/// </summary>
		Vector2 IAvoidableDoodad.LinearVelocity => Vector2.Zero;

		/// <summary>
		/// Creates a new DamageAvoider with the given radius.
		/// </summary>
		public DamageAvoider(PlanetDoodad doodad, float radius)
		{
			_doodad = doodad;
			_radius = radius;
		}

		/// <summary>
		/// Returns whether this doodad matches any of the specified tags.
		/// </summary>
		bool IAvoidableDoodad.MatchesTags(HashSet<ID<SimObjectSpawner>>? tags)
		{
			if (tags != null && _doodad.Tags != null)
			{
				return tags.Overlaps(_doodad.Tags);
			}
			return false;
		}
	}

	/// <summary>
	/// Exposes a method that renders a planet.
	/// </summary>
	public interface IPlanetRenderer : IComparable<IPlanetRenderer>
	{
		/// <summary>
		/// Renders the planet.
		/// </summary>
		void Draw();
	}

	/// <summary>
	/// Contains methods of SimDoodadsManager that should only be called by PlanetDoodad.
	/// </summary>
	public interface ISimDoodadsManagerMembers
	{
		/// <summary>
		/// Queues the specified planet for rendering in back-to-front order.
		/// </summary>
		void QueuePlanetRender(IPlanetRenderer planet, PlanetDoodadRules.PlanetRenderStage stage);
	}

	private PlanetRenderer _renderer;

	private PlanetLightSource? _lightSource;

	private ProximityEffects? _proximityEffects;

	private MPValue<ID<DoodadRules>> _style;

	[Serialize]
	private MPValue<uint> _seed;

	[Serialize]
	private Vector2 _originLoc;

	[Serialize]
	private float _originScale;

	[Serialize]
	private MPValue<float> _distance;

	[Serialize(Optional = true, DefaultValue = 1f)]
	private float _textureScale;

	private PlanetDoodadConfigWindow? _configWindow;

	/// <summary>
	/// Gets the rules for this planet doodad.
	/// </summary>
	public new PlanetDoodadRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PlanetDoodadRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the style of the planet.
	/// </summary>
	public MPValue<ID<DoodadRules>> Style
	{
		get
		{
			return _style;
		}
		set
		{
			bool changed = value.Confirmed != _style.Confirmed;
			if (changed)
			{
				Components.Remove(_renderer);
				_renderer.Dispose();
				if (_proximityEffects != null)
				{
					Components.Remove(_proximityEffects);
					_proximityEffects = null;
				}
			}
			_style = value;
			if (!changed)
			{
				return;
			}
			float scaleT = Mathx.InverseLerp(Rules.ScaleRange, _originScale);
			float distT = Mathx.InverseLerp(Rules.DistanceRange, _distance.Confirmed);
			base.Rules = GameApp.Rules.GetDoodadRules(_style.Confirmed);
			_originScale = Mathx.Lerp(Rules.ScaleRange, scaleT);
			_distance = new MPValue<float>(Mathx.Lerp(Rules.DistanceRange, distT));
			_renderer = new PlanetRenderer(this, Rules, instant: false, _textureScale);
			Components.Add(_renderer);
			if (Rules.IsLightSource)
			{
				if (_lightSource == null)
				{
					_lightSource = new PlanetLightSource(this);
					Components.Add(_lightSource);
				}
			}
			else if (_lightSource != null)
			{
				Components.Remove(_lightSource);
				_lightSource = null;
			}
			if (Rules.ProximityEffects != null)
			{
				_proximityEffects = new ProximityEffects(this, Rules.ProximityEffects);
				Components.Add(_proximityEffects);
			}
		}
	}

	/// <summary>
	/// Gets or sets the seed used to generate the planet.
	/// </summary>
	public MPValue<uint> Seed
	{
		get
		{
			return _seed;
		}
		set
		{
			bool changed = value.Confirmed != _seed.Confirmed;
			if (changed)
			{
				Components.Remove(_renderer);
				_renderer.Dispose();
			}
			_seed = value;
			if (changed)
			{
				_renderer = new PlanetRenderer(this, Rules, instant: false, _textureScale);
				Components.Add(_renderer);
			}
		}
	}

	/// <summary>
	/// Gets or sets the distance of the planet from the gameplay plane.
	/// </summary>
	public MPValue<float> Distance
	{
		get
		{
			return _distance;
		}
		set
		{
			_distance = value;
		}
	}

	/// <summary>
	/// Gets the world-relative selection rectangle that should be rendered when this object is selected.
	/// </summary>
	RotRect ISelectableSimObject.SelectionRect => _renderer.Circle.BoundingRect.RotateAroundCenter(WorldRotation);

	/// <summary>
	/// Gets the world-relative center of this object.
	/// </summary>
	Vector2 ITransformableSimObject.WorldCenter => WorldLocation;

	/// <summary>
	/// Gets the world-relative scale of this object.
	/// </summary>
	float ITransformableSimObject.WorldScale => WorldUniformScale;

	/// <summary>
	/// Gets the minimum world-relative scale of this object.
	/// </summary>
	float ITransformableSimObject.MinWorldScale => GetScaleFactor(Sim.Camera.Camera, _distance.Confirmed) * Rules.ScaleRange.Min;

	/// <summary>
	/// Gets the maximum world-relative scale of this object.
	/// </summary>
	float ITransformableSimObject.MaxWorldScale => GetScaleFactor(Sim.Camera.Camera, _distance.Confirmed) * Rules.ScaleRange.Max;

	/// <summary>
	/// Creates a new PlanetDoodad with the specified rules and location.
	/// </summary>
	public PlanetDoodad(PlanetDoodadRules rules, uint seed, Vector2 originLoc, float originScale, float distance, bool instant, bool isForMenu = false, float textureScale = 1f, ObjectID id = default(ObjectID), HashSet<ID<SimObjectSpawner>>? spawnTags = null)
		: base(rules, id, spawnTags)
	{
		_style = new MPValue<ID<DoodadRules>>(rules.ID);
		_seed = new MPValue<uint>(seed);
		_originLoc = originLoc;
		_originScale = originScale;
		_distance = new MPValue<float>(distance);
		_textureScale = textureScale;
		ConstructComponents(instant, isForMenu);
	}

	/// <summary>
	/// Reads a PlanetDoodad from the specified reader.
	/// </summary>
	[GenericConstructor]
	public PlanetDoodad(GenericSerialReader reader)
		: base(reader)
	{
		_style = new MPValue<ID<DoodadRules>>(Rules.ID);
		Rotation = reader.ReadOptionalFromPath("Rotation", Direction.Zero);
		ConstructComponents(instant: true);
	}

	/// <summary>
	/// Should be called by a constructor to create the underlying components.
	/// </summary>
	[MemberNotNull("_renderer")]
	private void ConstructComponents(bool instant, bool isForMenu = false)
	{
		_renderer = new PlanetRenderer(this, Rules, instant, _textureScale);
		Components.Add(_renderer);
		if (!isForMenu)
		{
			if (Rules.IsLightSource)
			{
				_lightSource = new PlanetLightSource(this);
				Components.Add(_lightSource);
			}
			if (Rules.ProximityEffects != null)
			{
				_proximityEffects = new ProximityEffects(this, Rules.ProximityEffects);
				Components.Add(_proximityEffects);
			}
		}
	}

	/// <summary>
	/// Writes this doodad to the specified writer.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		writer.WriteToPath("Rotation", Rotation);
	}

	/// <summary>
	/// Returns whether this object intersects with the specified world-relative RotRect.
	/// </summary>
	bool ISelectableSimObject.IntersectsWith(RotRect rr)
	{
		return _renderer.Circle.IntersectsWith(in rr);
	}

	/// <summary>
	/// Causes this object to remove itself from the game simulation.
	/// </summary>
	void IDeletableSimObject.DeleteSelf()
	{
		Sim.Doodads.Remove(this, dispose: true);
	}

	/// <summary>
	/// Attempts to set this object's local center, rotation, and scale. Use GetLocalTransform() to convert world coordinates to local coordinates.
	/// </summary>
	/// <returns>Whether the transform was successful.</returns>
	bool ITransformableSimObject.SetLocalTransform(Vector2 localCenter, Direction localRot, float localScale)
	{
		_originLoc = localCenter;
		Rotation = localRot;
		_originScale = localScale;
		return true;
	}

	/// <summary>
	/// Outputs the local center, rotation, and scale given the specified world-relative center, rotation, and scale.
	/// Use the local coordinates when calling SetLocalTransform().
	/// </summary>
	void ITransformableSimObject.GetLocalTransform(Vector2 worldCenter, Direction worldRot, float worldScale, out Vector2 localCenter, out Direction localRot, out float localScale)
	{
		localCenter = GetOriginLocationFromVisual(Sim.Camera.Camera, worldCenter, _distance.Confirmed);
		localRot = worldRot;
		localScale = Mathx.Clamp(GetOriginScaleFromVisual(Sim.Camera.Camera, worldScale, _distance.Confirmed), Rules.ScaleRange);
	}

	/// <summary>
	/// Draws a movement ghost at the specified location and rotation.
	/// </summary>
	void ITransformableSimObject.DrawGhost(Vector2 worldCenter, Direction worldRot, float worldScale, Color color)
	{
		_renderer.DrawGhost(worldCenter, worldRot, worldScale, color);
	}

	/// <summary>
	/// Shows a window that allows the player to further configure this object.
	/// </summary>
	void IConfigurableSimObject.ShowConfigWindow()
	{
		if (_configWindow != null)
		{
			Game.Gui.FloatingWindows.Children.RaiseToFront(_configWindow);
			return;
		}
		PlanetDoodadConfigWindow w = new PlanetDoodadConfigWindow(Game, this);
		Game.Gui.FloatingWindows.AddChild(w);
		w.ScreenRect = Rect.CenteredOn(Game.Gui.FloatingWindows.ScreenRect.Center, w.ScreenRect.Size);
		w.SelfActive = true;
		w.SelfDeactivated += delegate
		{
			_configWindow = null;
		};
		w.SelfRenderingDeactivated += delegate
		{
			w.Unparent();
		};
		_configWindow = w;
	}

	/// <summary>
	/// Returns the scale for a planet of this type.
	/// </summary>
	public static float GetScaleFactor(SceneCamera cam, float distance)
	{
		if (cam == null)
		{
			throw new ArgumentNullException("cam");
		}
		float camHeight = cam.Node.WorldUniformScale;
		float planeSize = camHeight + distance;
		return camHeight / planeSize;
	}

	/// <summary>
	/// Returns the parallax amount for a planet of this type.
	/// </summary>
	public static float GetParallax(SceneCamera cam, float distance)
	{
		if (cam == null)
		{
			throw new ArgumentNullException("cam");
		}
		float camHeight = cam.Node.WorldUniformScale;
		return 1f - camHeight / (camHeight + distance);
	}

	/// <summary>
	/// Returns the "origin" location of a planet doodad given the specified camera and visual location.
	/// </summary>
	public static Vector2 GetOriginLocationFromVisual(SceneCamera cam, Vector2 visualLoc, float distance)
	{
		if (cam == null)
		{
			throw new ArgumentNullException("cam");
		}
		float parallax = GetParallax(cam, distance);
		return (parallax * cam.Node.WorldLocation - visualLoc) / (parallax - 1f);
	}

	/// <summary>
	/// Returns the visual location of a planet doodad given the specified camera and "origin" location.
	/// </summary>
	public static Vector2 GetVisualLocationFromOrigin(SceneCamera cam, Vector2 originLoc, float distance)
	{
		if (cam == null)
		{
			throw new ArgumentNullException("cam");
		}
		float parallax = GetParallax(cam, distance);
		return originLoc * (0f - parallax) + originLoc + parallax * cam.Node.WorldLocation;
	}

	/// <summary>
	/// Returns the "origin" scale of a planet doodad given the specified camera and visual scale.
	/// </summary>
	public static float GetOriginScaleFromVisual(SceneCamera cam, float visualScale, float distance)
	{
		if (cam == null)
		{
			throw new ArgumentNullException("cam");
		}
		return visualScale / GetScaleFactor(cam, distance);
	}

	/// <summary>
	/// Returns the visual scale of a planet doodad given the specified camera and "origin" scale.
	/// </summary>
	public static float GetVisualScaleFromOrigin(SceneCamera cam, float originScale, float distance)
	{
		if (cam == null)
		{
			throw new ArgumentNullException("cam");
		}
		return originScale * GetScaleFactor(cam, distance);
	}

	/// <summary>
	/// Returns the lighting normal for the planet.
	/// </summary>
	private Vector3 GetLightNormal()
	{
		Vector3 ourLoc = new Vector3(in _originLoc, _distance.Confirmed);
		return Sim.Rendering.GetLightNormal(ourLoc, useStandardLightHeight: false);
	}
}
