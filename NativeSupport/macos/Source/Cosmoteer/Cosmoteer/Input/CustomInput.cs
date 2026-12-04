using System;
using System.Collections.Generic;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Input;

namespace Cosmoteer.Input;

/// <summary>
/// An InputButton with primary and secondary inputs that can be configured by the player.
/// </summary>
internal class CustomInput : InputButton
{
	private IInputButton? _primary;

	private IInputButton? _secondary;

	/// <summary>
	/// Gets the context of this input for the purposes of determining conflicts.
	/// </summary>
	public InputContext Context { get; }

	/// <summary>
	/// Gets or sets the primary input.
	/// </summary>
	public CustomInputInfo? Primary
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_primary = CreateInputButton(field);
			}
		}
	}

	/// <summary>
	/// Gets or sets the secondary input.
	/// </summary>
	public CustomInputInfo? Secondary
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_secondary = CreateInputButton(field);
			}
		}
	}

	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	public override bool IsDown
	{
		get
		{
			IInputButton? primary = _primary;
			if (primary == null || !primary.IsDown)
			{
				IInputButton? secondary = _secondary;
				if (secondary == null || !secondary.IsDown)
				{
					return false;
				}
			}
			return Condition?.IsDown ?? true;
		}
	}

	/// <summary>
	/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override bool WasDown
	{
		get
		{
			IInputButton? primary = _primary;
			if (primary == null || !primary.WasDown)
			{
				IInputButton? secondary = _secondary;
				if (secondary == null || !secondary.WasDown)
				{
					return false;
				}
			}
			return Condition?.WasDown ?? true;
		}
	}

	/// <summary>
	/// Gets whether this button was pressed between the 2nd-latest and latest calls to InputManager.Poll().
	/// </summary>
	public override bool WasPressed
	{
		get
		{
			IInputButton? primary = _primary;
			if (primary == null || !primary.WasPressed)
			{
				IInputButton? secondary = _secondary;
				if (secondary == null || !secondary.WasPressed)
				{
					return false;
				}
			}
			return Condition?.IsDown ?? true;
		}
	}

	/// <summary>
	/// Gets whether this button was released between the 2nd-latest and latest calls to InputManager.Poll().
	/// </summary>
	public override bool WasReleased
	{
		get
		{
			IInputButton? primary = _primary;
			if (primary == null || !primary.WasReleased)
			{
				IInputButton? secondary = _secondary;
				if (secondary == null || !secondary.WasReleased)
				{
					return false;
				}
			}
			return Condition?.WasDown ?? true;
		}
	}

	/// <summary>
	/// Gets the default primary input for this CustomInput.
	/// </summary>
	public CustomInputInfo? DefaultPrimary { get; }

	/// <summary>
	/// Gets the default secondary input for this CustomInput.
	/// </summary>
	public CustomInputInfo? DefaultSecondary { get; }

	/// <summary>
	/// Gets or sets the IInputButton that *must* be down in order for this CustomInput to be down.
	/// </summary>
	public IInputButton? Condition { get; set; }

	/// <summary>
	/// Gets whether the primary input is currently set to the default value.
	/// </summary>
	public bool PrimaryIsDefault => object.Equals(Primary, DefaultPrimary);

	/// <summary>
	/// Gets whether the secondary input is currently set to the default value.
	/// </summary>
	public bool SecondaryIsDefault => object.Equals(Secondary, DefaultSecondary);

	/// <summary>
	/// Gets or sets whether exclusive modifier keys are being used.
	/// </summary>
	public bool ExclusiveModifiers { get; }

	/// <summary>
	/// Gets or sets a delegate that determines whether this CustomInput should possibly conflict with the specified CustomInput.
	/// </summary>
	public Predicate<CustomInput>? DontConflictWith { get; set; }

	/// <summary>
	/// Gets or sets whether this should conflict only with other inputs that are active while the cursor is interacting with the UI (true), simulation (false), or either (null).
	/// </summary>
	public bool? UICursorContext { get; set; }

	/// <summary>
	/// Gets or sets whether conflicts between this input and another input, where both do not use exclusive modifiers, should be ignored.
	/// </summary>
	public bool IgnoreNonExclusiveConflicts { get; set; }

	/// <summary>
	/// Gets if the custom input has none for its keys.
	/// </summary>
	public bool IsBounded
	{
		get
		{
			if (Primary == null)
			{
				return Secondary != null;
			}
			return true;
		}
	}

	/// <summary>
	/// Creates a new CustomInput that responds when either of the specified primary or secondary inputs are pressed.
	/// </summary>
	public CustomInput(InputContext context, CustomInputInfo? primary, CustomInputInfo? secondary = null, bool exclusiveModifiers = true)
	{
		if (context == null)
		{
			throw new ArgumentNullException("context");
		}
		Context = context;
		ExclusiveModifiers = exclusiveModifiers;
		Primary = (DefaultPrimary = primary);
		Secondary = (DefaultSecondary = secondary);
	}

	/// <summary>
	/// Creates a new CustomInput that responds when all of the specified keys are pressed.
	/// </summary>
	public CustomInput(InputContext context, ViKey[] keys, bool exclusiveModifiers = true)
		: this(context, new CustomInputInfo(keys), null, exclusiveModifiers)
	{
	}

	/// <summary>
	/// Creates a new CustomInput that responds when all of the specified keys are pressed.
	/// </summary>
	public CustomInput(InputContext context, params ViKey[]? keys)
		: this(context, (keys != null) ? new CustomInputInfo(keys) : null)
	{
	}

	/// <summary>
	/// Creates a new CustomInput that responds when the specified key is pressed.
	/// </summary>
	public CustomInput(InputContext context, ViKey key, bool exclusiveModifiers = true)
		: this(context, new CustomInputInfo(key), null, exclusiveModifiers)
	{
	}

	/// <summary>
	/// Creates a new CustomInput that responds when the specified mouse button is pressed.
	/// </summary>
	public CustomInput(InputContext context, MouseButton mouseButton, bool exclusiveModifiers = true)
		: this(context, new CustomInputInfo(mouseButton), null, exclusiveModifiers)
	{
	}

	/// <summary>
	/// Creates a new CustomInput that responds when the specified key and mouse button are pressed.
	/// </summary>
	public CustomInput(InputContext context, ViKey key, MouseButton mouseButton, bool exclusiveModifiers = true)
		: this(context, new CustomInputInfo(key, mouseButton), null, exclusiveModifiers)
	{
	}

	/// <summary>
	/// Returns the string representation of this CustomInput.
	/// </summary>
	public override string ToString()
	{
		return Primary?.ToString() ?? Secondary?.ToString() ?? Strings.GetText("Inputs/None");
	}

	/// <summary>
	/// Creates a new IInputButton from the specified CustomInputInfo.
	/// </summary>
	private IInputButton? CreateInputButton(CustomInputInfo? info)
	{
		if (info == null)
		{
			return null;
		}
		List<IInputButton> inputBtns = new List<IInputButton>();
		if (info.Keys != null && info.Keys.Length != 0)
		{
			inputBtns.Add(App.Keyboard.CreateHotkey(info.Keys, ExclusiveModifiers));
		}
		else if (ExclusiveModifiers)
		{
			inputBtns.Add(App.Keyboard.CreateHotkey(new ViKey[0], true));
		}
		if (info.MouseButtons != null)
		{
			MouseButton[] mouseButtons = info.MouseButtons;
			foreach (MouseButton mb in mouseButtons)
			{
				inputBtns.Add(App.Mouse[mb]);
			}
		}
		if (inputBtns.Count == 1)
		{
			return inputBtns[0];
		}
		return new MultiInputButton(App.Input, ButtonCombineMode.All, inputBtns.ToArray());
	}

	/// <summary>
	/// Returns the InputManager for this InputButton.
	/// </summary>
	protected override InputManager GetInputManager()
	{
		return App.Input;
	}
}
