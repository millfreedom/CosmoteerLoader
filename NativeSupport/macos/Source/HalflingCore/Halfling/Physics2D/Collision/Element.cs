namespace Halfling.Physics2D.Collision;

public class Element<T>
{
	public QuadTree<T> Parent;

	public AABB Span;

	public T Value;

	public Element(AABB span)
	{
		Span = span;
		Value = default;
		Parent = null;
	}
}
