using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Simulation.Doodads;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// Allows the player to configure settings of a point of interest doodad.
/// </summary>
internal class POIDoodadConfigWindow : QuickWindowBox
{
	/// <summary>
	/// Sets the custom name to be displayed for a point of interest doodad.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetPOICustomName")]
	public class MPSetPOICustomNameInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the doodad being changed.
		/// </summary>
		[Serialize]
		public ObjectID DoodadID { get; private set; }

		/// <summary>
		/// Gets the new custom name for the POI doodad, or null to use its default name.
		/// </summary>
		[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
		public string? CustomName { get; private set; }

		/// <summary>
		/// Creates a new MPSetPOICustomNameInput.
		/// </summary>
		public MPSetPOICustomNameInput(ObjectID doodadID, string? customName)
		{
			DoodadID = doodadID;
			CustomName = customName;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Sim.Doodads[DoodadID] is POIDoodad doodad)
			{
				doodad.CustomName = CustomName;
			}
		}
	}

	/// <summary>
	/// Sets the "show only in fog" parameter of a point of interest doodad.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetPOIShowOnlyInFog")]
	public class MPSetPOIShowOnlyInFogInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the doodad being changed.
		/// </summary>
		[Serialize]
		public ObjectID DoodadID { get; private set; }

		/// <summary>
		/// Gets the value for the ShowOnlyInFog parameter.
		/// </summary>
		[Serialize]
		public bool ShowOnlyInFog { get; private set; }

		/// <summary>
		/// Creates a new MPSetPOIShowOnlyInFogInput.
		/// </summary>
		public MPSetPOIShowOnlyInFogInput(ObjectID doodadID, bool showOnlyInFog)
		{
			DoodadID = doodadID;
			ShowOnlyInFog = showOnlyInFog;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Sim.Doodads[DoodadID] is POIDoodad { Parameters: not null } doodad)
			{
				doodad.Parameters.ShowOnlyInFog = ShowOnlyInFog;
			}
		}
	}

	/// <summary>
	/// Sets the "IsUndiscovered" property of a point of interest doodad.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetPOIUndiscovered")]
	public class MPSetPOIUndiscoveredInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the doodad being changed.
		/// </summary>
		[Serialize]
		public ObjectID DoodadID { get; private set; }

		/// <summary>
		/// Gets the value for the IsUndiscovered property.
		/// </summary>
		[Serialize]
		public bool IsUndiscovered { get; private set; }

		/// <summary>
		/// Creates a new MPSetPOIUndiscoveredInput.
		/// </summary>
		public MPSetPOIUndiscoveredInput(ObjectID doodadID, bool isUndiscovered)
		{
			DoodadID = doodadID;
			IsUndiscovered = isUndiscovered;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Sim.Doodads[DoodadID] is POIDoodad doodad)
			{
				doodad.IsUndiscovered = IsUndiscovered;
			}
		}
	}

	private readonly GameRoot _game;

	private readonly POIDoodad _doodad;

	/// <summary>
	/// Creates a new POIDoodadConfigWindow for the specified POIDoodad.
	/// </summary>
	public POIDoodadConfigWindow(GameRoot game, POIDoodad doodad)
		: base(null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (doodad == null)
		{
			throw new ArgumentNullException("doodad");
		}
		_game = game;
		_doodad = doodad;
		CopySettingsFrom(WidgetRules.Instance.FixedWindowBox);
		TitleTextProvider = Strings.KeyString("CreativeMode/POIConfig/Title");
		Width = 400f;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		ResizeController.SelfActive = false;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f, 10f);
		ChildMask.CopySettingsFrom(WidgetRules.Instance.MaskedLayoutBox.ChildMask);
		QuickWidgetManager.Callback = OnQuickGui;
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
		game.MapShown += OnCloseClicked;
	}

	/// <summary>
	/// Called to generate the user interface.
	/// </summary>
	private void OnQuickGui(QuickGui gui)
	{
		if (_doodad.Sim != _game.Sim)
		{
			SelfActive = false;
			return;
		}
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		using (gui.InlineLabelLayout(Strings.GetText("CreativeMode/POIConfig/CustomName")))
		{
			string oldName = _doodad.CustomName ?? "";
			string newName = gui.TextEditField(TextEditField.Style.SingleLine, oldName, QuickWidgetModifiers.BlockOtherInputWhileFocused);
			if (newName != oldName)
			{
				if (newName == "")
				{
					_game.NetManager.EnqueueInput(new MPSetPOICustomNameInput(_doodad.UniqueID, null));
				}
				else
				{
					_game.NetManager.EnqueueInput(new MPSetPOICustomNameInput(_doodad.UniqueID, newName));
				}
			}
		}
		if (_doodad.Parameters != null)
		{
			bool showOnlyInFog = _doodad.Parameters.ShowOnlyInFog;
			if (gui.ToggleButton(ToggleButton.Style.Check, Strings.GetText("CreativeMode/POIConfig/ShowOnlyInFog"), showOnlyInFog) != showOnlyInFog)
			{
				_game.NetManager.EnqueueInput(new MPSetPOIShowOnlyInFogInput(_doodad.UniqueID, !showOnlyInFog));
			}
		}
		if (_doodad.Rules.UndiscoveredHudIcon != null)
		{
			bool undiscovered = _doodad.IsUndiscovered;
			if (gui.ToggleButton(ToggleButton.Style.Check, Strings.GetText("CreativeMode/POIConfig/Undiscovered"), undiscovered) != undiscovered)
			{
				_game.NetManager.EnqueueInput(new MPSetPOIUndiscoveredInput(_doodad.UniqueID, !undiscovered));
			}
		}
	}
}
