using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Halfling.Gui.Components;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Gui.Quick.WidgetTypes;
using Halfling.Pooling;

namespace Halfling.Gui.Quick.Components;

/// <summary>
/// A widget component that calls a QuickGuiCallback every frame to declare the current state of a quick-mode user interface.
/// </summary>
public class QuickWidgetManager : WidgetComponent
{
	/// <summary>
	/// Private implementation of the IQuickGui interface.
	/// </summary>
	private class QuickGuiImpl : QuickGui
	{
		private readonly LinkedList<DeclaredWidget> _prevDeclaredWidgets = new LinkedList<DeclaredWidget>();

		private readonly LinkedList<DeclaredWidget> _newDeclaredWidgets = new LinkedList<DeclaredWidget>();

		private LinkedListNode<DeclaredWidget>? _nextRetrievalNode;

		private readonly Dictionary<WidgetChildren<Widget>, int> _nextInsertionIndexes = new Dictionary<WidgetChildren<Widget>, int>();

		private readonly Dictionary<(Type Type, string Name), object> _variables = new Dictionary<(Type, string), object>();

		private readonly QuickWidgetManager _manager;

		private readonly Stack<LayoutStackFrame> _layoutStack = new Stack<LayoutStackFrame>();

		private QuickGuiPhase _phase;

		/// <summary>
		/// Gets the root of the GUI.
		/// </summary>
		public override IGuiRoot? Root => _manager.Root;

		/// <summary>
		/// Gets or sets the layout algorithm used to automatically arrange top-level declared widgets, or null to not arrange top-level widgets.
		/// </summary>
		public override ILayoutAlgorithm? LayoutAlgorithm
		{
			get
			{
				return _manager.Children.LayoutAlgorithm;
			}
			set
			{
				_manager.Children.LayoutAlgorithm = value;
			}
		}

		/// <summary>
		/// Creates a new QuickGuiImpl.
		/// </summary>
		public QuickGuiImpl(QuickWidgetManager manager)
		{
			_manager = manager;
		}

		/// <summary>
		/// Should be called before every frame to process gui declarations.
		/// </summary>
		public void DoDeclarations()
		{
			_phase = QuickGuiPhase.Declaration;
			PushLayout(_manager.Children, _manager.DockedChildren);
			_manager.Callback?.Invoke(this);
			PopLayout();
			if (_layoutStack.Count > 0)
			{
				throw new InvalidOperationException("Not all calls to PushLayout() have been balanced by calls to PopLayout().");
			}
			if (GetModifierStackCount() > 0)
			{
				throw new InvalidOperationException("Not all calls to PushModifiers() have been balanced by calls to PopModifiers().");
			}
			_nextInsertionIndexes.Clear();
			Clear();
			while (_newDeclaredWidgets.Count > 0)
			{
				LinkedListNode<DeclaredWidget> lln = _newDeclaredWidgets.First;
				_newDeclaredWidgets.RemoveFirst();
				_prevDeclaredWidgets.AddLast(lln);
			}
			_phase = QuickGuiPhase.None;
		}

		/// <summary>
		/// Should be called after every frame to process gui outputs.
		/// </summary>
		public void DoOutputs()
		{
			_phase = QuickGuiPhase.Output;
			_nextRetrievalNode = _prevDeclaredWidgets.First;
			_manager.Callback?.Invoke(this);
			if (GetModifierStackCount() > 0)
			{
				throw new InvalidOperationException("Not all calls to PushModifiers() have been balanced by calls to PopModifiers().");
			}
			_phase = QuickGuiPhase.None;
		}

		/// <summary>
		/// Removes all previously-declared widgets.
		/// </summary>
		public void Clear()
		{
			while (_prevDeclaredWidgets.Count > 0)
			{
				Widget instance = _prevDeclaredWidgets.Last.Value.Instance;
				if (instance.Parent is WidgetChildren<Widget> parent)
				{
					parent.Remove(instance);
				}
				_prevDeclaredWidgets.RemoveLast();
			}
		}

		/// <summary>
		/// Sets the value of a variable that is persisted between QuickGuiCallback calls.
		/// </summary>
		/// <typeparam name="T">The type of variable to be persisted.</typeparam>
		/// <param name="variableName">A string used to uniquely-identify the variable in question. Any given string/type pair will always set the same variable.</param>
		/// <param name="value">The value to which the variable should be set.</param>
		public override void SetVariable<T>(string variableName, T value)
		{
			GetVariable<T>(variableName).Value = value;
		}

		/// <summary>
		/// Returns which phase of operation is currently happening.
		/// </summary>
		protected override QuickGuiPhase GetPhase()
		{
			return _phase;
		}

		/// <summary>
		/// Declares a new widget of the specified type and with the specified modifiers.
		/// </summary>
		/// <returns>
		/// A reference to the declared widget, which may or may not have been newly-created and initialized with the specified modifiers.
		/// In general, this returned widget should *not* be modified, unless you are very careful to modify the same properties every frame.
		/// </returns>
		protected override TWidget DeclareWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, params IQuickWidgetModifier<TWidget>?[]? modifiers)
		{
			if (widgetType == null)
			{
				throw new ArgumentNullException("widgetType");
			}
			if (_phase != QuickGuiPhase.Declaration)
			{
				throw new InvalidOperationException("DeclareWidget may only be called while in the Declaration phase.");
			}
			using TempList<IQuickWidgetModifier> totalModifiers = TempList<IQuickWidgetModifier>.Alloc();
			AddModifierStackToList(totalModifiers);
			if (modifiers != null && modifiers.Length > 0)
			{
				totalModifiers.AddRange(modifiers);
			}
			WidgetChildren<Widget> parent = GetParentFor(widgetType, totalModifiers);
			LinkedListNode<DeclaredWidget> prevDeclaredWidget = RemoveNextCompatiblePrevDeclaredWidget(widgetType, totalModifiers, parent);
			int index;
			if (parent != null)
			{
				_nextInsertionIndexes.TryGetValue(parent, out index);
			}
			else
			{
				index = 0;
			}
			TWidget instance;
			if (prevDeclaredWidget != null)
			{
				instance = (TWidget)prevDeclaredWidget.Value.Instance;
				parent?.MoveChild(instance, index);
				_newDeclaredWidgets.AddLast(prevDeclaredWidget);
			}
			else
			{
				instance = widgetType.Create();
				for (int i = 0; i < totalModifiers.Count; i++)
				{
					totalModifiers[i]?.Modify(instance);
				}
				DeclaredWidget dw = new DeclaredWidget(instance, widgetType, totalModifiers);
				_newDeclaredWidgets.AddLast(dw);
				parent?.Insert(index, instance);
			}
			if (parent != null)
			{
				_nextInsertionIndexes[parent] = index + 1;
			}
			return instance;
		}

		/// <summary>
		/// Searches for a compatible widget in the previously-declared list and, if found, removes and returns it.
		/// Returns null if no compatible widget was found.
		/// </summary>
		private LinkedListNode<DeclaredWidget>? RemoveNextCompatiblePrevDeclaredWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, List<IQuickWidgetModifier?> modifiers, IWidgetParent? parent) where TWidget : Widget
		{
			for (LinkedListNode<DeclaredWidget> lln = _prevDeclaredWidgets.First; lln != null; lln = lln.Next)
			{
				if (lln.Value.IsCompatible(widgetType, modifiers, parent))
				{
					_prevDeclaredWidgets.Remove(lln);
					return lln;
				}
			}
			return null;
		}

		/// <summary>
		/// Attempts to retrieve a previously-declared widget of the specified type and with the specified modifiers.
		/// </summary>
		/// <param name="widget">
		/// A reference to the previously-declared widget, from which player input may be extracted.
		/// May be null if widgets are being retrieved out-of-sync with how they were declared.
		/// </param>
		/// <returns>
		/// True if a widget of the specified type and modifiers was previously declared.
		/// Otherwise, false, including if widgets are being retrieved out-of-sync with how they were declared.
		/// </returns>
		protected override bool TryRetrieveWidget<TWidget>(IQuickWidgetType<TWidget> widgetType, [MaybeNullWhen(false)] out TWidget widget, params IQuickWidgetModifier<TWidget>?[]? modifiers)
		{
			if (widgetType == null)
			{
				throw new ArgumentNullException("widgetType");
			}
			if (_phase != QuickGuiPhase.Output)
			{
				throw new InvalidOperationException("RetrieveWidget may only be called while in the Output phase.");
			}
			using TempList<IQuickWidgetModifier> totalModifiers = TempList<IQuickWidgetModifier>.Alloc();
			AddModifierStackToList(totalModifiers);
			if (modifiers != null && modifiers.Length > 0)
			{
				totalModifiers.AddRange(modifiers);
			}
			if (_nextRetrievalNode != null && _nextRetrievalNode.Value.IsCompatible(widgetType, totalModifiers, null))
			{
				widget = (TWidget)_nextRetrievalNode.Value.Instance;
				_nextRetrievalNode = _nextRetrievalNode.Next;
			}
			else
			{
				widget = null;
				InvalidateFutureRetrievals();
			}
			return widget != null;
		}

		/// <summary>
		/// Should be called after a significant input event to cause all future calls this frame to TryRetrieveWidget() to fail.
		/// </summary>
		protected override void InvalidateFutureRetrievals()
		{
			if (_phase != QuickGuiPhase.Output)
			{
				throw new InvalidOperationException("InvalidateFutureRetrievals may only be called while in the Output phase.");
			}
			_nextRetrievalNode = null;
		}

		/// <summary>
		/// Begins a new layout section. Any calls to DeclareWidget will cause the new widgets to be parented to one of the specified collections.
		/// </summary>
		protected override void PushLayout(WidgetLayoutChildren<Widget> children, WidgetDockedChildren<Widget>? dockedChildren)
		{
			if (_phase != QuickGuiPhase.Declaration)
			{
				throw new InvalidOperationException("PushLayout may only be called while in the Declaration phase.");
			}
			if (children == null)
			{
				throw new ArgumentNullException("children");
			}
			_layoutStack.Push(new LayoutStackFrame(children, dockedChildren));
		}

		/// <summary>
		/// Ends a previously-declared layout section. Every call to PushLayout() must be balanced with a call to PopLayout().
		/// </summary>
		protected override void PopLayout()
		{
			if (_phase != QuickGuiPhase.Declaration)
			{
				throw new InvalidOperationException("PopLayout may only be called while in the Declaration phase.");
			}
			if (_layoutStack.Count == 0)
			{
				throw new InvalidOperationException("Too many calls to PopLayout() for the number of calls that were made to PushLayout().");
			}
			_layoutStack.Pop();
		}

		/// <summary>
		/// Gets variable that is persisted between QuickGuiCallback calls.
		/// </summary>
		/// <typeparam name="T">The type of variable to be persisted.</typeparam>
		/// <param name="variableName">A string used to uniquely-identify the variable in question. Any given string/type pair will always return the same variable.</param>
		/// <param name="initializer">If the variable doesn't already exist, its initial value will be set to the return value of this delegate.</param>
		/// <param name="defaultValue">If the variable doesn't already exist, its initial value will be set to this.</param>
		/// <returns>A QuickVar object containing the variable to be persisted. Modifying the Value field of the QuickVar object will affect all variables with the same name, type, and QuickGui object.</returns>
		protected override QuickVar<T> GetVariable<T>(string variableName, Func<T>? initializer, T defaultValue)
		{
			(Type, string) key = (typeof(T), variableName);
			if (_variables.TryGetValue(key, out object quickVarObj))
			{
				return (QuickVar<T>)quickVarObj;
			}
			QuickVar<T> ret = new QuickVar<T>((initializer != null) ? initializer() : defaultValue);
			_variables.Add(key, ret);
			return ret;
		}

		/// <summary>
		/// Returns the appropriate parent for a declared widget.
		/// </summary>
		private WidgetChildren<Widget>? GetParentFor<TWidget>(IQuickWidgetType<TWidget> widgetType, IEnumerable<IQuickWidgetModifier?> modifiers) where TWidget : Widget
		{
			if (widgetType == ContextMenuType.Instance)
			{
				return null;
			}
			LayoutStackFrame lsf = _layoutStack.Peek();
			if (modifiers.Any((IQuickWidgetModifier m) => m is WidgetDockModeModifier))
			{
				return (WidgetChildren<Widget>?)(((object)lsf.DockedChildren) ?? ((object)lsf.Children));
			}
			return lsf.Children;
		}
	}

	/// <summary>
	/// Caches an instance of a declared widget along with its type and modifiers.
	/// </summary>
	private class DeclaredWidget
	{
		public readonly Widget Instance;

		private readonly object _type;

		private readonly List<IQuickWidgetModifier?> _modifiers;

		/// <summary>
		/// Creates a new DeclaredWidget.
		/// </summary>
		public DeclaredWidget(Widget instance, object type, IEnumerable<IQuickWidgetModifier?> modifiers)
		{
			Instance = instance;
			_type = type;
			_modifiers = new List<IQuickWidgetModifier>(modifiers);
		}

		/// <summary>
		/// Returns whether the specified type and modifiers are compatible with this declared widget.
		/// </summary>
		public bool IsCompatible(object type, List<IQuickWidgetModifier?> modifiers, IWidgetParent? parent)
		{
			if (_type != type)
			{
				return false;
			}
			if (parent != null && parent != Instance.Parent)
			{
				return false;
			}
			if (_modifiers.Count != modifiers.Count)
			{
				return false;
			}
			for (int i = 0; i < modifiers.Count; i++)
			{
				if (!object.Equals(_modifiers[i], modifiers[i]))
				{
					return false;
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Stores a single stack frame in the layout stack.
	/// </summary>
	public readonly struct LayoutStackFrame(WidgetLayoutChildren<Widget> children, WidgetDockedChildren<Widget>? dockedChildren)
	{
		public readonly WidgetLayoutChildren<Widget> Children = children;

		public readonly WidgetDockedChildren<Widget>? DockedChildren = dockedChildren;
	}

	private readonly QuickGuiImpl _quickGui;

	private WidgetLayoutChildren<Widget> p_children;

	private WidgetDockedChildren<Widget> p_dockedChildren;

	/// <summary>
	/// Gets or sets the QuickGuiCallback delegate that will be called to declare the current state of the quick-mode user interface.
	/// </summary>
	public QuickGuiCallback? Callback { get; set; }

	/// <summary>
	/// Gets or sets the WidgetLayoutChildren component in which the declared children will be placed.
	/// </summary>
	public WidgetLayoutChildren<Widget> Children
	{
		get
		{
			return p_children;
		}
		[MemberNotNull("p_children")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_children)
			{
				p_children = value;
				_quickGui.Clear();
			}
		}
	}

	/// <summary>
	/// Gets or sets the WidgetDockedChildren component in which the children declared with a particular dock mode will be placed.
	/// </summary>
	public WidgetDockedChildren<Widget> DockedChildren
	{
		get
		{
			return p_dockedChildren;
		}
		[MemberNotNull("p_dockedChildren")]
		set
		{
			if (value != p_dockedChildren)
			{
				p_dockedChildren = value;
				_quickGui.Clear();
			}
		}
	}

	/// <summary>
	/// Creates a new QuickWidgetManager.
	/// </summary>
	/// <param name="callback">The QuickGuiCallback delegate that will be called to declare the current state of the quick-mode user interface.</param>
	/// <param name="children">The WidgetLayoutChildren component in which the declared children will be placed.</param>
	/// <param name="dockedChildren">The WidgetDockedChildren component in which the children declared with a particular dock mode will be placed.</param>
	public QuickWidgetManager(QuickGuiCallback? callback, WidgetLayoutChildren<Widget> children, WidgetDockedChildren<Widget> dockedChildren)
	{
		if (children == null)
		{
			throw new ArgumentNullException("children");
		}
		_quickGui = new QuickGuiImpl(this);
		Callback = callback;
		Children = children;
		DockedChildren = dockedChildren;
	}

	/// <summary>
	/// Creates a new QuickWidgetManager.
	/// </summary>
	/// <param name="callback">The QuickGuiCallback delegate that will be called to declare the current state of the quick-mode user interface.</param>
	/// <param name="layoutBox">A LayoutBox widget in which the declared children will be placed.</param>
	public QuickWidgetManager(QuickGuiCallback? callback, LayoutBox<Widget, Widget> layoutBox)
		: this(callback, layoutBox.Children, layoutBox.DockedChildren)
	{
	}

	/// <summary>
	/// Called when this WidgetComponent has been detached from a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDetached(Widget widget)
	{
		_quickGui.Clear();
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.BeforeFrameInput += OnBeforeInput;
		Widget.BeforeFrameDraw += OnBeforeFrameDraw;
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.BeforeFrameInput -= OnBeforeInput;
		Widget.BeforeFrameDraw -= OnBeforeFrameDraw;
	}

	/// <summary>
	/// Called before the GUI handles user input.
	/// </summary>
	private void OnBeforeInput(object? sender, EventArgs e)
	{
		Widget.BeforeFrameDraw -= OnBeforeFrameDraw;
		_quickGui.DoDeclarations();
		if (Widget.Root != null)
		{
			Widget.Root.OutputRetrievable += OnOutputRetrievable;
		}
	}

	/// <summary>
	/// Called one time after activation before the GUI is drawn to the screen.
	/// </summary>
	private void OnBeforeFrameDraw(object? sender, EventArgs e)
	{
		Widget.BeforeFrameDraw -= OnBeforeFrameDraw;
		_quickGui.DoDeclarations();
	}

	/// <summary>
	/// Called after the GUI handles user input.
	/// </summary>
	private void OnOutputRetrievable(object? sender, EventArgs e)
	{
		_quickGui.DoOutputs();
		((IGuiRoot)sender).OutputRetrievable -= OnOutputRetrievable;
	}
}
