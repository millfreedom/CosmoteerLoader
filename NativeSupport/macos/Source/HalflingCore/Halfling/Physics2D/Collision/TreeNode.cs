using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Collision;

/// <summary>
/// A node in the dynamic tree. The client does not interact with this directly.
/// </summary>
internal struct TreeNode<T>
{
	/// <summary>
	/// Enlarged AABB
	/// </summary>
	internal AABB AABB;

	internal Category Categories;

	internal Category CollidesWith;

	internal int Child1;

	internal int Child2;

	internal int Height;

	internal int ParentOrNext;

	internal T UserData;

	internal bool IsLeaf()
	{
		return Child1 == -1;
	}
}
