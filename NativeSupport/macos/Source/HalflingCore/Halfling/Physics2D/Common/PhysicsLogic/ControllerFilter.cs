namespace Halfling.Physics2D.Common.PhysicsLogic;

public struct ControllerFilter(ControllerCategory controllerCategory)
{
	public ControllerCategory ControllerCategories = controllerCategory;

	/// <summary>
	/// Ignores the controller. The controller has no effect on this body.
	/// </summary>
	public void IgnoreController(ControllerCategory category)
	{
		ControllerCategories &= ~category;
	}

	/// <summary>
	/// Restore the controller. The controller affects this body.
	/// </summary>
	/// <param name="category">The logic type.</param>
	public void RestoreController(ControllerCategory category)
	{
		ControllerCategories |= category;
	}

	/// <summary>
	/// Determines whether this body ignores the specified controller.
	/// </summary>
	/// <param name="category">The logic type.</param>
	/// <returns>
	/// 	<c>true</c> if the body has the specified flag; otherwise, <c>false</c>.
	/// </returns>
	public bool IsControllerIgnored(ControllerCategory category)
	{
		return (ControllerCategories & category) != category;
	}
}
