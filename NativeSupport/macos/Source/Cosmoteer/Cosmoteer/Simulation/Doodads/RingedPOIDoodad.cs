using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// A subclass of POIDoodad that also displays a ring around the relevant area.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RingedPOI")]
internal class RingedPOIDoodad : POIDoodad, ITransformableSimObject, ISelectableSimObject
{
	/// <summary>
	/// Renders the ring.
	/// </summary>
	public class RingRenderer : SceneComponent, IMinimapDoodad, IDisposable
	{
		private readonly RingedPOIDoodadRules _rules;

		private readonly CircleRenderer _cr;

		private readonly CircleRenderer _minimapCR;

		private float _mouseHoverT;

		private float _discoveredT;

		/// <summary>
		/// Gets the SimRoot that contains this ring.
		/// </summary>
		private SimRoot? Sim => (SimRoot)RootNode;

		/// <summary>
		/// Gets the inner circle of the ring
		/// </summary>
		public Circle InnerCircle => new Circle(Node.WorldLocation, Node.WorldUniformScale - GetThickness(Sim.Camera.WorldUniformScale) / 2f);

		/// <summary>
		/// Gets the outer circle of the ring
		/// </summary>
		public Circle OuterCircle => new Circle(Node.WorldLocation, Node.WorldUniformScale + GetThickness(Sim.Camera.WorldUniformScale) / 2f);

		/// <summary>
		/// Creates a RingRenderer.
		/// </summary>
		public RingRenderer(RingedPOIDoodad? poi, RingedPOIDoodadRules rules, POIDoodadRules.Parameters? parameters)
		{
			RingRenderer ringRenderer = this;
			if (rules == null)
			{
				throw new ArgumentNullException("rules");
			}
			_rules = rules;
			POIDoodadRules.Parameters? parameters2 = parameters;
			RenderBucket = ((parameters2 != null && parameters2.ShowOnlyInFog) ? (-1005) : (-1030));
			RenderLayer = 4;
			RenderingEnabled = !(poi?.IsUndiscovered ?? (parameters?.Undiscovered == true));
			_cr = new CircleRenderer(rules.RingCircle);
			_minimapCR = new CircleRenderer(rules.RingCircle);
			if (parameters != null)
			{
				WeakEventHandler.Subscribe<POIDoodadRules.Parameters, EventArgs>(parameters, "ShowOnlyInFogChanged", delegate
				{
					ringRenderer.RenderBucket = (parameters.ShowOnlyInFog ? (-1005) : (-1030));
				});
			}
			if (poi == null)
			{
				return;
			}
			poi.Discovered += delegate
			{
				ringRenderer.RenderingEnabled = true;
				ringRenderer._discoveredT = 0f;
				if (ringRenderer._rules.MinimapThickness > 0f)
				{
					ringRenderer.Sim.Doodads.AddMinimapDoodad(ringRenderer);
				}
			};
			poi.Undiscovered += delegate
			{
				ringRenderer.RenderingEnabled = false;
				if (ringRenderer._rules.MinimapThickness > 0f)
				{
					ringRenderer.Sim.Doodads.RemoveMinimapDoodad(ringRenderer);
				}
			};
		}

		/// <summary>
		/// Releases any unmanaged resources allocated by this ring renderer.
		/// </summary>
		public void Dispose()
		{
			_cr.Dispose();
			_minimapCR.Dispose();
		}

		/// <summary>
		/// Draws the ring at the specified location and scale.
		/// </summary>
		public void Draw(Vector2 loc, float radius, float camScale, Color colorScale, float thicknessFactor = 1f, bool isMinimap = false)
		{
			POIDoodad doodad = (POIDoodad)Node;
			bool isHovered = doodad?.IndicatorSource != null && (Sim.Game.Gui.GetIndicatorFor(doodad.IndicatorSource)?.IsMouseOver ?? false);
			float mouseHoverTarget = (isHovered ? 1 : 0);
			_mouseHoverT = ((_rules.MouseHoverColorTweenTime > Time.Zero) ? Mathx.MoveToward(_mouseHoverT, mouseHoverTarget, App.Clock.DeltaTime / _rules.MouseHoverColorTweenTime) : mouseHoverTarget);
			colorScale *= Color.Lerp(in Color.White, in _rules.MouseHoverColorFactor, _mouseHoverT);
			_discoveredT = ((_rules.DiscoveredAlphaTweenTime > Time.Zero) ? Mathx.MoveToward(_discoveredT, 1f, App.Clock.DeltaTime / _rules.DiscoveredAlphaTweenTime) : 1f);
			colorScale.A *= _discoveredT;
			colorScale.A *= Mathx.InverseLerp(_rules.FadeOutSizeRange, radius / camScale);
			CircleRenderer cr = (isMinimap ? _minimapCR : _cr);
			cr.Thickness = GetThickness(camScale) * thicknessFactor;
			cr.InnerRadius = radius - cr.Thickness / 2f;
			float? dynamicUPerCircumference = _rules.DynamicUPerCircumference;
			if (dynamicUPerCircumference.HasValue)
			{
				float dupc = dynamicUPerCircumference.GetValueOrDefault();
				float circumference = (float)Math.PI * 2f * radius * dupc / thicknessFactor;
				if (_rules.CameraRelativeThickness)
				{
					circumference /= camScale;
					float circumfFloor = Mathx.Pow2Floor((int)Mathx.Floor(circumference));
					float t = Mathx.Log2(circumference / circumfFloor);
					App.Graphics.SetFloat(ShaderConstantIDs.T, t);
					Rect uvr = _rules.RingCircle.UVRect;
					uvr.Width *= circumfFloor;
					cr.UVRect = uvr;
					cr.Draw(App.Graphics, loc, colorScale);
				}
				else
				{
					Rect uvr2 = _rules.RingCircle.UVRect;
					uvr2.Width *= Mathx.Ceiling(circumference);
					uvr2.X = (0f - uvr2.Width) / 2f;
					cr.UVRect = uvr2;
					cr.Draw(App.Graphics, loc, colorScale);
				}
			}
			else
			{
				cr.Draw(App.Graphics, loc, colorScale);
			}
		}

		/// <summary>
		/// Renders this object into the minimap in world space.
		/// </summary>
		void IMinimapDoodad.DrawOnMinimap(float pixelScale, Color colorScale, RotRect minimapWorldBounds)
		{
			if (minimapWorldBounds.IntersectsWith(OuterCircle))
			{
				Draw(Node.WorldLocation, Node.WorldUniformScale, pixelScale, colorScale, _rules.MinimapThickness / _rules.RingCircle.Thickness, isMinimap: true);
			}
		}

		/// <summary>
		/// Called when this SceneComponent has been activated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentActivated()
		{
			if (_rules.MinimapThickness > 0f && RenderingEnabled)
			{
				Sim.Doodads.AddMinimapDoodad(this);
			}
			Node.WorldTransformChanged += OnWorldTransformChanged;
			SetNeedsReBound();
		}

		/// <summary>
		/// Called when this SceneComponent has been deactivated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentDeactivated()
		{
			if (_rules.MinimapThickness > 0f && RenderingEnabled)
			{
				Sim.Doodads.RemoveMinimapDoodad(this);
			}
			Node.WorldTransformChanged -= OnWorldTransformChanged;
		}

		/// <summary>
		/// Draws this component onto the screen. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
		/// </summary>
		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			Draw(Node.WorldLocation, Node.WorldUniformScale, camera.Node.WorldUniformScale, Color.White);
		}

		/// <summary>
		/// Returns the world-relative bounding rect containing the renderable portions of this component.
		/// Returns null if this component should not be rendered.
		/// </summary>
		protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			return OuterCircle.BoundingRect;
		}

		/// <summary>
		/// Called when the node's world transform has changed.
		/// </summary>
		private void OnWorldTransformChanged(object? sender, EventArgs e)
		{
			SetNeedsReBound();
		}

		/// <summary>
		/// Returns the thickness to use for the ring.
		/// </summary>
		private float GetThickness(float camScale)
		{
			if (!_rules.CameraRelativeThickness)
			{
				return _rules.RingCircle.Thickness;
			}
			return _rules.RingCircle.Thickness * camScale;
		}
	}

	private RingRenderer _ringRenderer;

	/// <summary>
	/// Gets the rules for this doodad.
	/// </summary>
	public new RingedPOIDoodadRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<RingedPOIDoodadRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the world-relative selection rectangle that should be rendered when this object is selected.
	/// </summary>
	RotRect ISelectableSimObject.SelectionRect => _ringRenderer.OuterCircle.BoundingRect;

	/// <summary>
	/// Gets whether this object can be scaled.
	/// </summary>
	bool ITransformableSimObject.CanScale => true;

	/// <summary>
	/// Creates a new RingedPOIDoodad.
	/// </summary>
	public RingedPOIDoodad(RingedPOIDoodadRules rules, Vector2 loc, float scale, POIDoodadRules.Parameters? parameters, ObjectID id = default(ObjectID), ObjectID? autoRemoveWhenLandmarkDiscovered = null, List<ObjectiveTargetShip>? autoRemoveWhenShipsDestroyed = null, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
		: base(rules, loc, parameters, id, autoRemoveWhenLandmarkDiscovered, autoRemoveWhenShipsDestroyed, spawnTags)
	{
		UniformScale = scale;
		CreateComponents();
	}

	/// <summary>
	/// Reads a RingedPOIDoodad from the specified reader.
	/// </summary>
	[GenericConstructor]
	public RingedPOIDoodad(GenericSerialReader reader)
		: base(reader)
	{
		UniformScale = reader.ReadFromPath<float>("Scale");
		CreateComponents();
	}

	/// <summary>
	/// Creates any needed components.
	/// </summary>
	[MemberNotNull("_ringRenderer")]
	private void CreateComponents()
	{
		_ringRenderer = new RingRenderer(this, Rules, Parameters);
		Components.Add(_ringRenderer);
	}

	/// <summary>
	/// Writes this doodad to the specified writer.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		writer.WriteToPath("Scale", UniformScale);
	}

	/// <summary>
	/// Returns whether this object intersects with the specified world-relative RotRect.
	/// </summary>
	bool ISelectableSimObject.IntersectsWith(RotRect rr)
	{
		if (Rules.HudIcon == null || !rr.Contains(Location))
		{
			if (!IsUndiscovered && _ringRenderer.OuterCircle.IntersectsWith(in rr))
			{
				return !_ringRenderer.InnerCircle.Contains(in rr);
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Attempts to set this object's local center, rotation, and scale. Use GetLocalTransform() to convert world coordinates to local coordinates.
	/// </summary>
	/// <returns>Whether the transform was successful.</returns>
	bool ITransformableSimObject.SetLocalTransform(Vector2 localCenter, Direction localRot, float localScale)
	{
		Location = localCenter;
		UniformScale = localScale;
		return true;
	}

	/// <summary>
	/// Draws a movement ghost at the specified location and rotation.
	/// </summary>
	void ITransformableSimObject.DrawGhost(Vector2 worldCenter, Direction worldRot, float worldScale, Color color)
	{
		_ringRenderer.Draw(worldCenter, worldScale, Sim.Camera.WorldUniformScale, color);
		if (Rules.HudIcon != null)
		{
			App.Graphics.SetToMaterial(Rules.HudIcon);
			Rect r = Rect.CenteredOn(in worldCenter, Sim.Viewport.TransformScreenOffsetToWorld(Game.Gui.TransformToPixels(Rules.HudIcon.Size)));
			Color c = Rules.HudIcon.Color * Settings.GetCurrentNeutralColor();
			c.A *= 0.5f;
			App.Graphics.Draw<Quad>(new Quad(r, c, Rules.HudIcon.UVRect));
		}
	}

	/// <summary>
	/// Returns the circle which must intersect with the player's sight to be discovered.
	/// </summary>
	protected override Circle GetDiscoveryArea()
	{
		return new Circle(WorldLocation, WorldUniformScale);
	}
}
