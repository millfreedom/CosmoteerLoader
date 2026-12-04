using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// Renders the background shroud over the scene.
/// </summary>
internal class ShroudRenderer : SimComponent
{
	/// <summary>
	/// Gets the rules for the game backgrounds.
	/// </summary>
	public BackgroundRules Rules => GameApp.Rules.Game.Backgrounds;

	/// <summary>
	/// Creates a new shroud renderer component.
	/// </summary>
	public ShroudRenderer(SimRoot sim)
		: base(sim)
	{
		RenderBucket = 5030;
		sim.Components.Add(this);
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		using (App.Graphics.PushTransform(Matrix.Scaling(1f, -1f)))
		{
			App.Graphics.SetToMaterial(Rules.ShroudMaterial);
			App.Graphics.Texture = Sim.Rendering.CapturedBackground;
			App.Graphics.Draw<Quad>(new Quad(new Rect(-1f, -1f, 2f, 2f)));
		}
	}
}
