using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using Halfling.Developer.Editing;
using Halfling.Developer.Profiling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Pooling;
using Halfling.Timing;
using Halfling.Windows;
using IronPython.Runtime.Types;
using Microsoft.Scripting.Hosting;

namespace Halfling.Developer;

/// <summary>
/// When added to the Director's developer stack, enables use of developer tools such as the scripting shell, profiler, editors, and debug menus.
/// </summary>
public class DeveloperTools : GuiRoot
{
	private readonly EditorFactory _ef = new EditorFactory
	{
		AllowPopouts = true
	};

	private readonly WindowBox _topWindow;

	private readonly ScriptConsole _console;

	private readonly List<QuickGuiCallback> _debugMenuCallbacks = new List<QuickGuiCallback>();

	private readonly ConcurrentQueue<(Time TimeRemaining, Action Action)> _debugDrawActions = new ConcurrentQueue<(Time, Action)>();

	private readonly StringBuilder _debugPrintText = new StringBuilder();

	private ScriptScope? _pythonScope;

	private TextWriter? _pythonCommandWriter;

	private ProfilerWindow? _profilerWindow;

	private FastParallelProfilerWindow? _fpProfilerWindow;

	/// <summary>
	/// Gets whether the developer tools menu bar and shell are currently being shown.
	/// </summary>
	public bool IsShowing => _topWindow.SelfActive;

	/// <summary>
	/// Gets or sets the input that toggles the developer tools menu bar and shell.
	/// If null, then <c>Ctrl</c>+<c>~</c> will be used.
	/// </summary>
	public IInputButton? ToggleInput { get; set; }

	/// <summary>
	/// Will be invoked when any custom variables for the interactive shell should be registered.
	/// </summary>
	public event Action<DeveloperTools>? OnRegisterShellVariables;

	/// <summary>
	/// Creates the developer tools.
	/// </summary>
	public DeveloperTools()
	{
		AutoClear = false;
		_topWindow = new WindowBox();
		_topWindow.AnchorRect = AnchorPresets.TopStretch;
		_topWindow.Height = ((App.Preferences != null) ? App.Preferences.Get("Developer.ConsoleHeight", 30f) : 30f);
		_topWindow.SelfActive = false;
		_topWindow.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		_topWindow.TitleBox.Height = 24f;
		_topWindow.TitleBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		_topWindow.DragController.SelfActive = false;
		_topWindow.ResizeController.MinSize = new Vector2(0f, 30f);
		_topWindow.TitleLabel.SelfActive = false;
		_topWindow.RaiseController.SelfActive = false;
		_topWindow.TitleBox.NineSlice.CopySettingsFrom(MenuBar.Default.NineSlice);
		AddChild(_topWindow);
		_topWindow.ResizeController.EdgeDragEnded += delegate
		{
			App.Preferences?.Set("Developer.ConsoleHeight", _topWindow.Height);
		};
		QuickWidgetManager qwm = new QuickWidgetManager(OnMenuBarGui, _topWindow.TitleBox);
		_topWindow.TitleBox.Components.Add(qwm);
		_console = new ScriptConsole(Logger.History, ExecuteCommand);
		_console.AnchorRect = AnchorPresets.Fill;
		_console.NineSlice.Flags = NineSliceFlags.Center;
		_topWindow.AddChild(_console);
	}

	/// <summary>
	/// Shows the developer tools menu bar and shell.
	/// </summary>
	public void ShowConsole()
	{
		_topWindow.SelfActive = true;
	}

	/// <summary>
	/// Hides the developer tools menu bar and shell.
	/// </summary>
	public void HideConsole()
	{
		_topWindow.SelfActive = false;
	}

	/// <summary>
	/// Adds a quick-gui callback which can be used to display custom menus or other items in the menu bar.
	/// </summary>
	public void AddDebugMenus(QuickGuiCallback onQuickGui)
	{
		if (onQuickGui == null)
		{
			throw new ArgumentNullException("onQuickGui");
		}
		_debugMenuCallbacks.Add(onQuickGui);
	}

	/// <summary>
	/// Removes a quick-gui callback such that it is no longer used to display custom menus or other items in the menu bar.
	/// </summary>
	public void RemoveDebugMenus(QuickGuiCallback onQuickGui)
	{
		if (onQuickGui == null)
		{
			throw new ArgumentNullException("onQuickGui");
		}
		_debugMenuCallbacks.Remove(onQuickGui);
	}

	/// <summary>
	/// Opens an editor window for the specified object.
	/// </summary>
	public void OpenEditorWindow(object obj)
	{
		QuickWindowBox qwb = _ef.CreateEditorWindow(obj);
		qwb.Location = UIMouseLocation;
		RootWidget.AddChild(qwb);
		qwb.CloseButton.Clicked += delegate
		{
			RootWidget.Children.Remove(qwb);
		};
	}

	/// <summary>
	/// Opens a viewer for the specified texture.
	/// </summary>
	public void ViewTexture(Texture tex)
	{
		if (tex == null)
		{
			throw new ArgumentNullException("tex");
		}
		WindowBox previewWindow = new WindowBox();
		previewWindow.Rect = new Rect(100f, 100f, 200f, 200f);
		WindowBox windowBox = previewWindow;
		AbsolutePath filePath = tex.CreateParams.FilePath;
		windowBox.TitleText = (((object)filePath != null) ? ((string?)filePath) : "Texture") + $" ({tex.ActualSize.X}x{tex.ActualSize.Y})";
		Image img = new Image(tex);
		img.AnchorRect = AnchorPresets.Fill;
		img.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		previewWindow.AddChild(img);
		AddChild(previewWindow);
		previewWindow.CloseButton.Clicked += (object? sender, EventArgs e) =>
		{
			RootWidget.Children.Remove(previewWindow);
		};
	}

	/// <summary>
	/// Shows the profiler window if it is not already shown.
	/// </summary>
	public void ShowProfilerWindow()
	{
		if (_profilerWindow == null)
		{
			_profilerWindow = new ProfilerWindow
			{
				Location = new Vector2(200f, 200f)
			};
			AddChild(_profilerWindow);
			_profilerWindow.CloseButton.Clicked += (object? sender, EventArgs e) =>
			{
				HideProfilerWindow();
			};
		}
	}

	/// <summary>
	/// If the profiler window is being shown, hides it.
	/// </summary>
	public void HideProfilerWindow()
	{
		if (_profilerWindow != null)
		{
			RootWidget.Children.Remove(_profilerWindow);
			_profilerWindow = null;
		}
	}

	/// <summary>
	/// Shows the FastParallel profiler window if it is not already shown.
	/// </summary>
	public void ShowFastParallelProfilerWindow()
	{
		if (_fpProfilerWindow == null)
		{
			_fpProfilerWindow = new FastParallelProfilerWindow
			{
				Location = new Vector2(200f, 200f)
			};
			AddChild(_fpProfilerWindow);
			_fpProfilerWindow.CloseButton.Clicked += (object? sender, EventArgs e) =>
			{
				HideFastParallelProfilerWindow();
			};
		}
	}

	/// <summary>
	/// If the FastParallel profiler window is being shown, hides it.
	/// </summary>
	public void HideFastParallelProfilerWindow()
	{
		if (_fpProfilerWindow != null)
		{
			RootWidget.Children.Remove(_fpProfilerWindow);
			_fpProfilerWindow = null;
		}
	}

	/// <summary>
	/// Executes a Python script command.
	/// </summary>
	public void ExecuteCommand(string command)
	{
		if (command == null)
		{
			throw new ArgumentNullException("command");
		}
		InitializePythonScope();
		_pythonCommandWriter.WriteLine("> " + command);
		try
		{
			_pythonScope.SetVariable("state", App.Director.PeekState());
			App.Scripts.ExecuteString(command, _pythonScope);
		}
		catch (Exception ex)
		{
			Logger.CreateLogInputWriter(LogTypes.ScriptOutputError).WriteLine(ex.Message);
		}
	}

	/// <summary>
	/// Sets the specified script variable to the specified value.
	/// </summary>
	public void SetScriptVariable(string variable, object value)
	{
		InitializePythonScope();
		_pythonScope.SetVariable(variable, value);
	}

	/// <summary>
	/// Queues the specified callback to be called when debug overlays should be rendered.
	/// </summary>
	public void DrawCustomOverlay(Action drawCustomCallback, Time duration = default(Time))
	{
		if (drawCustomCallback == null)
		{
			throw new ArgumentNullException("drawCustomCallback");
		}
		_debugDrawActions.Enqueue((duration, drawCustomCallback));
	}

	/// <summary>
	/// Queues a hollow pixel-space rectangle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawRect(RotRect rect, Color color, Time duration = default(Time))
	{
		DrawRect(rect, color, () => Matrix.ProjectionOrthographic(App.Graphics), duration);
	}

	/// <summary>
	/// Queues a hollow pixel-space rectangle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawRect(RotRect rect, Color color, Matrix objToViewportMatrix, Time duration = default(Time))
	{
		DrawRect(rect, color, () => objToViewportMatrix, duration);
	}

	/// <summary>
	/// Queues a hollow rectangle to be drawn as an overlay over the game, using the specified matrix to transform it into viewport space.
	/// </summary>
	public void DrawRect(RotRect rect, Color color, Func<Matrix> getObjToViewportMatrix, Time duration = default(Time))
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			App.Graphics.Transform = getObjToViewportMatrix();
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Seg>(new Seg(rect.Edge1, color));
			App.Graphics.Draw<Seg>(new Seg(rect.Edge2, color));
			App.Graphics.Draw<Seg>(new Seg(rect.Edge3, color));
			App.Graphics.Draw<Seg>(new Seg(rect.Edge4, color));
		}));
	}

	/// <summary>
	/// Queues a filled pixel-space rectangle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawFilledRect(RotRect rect, Color color, Time duration = default(Time))
	{
		DrawFilledRect(rect, color, () => Matrix.ProjectionOrthographic(App.Graphics), duration);
	}

	/// <summary>
	/// Queues a filled pixel-space rectangle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawFilledRect(RotRect rect, Color color, Matrix objToViewportMatrix, Time duration = default(Time))
	{
		DrawFilledRect(rect, color, () => objToViewportMatrix, duration);
	}

	/// <summary>
	/// Queues a filled rectangle to be drawn as an overlay over the game, using the specified matrix to transform it into viewport space.
	/// </summary>
	public void DrawFilledRect(RotRect rect, Color color, Func<Matrix> getObjToViewportMatrix, Time duration = default(Time))
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			App.Graphics.Transform = getObjToViewportMatrix();
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Quad>(new Quad(rect, color));
		}));
	}

	/// <summary>
	/// Queues a pixel-space line segment to be drawn as an overlay over the game.
	/// </summary>
	public void DrawLine(Segment segment, Color color, Time duration = default(Time))
	{
		DrawLine(segment, color, () => Matrix.ProjectionOrthographic(App.Graphics), duration);
	}

	/// <summary>
	/// Queues a pixel-space line segment to be drawn as an overlay over the game.
	/// </summary>
	public void DrawLine(Segment segment, Color color, Matrix objToViewportMatrix, Time duration = default(Time))
	{
		DrawLine(segment, color, () => objToViewportMatrix, duration);
	}

	/// <summary>
	/// Queues a line segment to be drawn as an overlay over the game, using the specified matrix to transform it into viewport space.
	/// </summary>
	public void DrawLine(Segment segment, Color color, Func<Matrix> getObjToViewportMatrix, Time duration = default(Time))
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			App.Graphics.Transform = getObjToViewportMatrix();
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Seg>(new Seg(segment, color));
		}));
	}

	/// <summary>
	/// Queues a hollow pixel-space circle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawCircle(Circle circle, Color color, Time duration = default(Time), int sides = 32)
	{
		DrawCircle(circle, color, () => Matrix.ProjectionOrthographic(App.Graphics), duration, sides);
	}

	/// <summary>
	/// Queues a hollow pixel-space circle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawCircle(Circle circle, Color color, Matrix objToViewportMatrix, Time duration = default(Time), int sides = 32)
	{
		DrawCircle(circle, color, () => objToViewportMatrix, duration, sides);
	}

	/// <summary>
	/// Queues a hollow circle to be drawn as an overlay over the game, using the specified matrix to transform it into viewport space.
	/// </summary>
	public void DrawCircle(Circle circle, Color color, Func<Matrix> getObjToViewportMatrix, Time duration = default(Time), int sides = 32)
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			App.Graphics.Transform = getObjToViewportMatrix();
			App.Graphics.SetToMaterial(null);
			Angle angle = (float)Angle.ThreeSixty / (float)sides;
			for (int i = 0; i < sides; i++)
			{
				Vector2 point = circle.Center + Vector2.FromAngle((float)i * (float)angle) * circle.Radius;
				Vector2 point2 = circle.Center + Vector2.FromAngle((float)(i + 1) * (float)angle) * circle.Radius;
				App.Graphics.Draw<Seg>(new Seg(new Segment(in point, in point2), color));
			}
		}));
	}

	/// <summary>
	/// Draws a filled pixel-space circle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawFilledCircle(Circle circle, Color color, Time duration = default(Time), int sides = 32)
	{
		DrawFilledCircle(circle, color, () => Matrix.ProjectionOrthographic(App.Graphics), duration, sides);
	}

	/// <summary>
	/// Draws a filled pixel-space circle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawFilledCircle(Circle circle, Color color, Matrix objToViewportMatrix, Time duration = default(Time), int sides = 32)
	{
		DrawFilledCircle(circle, color, () => objToViewportMatrix, duration, sides);
	}

	/// <summary>
	/// Queues a filled circle to be drawn as an overlay over the game, using the specified matrix to transform it into viewport space.
	/// </summary>
	public void DrawFilledCircle(Circle circle, Color color, Func<Matrix> getObjToViewportMatrix, Time duration = default(Time), int sides = 32)
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			App.Graphics.Transform = getObjToViewportMatrix();
			App.Graphics.SetToMaterial(null);
			Angle angle = (float)Angle.ThreeSixty / (float)sides;
			for (int i = 0; i < sides; i++)
			{
				Vector2 p = circle.Center + Vector2.FromAngle((float)i * (float)angle) * circle.Radius;
				Vector2 p2 = circle.Center + Vector2.FromAngle((float)(i + 1) * (float)angle) * circle.Radius;
				App.Graphics.Draw<Tri>(new Tri(circle.Center, p, p2, color));
			}
		}));
	}

	/// <summary>
	/// Queues a hollow pixel-space circle to be drawn as an overlay over the game.
	/// </summary>
	public void DrawSector(Sector sector, Color color, Time duration = default(Time), int sides = 32)
	{
		DrawSector(sector, color, () => Matrix.ProjectionOrthographic(App.Graphics), duration, sides);
	}

	/// <summary>
	/// Queues a Sector (or an arc) to be drawn as an overlay over the game, using the specified matrix to transform it into viewport space.
	/// </summary>
	public void DrawSector(Sector sector, Color color, Func<Matrix> getObjToViewportMatrix, Time duration = default(Time), int sides = 32)
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			App.Graphics.Transform = getObjToViewportMatrix();
			App.Graphics.SetToMaterial(null);
			for (int i = 0; i < sides; i++)
			{
				float radians = sector.Arc.NearEdge + (float)sector.Arc.Width / (float)sides * (float)i;
				float radians2 = sector.Arc.NearEdge + (float)sector.Arc.Width / (float)sides * (float)(i + 1);
				Vector2 vector = sector.Circle.Center + Vector2.FromAngle(radians) * sector.Circle.Radius;
				Vector2 vector2 = sector.Circle.Center + Vector2.FromAngle(radians2) * sector.Circle.Radius;
				App.Graphics.Draw<Tri>(new Tri(sector.Circle.Center, vector, vector2, color));
				App.Graphics.Draw<Seg>(new Seg(vector, vector2, color));
				if (i == 0)
				{
					App.Graphics.Draw<Seg>(new Seg(sector.Circle.Center, vector, color));
				}
				else if (i == sides - 1)
				{
					App.Graphics.Draw<Seg>(new Seg(sector.Circle.Center, vector2, color));
				}
			}
		}));
	}

	/// <summary>
	/// Queues text to be drawn as on overlay over the game at the specified pixel-space location.
	/// </summary>
	public void DrawText(string text, Vector2 loc, Color color, Time duration = default(Time))
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			App.Graphics.Transform = Matrix.ProjectionOrthographic(App.Graphics);
			Font.Default.DrawText(App.Graphics, text, loc, color, new Color(0f, 0f, 0f, 0.5f));
		}));
	}

	/// <summary>
	/// Queues text to be drawn as on overlay over the game at the specified pixel-space location.
	/// </summary>
	public void DrawText(string text, Vector2 loc, Color color, Func<Matrix> getObjToViewportMatrix, Time duration = default(Time))
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			App.Graphics.Transform = Matrix.ProjectionOrthographic(App.Graphics);
			loc = getObjToViewportMatrix().TransformPoint(in loc);
			Font.Default.DrawText(App.Graphics, text, loc, color, new Color(0f, 0f, 0f, 0.5f));
		}));
	}

	/// <summary>
	/// Queues text to be drawn as an overlay over the game, using the specified matrix to transform the specified location into viewport space.
	/// The rendered text will be rendered orthographically.
	/// </summary>
	public void DrawText(string text, Vector2 loc, Color color, Matrix objToViewport, Time duration = default(Time))
	{
		Vector2 pixelLoc = (Matrix.ProjectionOrthographic(App.Graphics).Invert() * objToViewport).TransformPoint(in loc);
		DrawText(text, pixelLoc, color, duration);
	}

	/// <summary>
	/// Queues a line of text to be drawn as an overlay over the game onto the top-left corner of the screen.
	/// </summary>
	public void Print(string text, Time duration = default(Time))
	{
		_debugDrawActions.Enqueue((duration, () =>
		{
			_debugPrintText.AppendLine(text);
		}));
	}

	/// <summary>
	/// Initializes the Python scripting scope if it is not already initialized.
	/// </summary>
	[MemberNotNull("_pythonScope")]
	[MemberNotNull("_pythonCommandWriter")]
	private void InitializePythonScope()
	{
		if (_pythonScope == null)
		{
			_pythonScope = App.Scripts.CreateScope();
			_pythonScope.SetVariable("app", DynamicHelpers.GetPythonTypeFromType(typeof(App)));
			_pythonScope.SetVariable("edit", new Action<object>(OpenEditorWindow));
			_pythonScope.SetVariable("texview", new Action<Texture>(ViewTexture));
			_pythonScope.SetVariable("dev", this);
			_pythonCommandWriter = Logger.CreateLogInputWriter(LogTypes.ScriptInput);
			OnRegisterShellVariables?.Invoke(this);
		}
	}

	/// <summary>
	/// Called to generate the UI for the menu bar.
	/// </summary>
	private void OnMenuBarGui(QuickGui gui)
	{
		foreach (QuickGuiCallback callback in _debugMenuCallbacks)
		{
			callback(gui);
		}
		bool open;
		using (gui.MenuCategory("Console", out open, QuickWidgetModifiers.Dock(DockMode.Right)))
		{
			if (open)
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(250f), QuickWidgetModifiers.MaxAutoWidth(250f)))
				{
					gui.Label(" Log History: ", QuickWidgetModifiers.PercentileWidth(60f), QuickWidgetModifiers.TextAlignLeft);
					Logger.History.MaxLogEntries = (int)Mathx.Max(1u, gui.UInt32EditField((uint)Logger.History.MaxLogEntries, QuickWidgetModifiers.PercentileWidth(40f)));
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(250f), QuickWidgetModifiers.MaxAutoWidth(250f)))
				{
					gui.Label(" Command History: ", QuickWidgetModifiers.PercentileWidth(60f), QuickWidgetModifiers.TextAlignLeft);
					_console.MaxCommandHistory = (int)gui.UInt32EditField((uint)_console.MaxCommandHistory, QuickWidgetModifiers.PercentileWidth(40f));
				}
				if (gui.MenuItem("Clear Log"))
				{
					Logger.History.Clear();
				}
				if (gui.MenuItem("Clear Commands"))
				{
					_console.ClearCommandHistory();
				}
			}
		}
	}

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	protected override void Input(Action inputParent)
	{
		base.Input(inputParent);
		if (ToggleInput?.WasPressed ?? App.Keyboard.HotkeyPressed(Key.ViControl, Key.ViTildeBacktick))
		{
			if (IsShowing)
			{
				HideConsole();
			}
			else
			{
				ShowConsole();
			}
		}
		if (!Reacted)
		{
			inputParent();
		}
	}

	/// <summary>
	/// Called when this GuiRoot should draw itself to the screen.
	/// </summary>
	protected override void Draw(Action drawParent)
	{
		drawParent();
		using TempQueue<(Time, Action)> requeuedActions = TempQueue<(Time, Action)>.Alloc();
		(Time, Action) a;
		while (_debugDrawActions.TryDequeue(out a))
		{
			using (App.Graphics.PushTransform())
			{
				a.Item2();
			}
			Time newTime = a.Item1 - App.Clock.DeltaTime;
			if (newTime > 0f)
			{
				requeuedActions.Enqueue((newTime, a.Item2));
			}
		}
		while (requeuedActions.Count > 0)
		{
			_debugDrawActions.Enqueue(requeuedActions.Dequeue());
		}
		Font.Default.DrawText(App.Graphics, _debugPrintText.ToString(), new Vector2(0f, App.Director.DebugTextRect?.Bottom ?? 0f), Color.Red, Color.Black, (int)(16f * GuiRoot.GlobalUIScale), 1f, FontStyle.Regular, 0f, orthographic: true);
		_debugPrintText.Clear();
		base.Draw(drawParent);
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		updateParent();
		base.Update(updateParent);
	}

	/// <summary>
	/// Returns the cursor to display to the user, or null to use the default cursor.
	/// </summary>
	/// <param name="getParentCursor">Invoke this delegate to call the parent state's GetCursor method.</param>
	protected override Cursor? GetCursor(Func<Cursor?> getParentCursor)
	{
		if (Reacted)
		{
			return Cursor;
		}
		return getParentCursor();
	}

	/// <summary>
	/// Returns the additional debug text to be printed by the Director, or null to print no additional debug text.
	/// </summary>
	/// <param name="getParentDebugText">Invoke this delegate to call the parent state's GetDebugText method.</param>
	protected override string? GetDebugText(Func<string?> getParentDebugText)
	{
		return getParentDebugText();
	}
}
