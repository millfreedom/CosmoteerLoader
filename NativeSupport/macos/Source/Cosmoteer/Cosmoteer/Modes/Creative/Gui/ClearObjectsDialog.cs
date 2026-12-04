using System;
using Cosmoteer.Game;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Creative.MPInputs;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Layout;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// Allows the player to clear various types of objects within a Creative Mode game.
/// </summary>
internal class ClearObjectsDialog : DialogBase
{
	private static MPClearObjectsInput.ObjectTypes s_lastClearTypes;

	private readonly GameRoot _game;

	private MPClearObjectsInput.ObjectTypes _clearTypes;

	/// <summary>
	/// Creates a new ClearObjectsDialog.
	/// </summary>
	public ClearObjectsDialog(GameRoot game)
	{
		ClearObjectsDialog clearObjectsDialog = this;
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		_clearTypes = s_lastClearTypes;
		LayoutBox outerBox = new LayoutBox(WidgetRules.Instance.MaskedLayoutBox);
		outerBox.AnchorRect = AnchorPresets.Center;
		outerBox.Left = -300f;
		outerBox.Right = 300f;
		outerBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		outerBox.AutoSize.Anchor = new Vector2(0.5f);
		outerBox.Children.BorderPadding = new Borders(10f);
		outerBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftHorizontal, wrap: true, 2);
		outerBox.Children.WidgetPadding = new Vector2(10f);
		AddChild(outerBox);
		SimpleBox topBox = new SimpleBox();
		topBox.DockMode = DockMode.Top;
		topBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		topBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		outerBox.DockedChildren.Add(topBox);
		Label lbl = new Label();
		lbl.TextProvider = Strings.KeyString("CreativeMode/ClearObjectsHeader");
		lbl.AnchorRect = AnchorPresets.TopStretch;
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		lbl.TextRenderer.Padding = new Borders(10f);
		lbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		lbl.TextRenderer.XmlFormatting = true;
		topBox.AddChild(lbl);
		SimpleBox bottomBox = new SimpleBox();
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 70f;
		bottomBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		bottomBox.Children.BorderPadding = new Borders(10f);
		outerBox.DockedChildren.Insert(0, bottomBox);
		Button clearBtn = new Button(WidgetRules.Instance.OkayButton);
		clearBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		clearBtn.Right = -5f;
		clearBtn.TextProvider = Strings.KeyString("CreativeMode/ClearSelected");
		clearBtn.Hotkey = Inputs.General.Confirm;
		clearBtn.Clicked += OnClearClicked;
		bottomBox.AddChild(clearBtn);
		Button cancelBtn = new Button();
		cancelBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		cancelBtn.Left = 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCancelClicked;
		bottomBox.AddChild(cancelBtn);
		Button selectAllBtn = new Button();
		selectAllBtn.TextProvider = Strings.KeyString("CreativeMode/ClearSelectAll");
		selectAllBtn.PercentileWidth = 50f;
		selectAllBtn.Width = -5f;
		selectAllBtn.Height = 32f;
		selectAllBtn.ClickAudio.CopySettingsFrom(ToggleButton.DefaultCheck.ClickAudio);
		outerBox.AddChild(selectAllBtn);
		Button selectNoneBtn = new Button();
		selectNoneBtn.TextProvider = Strings.KeyString("CreativeMode/ClearSelectNone");
		selectNoneBtn.PercentileWidth = 50f;
		selectNoneBtn.Width = -5f;
		selectNoneBtn.Height = 32f;
		selectNoneBtn.ClickAudio.CopySettingsFrom(ToggleButton.DefaultCheck.ClickAudio);
		outerBox.AddChild(selectNoneBtn);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearJunkShips"), MPClearObjectsInput.ObjectTypes.JunkShips);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearAsteroids"), MPClearObjectsInput.ObjectTypes.Asteroids);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearNonJunk"), MPClearObjectsInput.ObjectTypes.NonJunkShips);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearStrandedCrew"), MPClearObjectsInput.ObjectTypes.HomelessSpaceCrew);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearResources"), MPClearObjectsInput.ObjectTypes.Nuggets);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearBullets"), MPClearObjectsInput.ObjectTypes.Bullets);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearPlanets"), MPClearObjectsInput.ObjectTypes.Planets);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearNebulas"), MPClearObjectsInput.ObjectTypes.Nebulas);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearPOIs"), MPClearObjectsInput.ObjectTypes.POIs);
		_AddObjectType(Strings.KeyString("CreativeMode/ClearParticles"), MPClearObjectsInput.ObjectTypes.Particles);
		_RefreshButtons();
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(outerBox);
		void _AddObjectType(ITextProvider text, MPClearObjectsInput.ObjectTypes type)
		{
			ToggleButton toggle = new ToggleButton(ToggleButton.Style.Check);
			toggle.PercentileWidth = 50f;
			toggle.Width = -5f;
			toggle.TextProvider = text;
			toggle.IsSelected = (clearObjectsDialog._clearTypes & type) != 0;
			outerBox.AddChild(toggle);
			toggle.Selected += delegate
			{
				clearObjectsDialog._clearTypes |= type;
				_RefreshButtons();
			};
			toggle.Deselected += delegate
			{
				clearObjectsDialog._clearTypes &= ~type;
				_RefreshButtons();
			};
			selectAllBtn.Clicked += delegate
			{
				toggle.IsSelected = true;
			};
			selectNoneBtn.Clicked += delegate
			{
				toggle.IsSelected = false;
			};
		}
		void _RefreshButtons()
		{
			clearBtn.SelfInputActive = clearObjectsDialog._clearTypes != MPClearObjectsInput.ObjectTypes.None;
			selectAllBtn.SelfInputActive = clearObjectsDialog._clearTypes != MPClearObjectsInput.ObjectTypes.All;
			selectNoneBtn.SelfInputActive = clearObjectsDialog._clearTypes != MPClearObjectsInput.ObjectTypes.None;
		}
	}

	/// <summary>
	/// Called when the player clicks to clear the selected types of objects.
	/// </summary>
	private void OnClearClicked(object? sender, EventArgs e)
	{
		s_lastClearTypes = _clearTypes;
		_game.NetManager.EnqueueInput(new MPClearObjectsInput(_clearTypes));
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the player clicks to cancel starting a new game.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}
}
