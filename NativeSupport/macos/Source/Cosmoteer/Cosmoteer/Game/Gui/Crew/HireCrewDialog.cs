using System;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// Allows the player to hire crew for their ship.
/// </summary>
internal class HireCrewDialog : DialogBase
{
	private readonly GameRoot _game;

	private readonly Ship _ship;

	private readonly Label _lbl;

	private readonly ScrollBar _sb;

	private readonly Button _okayBtn;

	/// <summary>
	/// Creates a new HireCrewDialog for the specified ship.
	/// </summary>
	public HireCrewDialog(GameRoot game, Ship ship)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		_game = game;
		_ship = ship;
		LayoutBox outerBox = new LayoutBox();
		outerBox.AnchorRect = AnchorPresets.Center;
		outerBox.X = -200f;
		outerBox.Width = 400f;
		outerBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		outerBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		outerBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		outerBox.DockedChildren.BorderPadding = new Borders(20f);
		outerBox.DockedChildren.WidgetPadding = new Vector2(20f, 20f);
		outerBox.RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
		AddChild(outerBox);
		_lbl = new Label();
		_lbl.DockMode = DockMode.Top;
		_lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_lbl.TextRenderer.XmlFormatting = true;
		outerBox.DockedChildren.Add(_lbl);
		_sb = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		_sb.DockMode = DockMode.Top;
		_sb.Height = 32f;
		_sb.MinValue = 1f;
		_sb.MaxValue = ship.Crew.RemainingCrewCapacity;
		_sb.Interval = 1f;
		_sb.PageSize = 10f;
		int maxAffordable = ((_game.Sim.Mode.GetConstructionMode(ship) == ConstructionMode.InstantFree) ? int.MaxValue : (_game.LocalPlayerSpendableMoney / ship.Crew.Rules.CostPerCrew));
		_sb.Value = maxAffordable;
		_sb.ClampValue();
		outerBox.DockedChildren.Add(_sb);
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.Height = 50f;
		buttonsBox.DockMode = DockMode.Top;
		buttonsBox.NineSlice.SelfActive = false;
		outerBox.DockedChildren.Add(buttonsBox);
		_okayBtn = new Button(WidgetRules.Instance.OkayButton);
		_okayBtn.PercentileRect = new Rect(0f, 0f, 49f, 100f);
		_okayBtn.TextProvider = Strings.KeyString("Misc/Okay");
		_okayBtn.Hotkey = Inputs.General.Confirm;
		_okayBtn.Clicked += OnOkayClicked;
		buttonsBox.AddChild(_okayBtn);
		Button cancelBtn = new Button();
		cancelBtn.PercentileRect = new Rect(51f, 0f, 49f, 100f);
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCancelClicked;
		buttonsBox.AddChild(cancelBtn);
		OnUpdateState(null, null);
		BeforeFrameInput += OnUpdateState;
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(outerBox);
	}

	/// <summary>
	/// Called every frame to update the state of this dialog.
	/// </summary>
	private void OnUpdateState(object? sender, EventArgs? e)
	{
		if (!_ship.ExistsInSim(_game.Sim))
		{
			App.Director.TryPopState(this);
			return;
		}
		int crew = (int)_sb.Value;
		int cost = ((_game.Sim.Mode.GetConstructionMode(_ship) != ConstructionMode.InstantFree) ? (crew * _ship.Crew.Rules.CostPerCrew) : 0);
		_lbl.Text = Strings.FormatText("CrewBox/HireCrewDialogFmt", crew, cost.ToXmlCostString(_game));
		_okayBtn.SelfInputActive = cost <= _game.LocalPlayerSpendableMoney;
	}

	/// <summary>
	/// Called when the okay button is clicked.
	/// </summary>
	private void OnOkayClicked(object? sender, EventArgs e)
	{
		if (!_ship.ExistsInSim(_game.Sim))
		{
			return;
		}
		int crew = (int)_sb.Value;
		int cost = ((_game.Sim.Mode.GetConstructionMode(_ship) != ConstructionMode.InstantFree) ? (crew * _ship.Crew.Rules.CostPerCrew) : 0);
		if (cost > _game.LocalPlayerSpendableMoney)
		{
			return;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship);
		sui.CrewToHireOrFire = crew;
		_game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.ManualCrewUpdate));
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the cancel button is clicked.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}
}
