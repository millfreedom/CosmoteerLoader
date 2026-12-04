using System;
using Halfling;
using Halfling.Application;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Gui;

/// <summary>
/// Shows a fake background of the previous screen visuals for use while loading a game.
/// </summary>
internal class FakeLoadingBackground : AppStateEx
{
	private Texture? _background;

	/// <summary>
	/// Creates a FakeLoadingBackground, immediately capturing the current back buffer.
	/// </summary>
	public FakeLoadingBackground()
	{
		using (App.Graphics.BeginDraw())
		{
			RenderTarget rt = App.Graphics.CreateFullViewportRenderTarget();
			App.Graphics.CopyBackBufferTo(rt);
			_background = rt;
		}
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	protected override void Draw(Action drawParent)
	{
		if (_background != null)
		{
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.SetToMaterial(_background);
				Rect r = new Rect(0f, 0f, 1f, 1f);
				App.Graphics.Draw<Quad>(new Quad(r));
				return;
			}
		}
		drawParent();
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PoppedDelayed()
	{
		_background?.Dispose();
		_background = null;
	}
}
