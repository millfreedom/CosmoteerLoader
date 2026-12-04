namespace Halfling.Graphics;

/// <summary>
/// Exposes a method that allows an object to be drawn using a specific GraphicsManager.
/// </summary>
public interface IRenderable
{
	/// <summary>
	/// Draws this object to the specified GraphicsManager.
	/// </summary>
	void Draw(GraphicsManager gfx);
}
