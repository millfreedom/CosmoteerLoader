using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using Cosmoteer.Game;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Displays debug information for the selected part.
/// </summary>
internal class PartDebugger : QuickWindowBox
{
	private static string? s_expandKey;

	private static readonly ConditionalWeakTable<IComponentTriggerProvider, Wrapper<Time>> s_lastTriggerTimes = new ConditionalWeakTable<IComponentTriggerProvider, Wrapper<Time>>();

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Creates the PartDebugger.
	/// </summary>
	public PartDebugger(GameRoot game)
		: base(null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		TitleText = "Part Debugger";
		Location = new Vector2(100f, 100f);
		Size = new Vector2(500f, 500f);
		Children.BorderPadding = new Borders(5f, 0f, 5f, 0f);
		QuickWidgetManager quickWidgetManager = QuickWidgetManager;
		quickWidgetManager.Callback = (QuickGuiCallback)Delegate.Combine(quickWidgetManager.Callback, new QuickGuiCallback(OnQuickGui));
	}

	/// <summary>
	/// Displays an expandable component debugger UI for the specified component.
	/// </summary>
	public static void DoExpandableComponentGui(QuickGui gui, PartComponent? pc, string? prefix = null)
	{
		if (gui == null)
		{
			throw new ArgumentNullException("gui");
		}
		prefix = DecoratePrefix(prefix);
		if (pc != null)
		{
			string text = prefix + GetComponentLabelText(pc, includeInlineInfo: true);
			Expandable(gui, text, pc.Rules.ID.ToString() + prefix, () =>
			{
				pc.DoExpandedDebugGui(gui);
			});
		}
		else
		{
			gui.Label(prefix + "NONE");
		}
	}

	public static string GetComponentLabelText(PartComponent pc, bool includeInlineInfo)
	{
		string text;
		if (pc is OperationalPartComponent opc)
		{
			text = (opc.IsOperational ? "<good>✔</good> " : "<bad>✖</bad> ");
		}
		else if (pc is OperationalChainablePartComponent ocpc)
		{
			text = (ocpc.IsOperational ? "<good>✔</good> " : "<bad>✖</bad> ");
		}
		else
		{
			text = "";
		}
		string operational = text;
		string text2 = $"{operational}{pc.Rules.ID} <gray>({pc.Rules.TypeID})</gray>";
		if (includeInlineInfo)
		{
			string inlineInfo = pc.GetDebuggerInlineInfo();
			if (!string.IsNullOrEmpty(inlineInfo))
			{
				text2 = text2 + " => " + inlineInfo;
			}
		}
		return text2;
	}

	public static void DoComponentValueProviderGui(QuickGui gui, IComponentValueProvider? vp, string? prefix = null)
	{
		if (DoDebugGuiGeneral(gui, vp, prefix))
		{
			return;
		}
		prefix = DecoratePrefix(prefix);
		gui.Label($"{prefix}{vp.Value}");
		if (vp != null)
		{
			if (!(vp is PartComponent pc))
			{
				if (vp is IDebugGuiProvider guiProvider)
				{
					guiProvider.DoDebugGui(gui, prefix);
					return;
				}
				prefix = DecoratePrefix(prefix);
				gui.Label($"{prefix}{vp.Value}");
			}
			else
			{
				DoExpandableComponentGui(gui, pc, prefix);
			}
		}
		else
		{
			prefix = DecoratePrefix(prefix);
			gui.Label(prefix + "NONE");
		}
	}

	public static void DoComponentToggleProviderGui(QuickGui gui, IComponentToggleProvider? vp, string? prefix = null)
	{
		if (!DoDebugGuiGeneral(gui, vp, prefix))
		{
			prefix = DecoratePrefix(prefix);
			StringBuilder labelString = new StringBuilder();
			labelString.Append(prefix);
			GetInlineToggleInfo(labelString, vp.IsToggleOn, vp.IsToggleOnAnticipated);
			gui.Label($"{prefix}{labelString}");
		}
	}

	public static void DoComponentTriggerProviderGui(QuickGui gui, IComponentTriggerProvider? tp, string? prefix = null)
	{
		if (!DoDebugGuiGeneral(gui, tp, prefix))
		{
			prefix = DecoratePrefix(prefix);
			StringBuilder labelString = new StringBuilder();
			labelString.Append(prefix);
			GetInlineTriggerInfo(labelString, tp);
			gui.Label($"{prefix}{labelString}");
		}
	}

	/// <summary>
	/// Returns the last time at which the specified component was triggered.
	/// Monitoring of trigger times will only begin for a component the first time this is called for it.
	/// </summary>
	public static Time GetLastTriggerTime(IComponentTriggerProvider trigger)
	{
		if (!s_lastTriggerTimes.TryGetValue(trigger, out Wrapper<Time> time))
		{
			time = new Wrapper<Time>(Time.MinValue);
			s_lastTriggerTimes.Add(trigger, time);
			trigger.Triggered += (object? _, TriggerEventArgs _) =>
			{
				time.Value = App.Clock.Time;
			};
		}
		return time.Value;
	}

	/// <summary>
	/// Creates an expandable region.
	/// </summary>
	public static void Expandable(QuickGui gui, string labelText, string expandKey, Action doGui)
	{
		string prevExpandKey = s_expandKey;
		s_expandKey = s_expandKey + "." + expandKey;
		QuickVar<bool> expanded = gui.GetVariable<bool>(s_expandKey + ".expanded");
		using (gui.LayoutRegion(null, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.DisableAutoHeight))
		{
			expanded.Value = gui.ToggleButton(ToggleButton.Style.Expander, "", expanded, QuickWidgetModifiers.PercentileRect(0f, 0f, 100f, 100f));
			gui.Label("       " + labelText, QuickWidgetModifiers.PercentileRect(0f, 0f, 100f, 100f), QuickWidgetModifiers.XmlFormatting);
		}
		if ((bool)expanded)
		{
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.BorderPadding(24f, 0f, 0f, 0f)))
			{
				doGui();
			}
		}
		s_expandKey = prevExpandKey;
	}

	public static string? DecoratePrefix(string? prefix)
	{
		if (!string.IsNullOrEmpty(prefix))
		{
			prefix = "<white>" + prefix + ":</white> ";
		}
		return prefix;
	}

	public static void GetInlineToggleInfo(StringBuilder sb, bool isToggleOn, bool isToggleOnAnticipated)
	{
		sb.Append(isToggleOn ? "<good>ON</good>" : "<bad>OFF</bad>");
		if (isToggleOnAnticipated)
		{
			sb.Append("<gray>/A</gray>");
		}
	}

	public static void GetInlineTriggerInfo(StringBuilder sb, IComponentTriggerProvider trigger)
	{
		Time lastTriggerTime = GetLastTriggerTime(trigger);
		float t = Mathx.InverseLerp(lastTriggerTime, lastTriggerTime + 1f, App.Clock.Time);
		sb.Append(Color.Lerp(in Color.Orange, in Color.Gray, t).FormatWithXml("TRG"));
	}

	/// <summary>
	/// Called every frame to regenerate the gui.
	/// </summary>
	private void OnQuickGui(QuickGui gui)
	{
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		using (gui.PushModifiers(QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.XmlFormatting, QuickWidgetModifiers.BlockOtherInputWhileFocused))
		{
			Part part = Sim.PlayerInput.GetSingleSelectedPart();
			if (part == null)
			{
				gui.Label("Select a single part.");
				return;
			}
			gui.Label($"ID: {part.Rules.ID}", QuickWidgetModifiers.Bold);
			Expandable(gui, "Basic Info", "info", () =>
			{
				gui.Label($"<white>Location:</white> {part.Location}");
				gui.Label($"<white>Rotation:</white> {part.Rotation}");
				gui.Label($"<white>FlipX:</white> {part.FlipX}");
				gui.Label($"<white>Rect:</white> {part.Rect}");
				gui.Label($"<white>Physical Rect:</white> {part.PhysicalRect}");
				gui.Label($"<white>Is Significant:</white> {part.IsSignificant}");
				using (gui.InlineLabelLayout($"<white>Health:</white> {part.Health}/{part.Rules.MaxHealth} ({(float)part.Health / (float)part.Rules.MaxHealth * 100f:0}%)", 70f))
				{
					part.Health = gui.Int32EditField(part.Health);
				}
				using (gui.InlineSmallLabelLayout("<white>Flags:</white> "))
				{
					part.Flags = gui.EnumDropList(part.Flags);
				}
			});
			Expandable(gui, $"Buffs ({part.Buffs?.Count ?? 0})", "buffs", () =>
			{
				if (part.Buffs != null)
				{
					foreach (var (buffType2, value) in part.Buffs)
					{
						gui.Label($"<white>{buffType2.BuffID}:</white> {value}");
						using TempList<IBuffProvider> tempList = TempList<IBuffProvider>.Alloc();
						part.GetBuffProviders(buffType2, tempList);
						foreach (IBuffProvider current in tempList)
						{
							gui.Label($"  <white>{current.DebugName}:</white> {current.GetBuffValue(part)}");
						}
					}
				}
			});
			Expandable(gui, $"Components ({part.Components.Count})", "components", () =>
			{
				foreach (PartComponent current in part.Components)
				{
					if (current.Ship != null)
					{
						DoExpandableComponentGui(gui, current);
					}
				}
			});
		}
	}

	private static bool DoDebugGuiGeneral(QuickGui gui, [NotNullWhen(false)] object? obj, string? prefix)
	{
		if (obj != null)
		{
			if (!(obj is PartComponent pc))
			{
				if (obj is IDebugGuiProvider guiProvider)
				{
					guiProvider.DoDebugGui(gui, prefix);
					return true;
				}
				return false;
			}
			DoExpandableComponentGui(gui, pc, prefix);
			return true;
		}
		prefix = DecoratePrefix(prefix);
		gui.Label(prefix + "NONE");
		return true;
	}
}
