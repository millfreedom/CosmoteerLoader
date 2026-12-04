using Halfling.Input;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the hotkey for a Button.
/// </summary>
public sealed class ButtonHotkeyModifier : BaseQuickWidgetModifier<Button, IInputButton, ButtonHotkeyModifier>
{
	public ButtonHotkeyModifier(IInputButton value)
		: base(value)
	{
	}

	protected override void Modify(Button widget, IInputButton value)
	{
		widget.Hotkey = value;
	}
}
