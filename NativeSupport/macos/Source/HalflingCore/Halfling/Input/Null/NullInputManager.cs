using System;
using Halfling.Geometry;

namespace Halfling.Input.Null;

/// <summary>
/// Implementation of InputManager whose buttons are never pressed and axises are always 0.
/// </summary>
public class NullInputManager : InputManager
{
	/// <summary>
	/// Implementation of InputButton whose state is never 'down'.
	/// </summary>
	private class NullInputButton : InputButton
	{
		private readonly InputManager _im;

		private readonly InputButtonID _id;

		/// <summary>
		/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
		/// </summary>
		public override bool IsDown
		{
			get
			{
				bool ret = false;
				_im.InputFilter?.FilterIsDown(_id, this, ref ret);
				return ret;
			}
		}

		/// <summary>
		/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
		/// </summary>
		public override bool WasDown
		{
			get
			{
				bool ret = false;
				_im.InputFilter?.FilterWasDown(_id, this, ref ret);
				return ret;
			}
		}

		/// <summary>
		/// Creates a new NullInputButton.
		/// </summary>
		public NullInputButton(InputManager im, InputButtonID id)
		{
			if (im == null)
			{
				throw new ArgumentNullException("im");
			}
			_im = im;
			_id = id;
		}

		/// <summary>
		/// Returns the InputManager for this InputButton.
		/// </summary>
		protected override InputManager GetInputManager()
		{
			return _im;
		}
	}

	/// <summary>
	/// Implementation of InputAxis whose value is always 0.
	/// </summary>
	private class NullInputAxis : InputAxis
	{
		private readonly InputManager _im;

		private readonly InputAxisID _id;

		/// <summary>
		/// Gets the value of this axis as of the latest call to InputManager.Poll().
		/// </summary>
		public override float Value
		{
			get
			{
				float ret = 0f;
				_im.InputFilter?.FilterValue(_id, this, ref ret);
				return ret;
			}
		}

		/// <summary>
		/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
		/// </summary>
		public override float PrevValue
		{
			get
			{
				float ret = 0f;
				_im.InputFilter?.FilterPrevValue(_id, this, ref ret);
				return ret;
			}
		}

		/// <summary>
		/// Creates a new NullInputAxis.
		/// </summary>
		public NullInputAxis(InputManager im, InputAxisID id)
		{
			_im = im ?? throw new ArgumentNullException("im");
			_id = id;
		}

		/// <summary>
		/// Returns the InputManager for this InputAxis.
		/// </summary>
		protected override InputManager GetInputManager()
		{
			return _im;
		}
	}

	/// <summary>
	/// Implementation of InputIntAxis whose value is always 0.
	/// </summary>
	private class NullInputIntAxis : InputIntAxis
	{
		private readonly InputManager _im;

		private readonly InputIntAxisID _id;

		/// <summary>
		/// Gets the value of this axis as of the latest call to InputManager.Poll().
		/// </summary>
		public override int Value
		{
			get
			{
				int ret = 0;
				_im.InputFilter?.FilterValue(_id, this, ref ret);
				return ret;
			}
		}

		/// <summary>
		/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
		/// </summary>
		public override int PrevValue
		{
			get
			{
				int ret = 0;
				_im.InputFilter?.FilterPrevValue(_id, this, ref ret);
				return ret;
			}
		}

		/// <summary>
		/// Creates a new NullInputAxis.
		/// </summary>
		public NullInputIntAxis(InputManager im, InputIntAxisID id)
		{
			_im = im ?? throw new ArgumentNullException("im");
			_id = id;
		}

		/// <summary>
		/// Returns the InputManager for this InputIntAxis.
		/// </summary>
		protected override InputManager GetInputManager()
		{
			return _im;
		}
	}

	/// <summary>
	/// Null implementation of Mouse.
	/// </summary>
	private class NullMouse : Mouse
	{
		/// <summary>
		/// Creates a new NullMouse for the specified InputManager.
		/// </summary>
		public NullMouse(InputManager im)
			: base(im)
		{
		}

		/// <summary>
		/// Sets the location of the mouse cursor relative to the upper-left corner of the window.
		/// The value of the Mouse.Location axis will not be updated to reflect the specified value until InputManager.Poll() is called.
		/// </summary>
		public override void SetLocation(IntVector2 loc)
		{
		}

		/// <summary>
		/// Traps the mouse cursor so that it cannot leave the Window.
		/// </summary>
		public override void Trap()
		{
		}

		/// <summary>
		/// Traps the mouse cursor so that it cannot leave the specified area.
		/// </summary>
		public override void Trap(IntRect area)
		{
		}

		/// <summary>
		/// Untraps the mouse cursor so that it can move anywhere on the screen.
		/// </summary>
		public override void Untrap()
		{
		}
	}

	/// <summary>
	/// Null implementation of Keyboard.
	/// </summary>
	private class NullKeyboard : Keyboard
	{
		/// <summary>
		/// Gets the number of typed characters currently in the queue.
		/// </summary>
		public override int TypedCharacterCount => 0;

		/// <summary>
		/// Gets whether the user is currently composing text using the OS input method editor.
		/// </summary>
		public override bool IsImeComposingText => false;

		/// <summary>
		/// Invoked when the player types a character into the application.
		/// </summary>
		public override event EventHandler<TypedChar> CharTyped
		{
			add
			{
			}
			remove
			{
			}
		}

		/// <summary>
		/// Creates a new NullKeyboard for the specified InputManager.
		/// </summary>
		public NullKeyboard(InputManager im)
			: base(im)
		{
		}

		/// <summary>
		/// Returns the next character typed by the user and removes it from the queue.
		/// </summary>
		public override TypedChar DequeueTypedChar()
		{
			throw new InvalidOperationException("Type character queue is empty.");
		}

		/// <summary>
		/// Returns the next character typed by the user but does not remove it from the queue.
		/// </summary>
		public override TypedChar PeekTypedChar()
		{
			throw new InvalidOperationException("Type character queue is empty.");
		}

		/// <summary>
		/// Returns the key that matches the ViPlatformCmdCtrl key.
		/// </summary>
		public override ViKey GetPlatformCmdCtrlKey()
		{
			return ViKey.Control;
		}

		/// <summary>
		/// Returns the name of the specified virtual key as provided by the OS for the current keyboard layout,
		/// or null if no name is available.
		/// </summary>
		public override string? GetKeyLabel(ViKey key)
		{
			return null;
		}

		/// <summary>
		/// Returns the name of the specified hardware key as provided by the OS for the current keyboard layout,
		/// or null if no name is available.
		/// </summary>
		public override string? GetKeyLabel(HwKey key)
		{
			return null;
		}

		/// <summary>
		/// Enables the OS input method editor.
		/// </summary>
		/// <param name="textBoxRect">The screen-relative rectangle of the box into which the user is typing input.</param>
		public override void EnableIME(IntRect textBoxRect)
		{
		}

		/// <summary>
		/// Disables the OS input method editor.
		/// </summary>
		public override void DisableIME()
		{
		}
	}

	/// <summary>
	/// The input buttons and axises associated with the player's mouse and cursor.
	/// </summary>
	public override Mouse Mouse { get; }

	/// <summary>
	/// The input buttons associated with the player's keyboard.
	/// </summary>
	public override Keyboard Keyboard { get; }

	/// <summary>
	/// Gets or sets the IInputFilter object, if any, used to modify the states of inputs as they are retrieved.
	/// </summary>
	public override IInputFilter? InputFilter { get; set; }

	/// <summary>
	/// Creates a new NullInputManager.
	/// </summary>
	public NullInputManager()
	{
		Mouse = new NullMouse(this);
		Keyboard = new NullKeyboard(this);
	}

	/// <summary>
	/// Can be called to clear all input states to their defaults.
	/// This will take effect after the next Poll().
	/// </summary>
	public override void ClearAllInputs()
	{
	}

	/// <summary>
	/// Overrides the value of the specified input button so that it always matches the specified IInputButton.
	/// </summary>
	public override void OverrideButton(InputButtonID id, IInputButton overrideWith)
	{
	}

	/// <summary>
	/// Overrides the value of the specified input axis so that it always matches the specified IInputAxis.
	/// </summary>
	public override void OverrideAxis(InputAxisID id, IInputAxis<float> overrideWith)
	{
	}

	/// <summary>
	/// Overrides the value of the specified input axis so that it always matches the specified IInputAxis.
	/// </summary>
	public override void OverrideIntAxis(InputIntAxisID id, IInputAxis<int> overrideWith)
	{
	}

	public override void SetAxisValue(InputAxisID id, float value)
	{
	}

	public override void SetIntAxisValue(InputIntAxisID id, int value)
	{
	}

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public override string GetDebugText()
	{
		return GetType().Name;
	}

	/// <summary>
	/// Will be called when the state of all the inputs should be updated to match the state from the hardware.
	/// </summary>
	protected override void UpdateState()
	{
	}

	/// <summary>
	/// Creates the InputButton that corresponds with the specified RawButton identifier.
	/// </summary>
	protected override InputButton CreateButton(InputButtonID btn)
	{
		return new NullInputButton(this, btn);
	}

	/// <summary>
	/// Creates the InputAxis that corresponds with the specified RawFloatAxis identifier.
	/// </summary>
	protected override InputAxis CreateFloatAxis(InputAxisID axis)
	{
		return new NullInputAxis(this, axis);
	}

	/// <summary>
	/// Creates the InputIntAxis that corresponds with the specified RawIntAxis identifier.
	/// </summary>
	protected override InputIntAxis CreateIntAxis(InputIntAxisID axis)
	{
		return new NullInputIntAxis(this, axis);
	}
}
