using System;
using System.Collections.Generic;
using Halfling.Async;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Input;
using Halfling.Logging;

namespace Halfling.Developer;

/// <summary>
/// A simple console window that displays output and allows Python script commands to be executed.
/// </summary>
public class ScriptConsole : ScrollBox
{
	private readonly Action<string> _onSubmit;

	private readonly TextEditField _scriptEntryField;

	private readonly Button _submitBtn;

	private readonly LinkedList<string> _commandHistory = new LinkedList<string>();

	private LinkedListNode<string>? _curCommand;

	/// <summary>
	/// Gets or sets the maximum number of commands that will be kept in the command history.
	/// </summary>
	public int MaxCommandHistory
	{
		get;
		set
		{
			if (value <= 0)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
			ExpireCommandHistory();
		}
	} = 100;

	/// <summary>
	/// Initializes a new ScriptConsole using the specified data source for its log.
	/// </summary>
	/// <param name="logDataSource">The data source for the log entries to display.</param>
	/// <param name="onSubmit">The callback to call when the user submits a command.</param>
	public ScriptConsole(IDataSource<LogEntry> logDataSource, Action<string> onSubmit)
	{
		if (logDataSource == null)
		{
			throw new ArgumentNullException("logDataSource");
		}
		if (onSubmit == null)
		{
			throw new ArgumentNullException("onSubmit");
		}
		_onSubmit = onSubmit;
		NineSlice.CenterSprite.VertexColor = new Color(0f, 0f, 0f, 0.8f);
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(2f);
		ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		HorizontalScrollBar.SelfActive = false;
		Children.ChildAdded += delegate
		{
			KeepScrolledToEnd();
		};
		LocalRectSizeChanged += delegate
		{
			KeepScrolledToEnd();
		};
		Activated += delegate
		{
			KeepScrolledToEnd();
		};
		Children.BindToData(logDataSource, CreateLabelForLogEntry);
		LayoutBox scriptEntryBox = new LayoutBox();
		scriptEntryBox.Height = 24f;
		scriptEntryBox.DockMode = DockMode.Bottom;
		scriptEntryBox.NineSlice.Flags = NineSliceFlags.None;
		DockedChildren.Insert(0, scriptEntryBox);
		_scriptEntryField = new TextEditField(TextEditField.Style.SingleLine);
		_scriptEntryField.AnchorRect = AnchorPresets.Fill;
		scriptEntryBox.AddChild(_scriptEntryField);
		_submitBtn = new Button();
		_submitBtn.Text = "Submit";
		_submitBtn.DockMode = DockMode.Right;
		_submitBtn.Width = 80f;
		scriptEntryBox.DockedChildren.Add(_submitBtn);
		_submitBtn.Clicked += OnSubmit;
		ContextMenu historyMenu = new ContextMenu();
		QuickWidgetManager historyQWM = new QuickWidgetManager(OnHistoryGui, historyMenu);
		historyMenu.Components.Add(historyQWM);
		Button historyBtn = new Button();
		historyBtn.Text = "↓";
		historyBtn.Width = 20f;
		historyBtn.DockMode = DockMode.Left;
		scriptEntryBox.DockedChildren.Add(historyBtn);
		historyBtn.Clicked += delegate
		{
			historyMenu.ShowNear(Root, historyBtn.ScreenRect);
		};
		AfterFrameInput += HandleInput;
		Activated += OnActivated;
	}

	/// <summary>
	/// Clears the history of commands.
	/// </summary>
	public void ClearCommandHistory()
	{
		_commandHistory.Clear();
		_curCommand = null;
	}

	/// <summary>
	/// Called when this ScriptConsole is activated.
	/// </summary>
	private void OnActivated(object? sender, EventArgs e)
	{
		_scriptEntryField.FocusController.RequestFocus();
	}

	/// <summary>
	/// Called to handle special input for the script console.
	/// </summary>
	private void HandleInput(object? sender, EventArgs e)
	{
		if (!IsActive)
		{
			return;
		}
		_submitBtn.SelfInputActive = _scriptEntryField.Text.Length > 0;
		if (!_scriptEntryField.FocusController.IsFocused)
		{
			return;
		}
		if (App.Keyboard.HotkeyPressed(Key.ViEnter))
		{
			OnSubmit(null, EventArgs.Empty);
		}
		if (App.Keyboard.HotkeyPressed(Key.ViUpArrow))
		{
			LinkedListNode<string> prevCommand = ((_curCommand != null) ? _curCommand.Previous : _commandHistory.Last);
			if (prevCommand != null)
			{
				_curCommand = prevCommand;
				_scriptEntryField.Text = _curCommand.Value;
				_scriptEntryField.TextSelection.PutCaretAtEndOfText();
			}
		}
		else if (App.Keyboard.HotkeyPressed(Key.ViDownArrow))
		{
			LinkedListNode<string> nextCommand = _curCommand?.Next;
			_curCommand = nextCommand;
			_scriptEntryField.Text = _curCommand?.Value ?? "";
			_scriptEntryField.TextSelection.PutCaretAtEndOfText();
		}
	}

	/// <summary>
	/// Called when the history menu is shown to generate its GUI.
	/// </summary>
	private void OnHistoryGui(QuickGui gui)
	{
		if (_commandHistory.Count > 0)
		{
			for (LinkedListNode<string> node = _commandHistory.Last; node != null; node = node.Previous)
			{
				if (gui.MenuItem(node.Value))
				{
					_scriptEntryField.Text = node.Value;
					_curCommand = node;
					_scriptEntryField.FocusController.RequestFocus();
					_scriptEntryField.TextSelection.PutCaretAtEndOfText();
				}
			}
		}
		else
		{
			gui.Label("No command history.", QuickWidgetModifiers.AutoWidth);
		}
	}

	/// <summary>
	/// Called when the text in the script entry field should be submitted to the scripting shell.
	/// </summary>
	private void OnSubmit(object? sender, EventArgs e)
	{
		string command = _scriptEntryField.Text;
		if (command.Length > 0)
		{
			if (command != _commandHistory.Last?.Value)
			{
				_commandHistory.AddLast(command);
				ExpireCommandHistory();
			}
			_curCommand = null;
			_onSubmit(command);
			_scriptEntryField.Text = "";
		}
	}

	/// <summary>
	/// Removes the memory of the oldest commands until there are no more than MaxCommandHistory commands.
	/// </summary>
	private void ExpireCommandHistory()
	{
		while (_commandHistory.Count > MaxCommandHistory)
		{
			if (_curCommand == _commandHistory.First)
			{
				_curCommand = null;
			}
			_commandHistory.RemoveFirst();
		}
	}

	/// <summary>
	/// Creates a Label widget for the specified log entry.
	/// </summary>
	private static Widget CreateLabelForLogEntry(LogEntry logEntry)
	{
		Label lbl = new Label();
		lbl.Text = logEntry.Text.TrimEnd();
		lbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		lbl.TextRenderer.HAlignment = HAlignment.Left;
		lbl.TextRenderer.VAlignment = VAlignment.Top;
		lbl.TextRenderer.Color = GetLogLabelColor(logEntry.LogType);
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		return lbl;
	}

	/// <summary>
	/// Returns the label color for the specified log type.
	/// </summary>
	private static Color GetLogLabelColor(LogTypes logType)
	{
		switch (logType)
		{
		case LogTypes.ScriptInput:
			return Color.Gray;
		case LogTypes.ScriptOutput:
			return Color.Green;
		case LogTypes.Error:
		case LogTypes.ScriptOutputError:
			return Color.Red;
		default:
			return Color.White;
		}
	}

	/// <summary>
	/// Scrolls the specified scroll box to the end once its scroll bars are refreshed if it is already scrolled to the end.
	/// </summary>
	private async void KeepScrolledToEnd()
	{
		if (IsActive && VerticalScrollBar.Value >= VerticalScrollBar.MaxValue)
		{
			await Until.Event((EventHandler<EventArgs> eh) =>
			{
				ScrollBarController.ScrollBarsRefreshed += eh;
			}, (EventHandler<EventArgs> eh) =>
			{
				ScrollBarController.ScrollBarsRefreshed -= eh;
			});
			VerticalScrollBar.Value = VerticalScrollBar.MaxValue;
		}
	}
}
