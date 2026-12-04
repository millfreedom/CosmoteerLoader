namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Represents a particular kind of widget modification operation and exposes a method that performs the modification.
/// </summary>
public interface IQuickWidgetModifier
{
	/// <summary>
	/// Modifies the specified widget according to this modifier.
	/// </summary>
	void Modify(object widget);
}
/// <summary>
/// Represents a particular kind of widget modification operation and exposes a method that performs the modification.
/// </summary>
public interface IQuickWidgetModifier<in TWidget> : IQuickWidgetModifier where TWidget : class
{
	/// <summary>
	/// Modifies the specified widget according to this modifier.
	/// </summary>
	void Modify(TWidget widget);
}
