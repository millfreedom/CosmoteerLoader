using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Gui;
using Halfling.Input;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Input;

/// <summary>
/// Contains various game inputs.
/// </summary>
internal static class Inputs
{
	[InputCategory("Inputs/General/Name")]
	public static class General
	{
		[CustomInput("Inputs/General/UIClick", null)]
		public static readonly CustomInput UIClick = new CustomInput(InputContexts.GLOBAL, MouseButton.Left, exclusiveModifiers: false)
		{
			UICursorContext = true
		};

		[CustomInput("Inputs/General/UIAltClick", null)]
		public static readonly CustomInput UIAltClick = new CustomInput(InputContexts.GLOBAL, MouseButton.Right, exclusiveModifiers: false)
		{
			UICursorContext = true
		};

		[CustomInput("Inputs/General/UIFocusClick", null)]
		public static readonly CustomInput UIFocusClick = new CustomInput(InputContexts.GLOBAL, MouseButton.Middle, exclusiveModifiers: false)
		{
			UICursorContext = true
		};

		public static readonly MultiInputButton UIEitherClick = new MultiInputButton(App.Input, ButtonCombineMode.Any, UIClick, UIAltClick);

		public static readonly MultiPressInputButton UIEitherDoubleClick = new MultiPressInputButton(App.Input, UIEitherClick, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 2
		};

		public static readonly MultiPressInputButton UIEitherTripleClick = new MultiPressInputButton(App.Input, UIEitherClick, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 3
		};

		public static readonly MultiPressInputButton UIEitherQuadrupleClick = new MultiPressInputButton(App.Input, UIEitherClick, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 4
		};

		public static readonly MultiInputButton UIAnyClick = new MultiInputButton(App.Input, ButtonCombineMode.Any, UIClick, UIAltClick, UIFocusClick);

		[CustomInput("Inputs/General/Confirm", null)]
		public static readonly CustomInput Confirm = new CustomInput(InputContexts.DIALOG, ViKey.Enter);

		[CustomInput("Inputs/General/Cancel", null)]
		public static readonly CustomInput Cancel = new CustomInput(InputContexts.GLOBAL, ViKey.Escape);

		[CustomInput("Inputs/General/SuppressConfirmation", null)]
		public static readonly CustomInput SuppressConfirmation = new CustomInput(InputContexts.GLOBAL, ViKey.Shift, exclusiveModifiers: false)
		{
			IgnoreNonExclusiveConflicts = true
		};

		[CustomInput("Inputs/General/ToggleFullscreen", null)]
		public static readonly CustomInput ToggleFullscreen = new CustomInput(InputContexts.GLOBAL, ViKey.Alt, ViKey.Enter);

		[CustomInput("Inputs/General/TakeScreenshot", null)]
		public static readonly CustomInput TakeScreenshot = new CustomInput(InputContexts.GLOBAL, ViKey.Control, ViKey.Alt, ViKey.C);

		[CustomInput("Inputs/General/CaptureGif", null)]
		public static readonly CustomInput CaptureGif = new CustomInput(InputContexts.GLOBAL, ViKey.Control, ViKey.Alt, ViKey.G);

		[CustomInput("Inputs/General/SubmitFeedback", null)]
		public static readonly CustomInput SubmitFeedback = new CustomInput(InputContexts.GLOBAL, ViKey.F11);

		[CustomInput("Inputs/General/EmulateRightClick", null)]
		public static readonly CustomInput EmulateRightClick = new CustomInput(InputContexts.GLOBAL, null, null, exclusiveModifiers: false);

		[CustomInput("Inputs/General/RestartApp", null)]
		public static readonly CustomInput RestartApp = new CustomInput(InputContexts.GLOBAL, ViKey.Shift, ViKey.TildeBacktick, ViKey.Escape);

		[CustomInput("Inputs/General/IncreaseUIScale", null)]
		public static readonly CustomInput IncreaseUIScale = new CustomInput(InputContexts.GLOBAL, ViKey.Control, ViKey.Shift, ViKey.NumPadPlus);

		[CustomInput("Inputs/General/DecreaseUIScale", null)]
		public static readonly CustomInput DecreaseUIScale = new CustomInput(InputContexts.GLOBAL, ViKey.Control, ViKey.Shift, ViKey.NumPadMinus);

		[CustomInput("Inputs/General/ToggleDevTools", null)]
		public static readonly CustomInput ToggleDevTools = new CustomInput(InputContexts.GLOBAL, ViKey.Control, ViKey.TildeBacktick);
	}

	[InputCategory("Inputs/Game/Name")]
	public static class Game
	{
		[CustomInput("Inputs/Game/Move", null)]
		public static readonly CustomInput Move = new CustomInput(InputContexts.SHIP_CONTROL, ViKey.M);

		[CustomInput("Inputs/Game/Rotate", null)]
		public static readonly CustomInput Rotate = new CustomInput(InputContexts.SHIP_CONTROL, ViKey.R);

		[CustomInput("Inputs/Game/Strafe", null)]
		public static readonly CustomInput Strafe = new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Z);

		[CustomInput("Inputs/Game/Attack", null)]
		public static readonly CustomInput Attack = new CustomInput(InputContexts.SHIP_CONTROL, ViKey.T);

		[CustomInput("Inputs/Game/Salvage", null)]
		public static CustomInput Salvage = new CustomInput(InputContexts.SHIP_CONTROL, ViKey.G);

		[CustomInput("Inputs/Game/LocalFtlJump", null)]
		public static readonly CustomInput LocalFtlJump = new CustomInput(InputContexts.SIM, new CustomInputInfo(ViKey.J), new CustomInputInfo(ViKey.Shift, ViKey.J));

		[CustomInput("Inputs/Game/MapFtlJump", null)]
		public static readonly CustomInput MapFtlJump = new CustomInput(InputContexts.MAP, ViKey.J);

		[CustomInput("Inputs/Game/Halt", null)]
		public static readonly CustomInput Halt = new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.H), new CustomInputInfo(ViKey.Shift, ViKey.H));

		[CustomInput("Inputs/Game/InvertCollisionAvoidance", null)]
		public static readonly CustomInput InvertCollisionAvoidance = new CustomInput(InputContexts.SHIP_CONTROL, ViKey.X, exclusiveModifiers: false)
		{
			DontConflictWith = (CustomInput ci) => ci == InvertHazardAvoidance
		};

		[CustomInput("Inputs/Game/InvertHazardAvoidance", null)]
		public static readonly CustomInput InvertHazardAvoidance = new CustomInput(InputContexts.SHIP_CONTROL, ViKey.X, exclusiveModifiers: false)
		{
			DontConflictWith = (CustomInput ci) => ci == InvertCollisionAvoidance
		};

		[CustomInput("Inputs/Game/DirectControlToggle", null)]
		public static readonly CustomInput DirectControlToggle = new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Control, ViKey.D);

		[CustomInput("Inputs/Game/DirectControlToggleWeapons", null)]
		public static readonly CustomInput DirectControlToggleWeapons = new CustomInput(InputContexts.DIRECT_CONTROL, ViKey.Control, ViKey.Alt, ViKey.W);

		[CustomInput("Inputs/Game/DirectControlToggleFaceCursor", null)]
		public static readonly CustomInput DirectControlToggleFaceCursor = new CustomInput(InputContexts.DIRECT_CONTROL, ViKey.Control, ViKey.Shift, ViKey.F);

		[CustomInput("Inputs/Game/DirectControlForward", null)]
		public static readonly CustomInput DirectControlForward = new CustomInput(InputContexts.DIRECT_CONTROL, new CustomInputInfo(ViKey.W), new CustomInputInfo(ViKey.UpArrow), exclusiveModifiers: false);

		[CustomInput("Inputs/Game/DirectControlReverse", null)]
		public static readonly CustomInput DirectControlReverse = new CustomInput(InputContexts.DIRECT_CONTROL, new CustomInputInfo(ViKey.S), new CustomInputInfo(ViKey.DownArrow), exclusiveModifiers: false);

		[CustomInput("Inputs/Game/DirectControlRotateLeft", null)]
		public static readonly CustomInput DirectControlRotateLeft = new CustomInput(InputContexts.DIRECT_CONTROL, new CustomInputInfo(ViKey.A), new CustomInputInfo(ViKey.LeftArrow), exclusiveModifiers: false);

		[CustomInput("Inputs/Game/DirectControlRotateRight", null)]
		public static readonly CustomInput DirectControlRotateRight = new CustomInput(InputContexts.DIRECT_CONTROL, new CustomInputInfo(ViKey.D), new CustomInputInfo(ViKey.RightArrow), exclusiveModifiers: false);

		[CustomInput("Inputs/Game/DirectControlStrafeLeft", null)]
		public static readonly CustomInput DirectControlStrafeLeft = new CustomInput(InputContexts.DIRECT_CONTROL, ViKey.Q, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/DirectControlStrafeRight", null)]
		public static readonly CustomInput DirectControlStrafeRight = new CustomInput(InputContexts.DIRECT_CONTROL, ViKey.E, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/DirectControlBrake", null)]
		public static readonly CustomInput DirectControlBrake = new CustomInput(InputContexts.DIRECT_CONTROL, ViKey.Shift, exclusiveModifiers: false);

		[CustomInputArray("Inputs/Game/DirectControlFireWeaponsFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] DirectControlFireWeapons = new CustomInput[5]
		{
			new CustomInput(InputContexts.DIRECT_CONTROL, MouseButton.Left, exclusiveModifiers: false)
			{
				UICursorContext = false
			},
			new CustomInput(InputContexts.DIRECT_CONTROL, MouseButton.Right, exclusiveModifiers: false)
			{
				UICursorContext = false
			},
			new CustomInput(InputContexts.DIRECT_CONTROL, MouseButton.Button4, exclusiveModifiers: false)
			{
				UICursorContext = false
			},
			new CustomInput(InputContexts.DIRECT_CONTROL, MouseButton.Button5, exclusiveModifiers: false)
			{
				UICursorContext = false
			},
			new CustomInput(InputContexts.DIRECT_CONTROL, null, null, exclusiveModifiers: false)
			{
				UICursorContext = false
			}
		};

		[CustomInput("Inputs/Game/DirectControlLockTarget", null)]
		public static readonly CustomInput DirectControlLockTarget = new CustomInput(InputContexts.DIRECT_CONTROL, ViKey.Alt, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/ToggleAutoThrust", null)]
		public static readonly CustomInput ToggleAutoThrust = new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.A);

		[CustomInput("Inputs/Game/Selection", null)]
		public static readonly CustomInput Selection = new CustomInput(InputContexts.RTS_CONTROL, MouseButton.Left, exclusiveModifiers: false)
		{
			Condition = s_worldMouseInputEnabled,
			UICursorContext = false
		};

		[CustomInput("Inputs/Game/SelectParts", null)]
		public static readonly CustomInput SelectParts = new CustomInput(InputContexts.RTS_CONTROL, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/AppendSelection", null)]
		public static readonly CustomInput AppendSelection = new CustomInput(InputContexts.RTS_CONTROL, ViKey.Shift, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/ShowCommandWidgets", null)]
		public static readonly CustomInput ShowCommandWidgets = new CustomInput(InputContexts.RTS_CONTROL, ViKey.Shift, exclusiveModifiers: false)
		{
			DontConflictWith = (CustomInput ci) => ci == AppendSelection
		};

		[CustomInput("Inputs/Game/WorldRelativeFollowAngle", null)]
		public static readonly CustomInput WorldRelativeFollowAngle = new CustomInput(InputContexts.FOLLOW_COMMAND, ViKey.Alt, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/CancelSalvageCollect", null)]
		public static readonly CustomInput CancelSalvageCollect = new CustomInput(InputContexts.SALVAGE_COLLECT, ViKey.Alt, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/AllowSalvageOwnShip", null)]
		public static readonly CustomInput AllowSalvageOwnShip = new CustomInput(InputContexts.SALVAGE_COLLECT, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/Command", null)]
		public static readonly CustomInput Command = new CustomInput(InputContexts.RTS_CONTROL, MouseButton.Right, exclusiveModifiers: false)
		{
			Condition = s_commandMouseInputEnabled,
			UICursorContext = false
		};

		public static readonly MultiPressInputButton CommandDoubleClick = new MultiPressInputButton(App.Input, Command, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 2
		};

		public static readonly MultiPressInputButton CommandTripleClick = new MultiPressInputButton(App.Input, Command, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 3
		};

		public static readonly MultiPressInputButton CommandQuadrupleClick = new MultiPressInputButton(App.Input, Command, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 4
		};

		[CustomInput("Inputs/Game/UseTool", null)]
		public static readonly CustomInput UseTool = new CustomInput(InputContexts.SELECTION_STATE, MouseButton.Left, exclusiveModifiers: false)
		{
			Condition = s_worldMouseInputEnabled,
			UICursorContext = false
		};

		public static readonly MultiPressInputButton UseToolDoubleClick = new MultiPressInputButton(App.Input, UseTool, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 2
		};

		public static readonly MultiPressInputButton UseToolTripleClick = new MultiPressInputButton(App.Input, UseTool, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 3
		};

		[CustomInput("Inputs/Game/CancelTool", null)]
		public static readonly CustomInput CancelTool = new CustomInput(InputContexts.SELECTION_STATE, MouseButton.Right, exclusiveModifiers: false)
		{
			Condition = s_worldMouseInputEnabled,
			UICursorContext = false
		};

		[CustomInput("Inputs/Game/TargetWeapon", null)]
		public static readonly CustomInput TargetWeapon = new CustomInput(InputContexts.PARTS_CONTROL, ViKey.T);

		[CustomInput("Inputs/Game/AdjustWeaponCoverage", null)]
		public static readonly CustomInput AdjustWeaponCoverage = new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.R);

		[CustomInput("Inputs/Game/AdjustWeaponCoverageFinePrecision", null)]
		public static readonly CustomInput AdjustWeaponCoverageFinePrecision = new CustomInput(InputContexts.ADJUST_RANGE_ARC, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/AdjustWeaponCoverageEditAll", null)]
		public static readonly CustomInput AdjustWeaponCoverageEditAll = new CustomInput(InputContexts.ADJUST_RANGE_ARC, ViKey.Shift, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/AdjustWeaponCoverageRotateArc", null)]
		public static readonly CustomInput AdjustWeaponCoverageRotateArc = new CustomInput(InputContexts.ADJUST_RANGE_ARC, ViKey.Alt, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/AdjustWeaponCoverageSymmetricSides", null)]
		public static readonly CustomInput AdjustWeaponCoverageSymmetricSides = new CustomInput(InputContexts.ADJUST_RANGE_ARC, ViKey.TildeBacktick, exclusiveModifiers: false);

		[CustomInput("Inputs/Game/CancelWeaponTargets", null)]
		public static readonly CustomInput CancelWeaponTargets = new CustomInput(InputContexts.PARTS_CONTROL, ViKey.H);

		[CustomInput("Inputs/Game/ToggleMap", null)]
		public static readonly CustomInput ToggleMap = new CustomInput(InputContexts.GAME, ViKey.Control, ViKey.G);

		[CustomInput("Inputs/Game/MissionLog", null)]
		public static readonly CustomInput MissionLog = new CustomInput(InputContexts.GAME, ViKey.L);

		[CustomInput("Inputs/Game/DoFtlJump", null)]
		public static readonly CustomInput DoFtlJump = new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.J);

		[CustomInput("Inputs/Game/CancelFtlJump", null)]
		public static readonly CustomInput CancelFtlJump = new CustomInput(InputContexts.SIM, null, null, true);

		[CustomInput("Inputs/Game/ToggleUI", null)]
		public static readonly CustomInput ToggleUI = new CustomInput(InputContexts.GAME, ViKey.Control, ViKey.Shift, ViKey.U);

		[CustomInput("Inputs/Game/Save", null)]
		public static readonly CustomInput Save = new CustomInput(InputContexts.GAME, ViKey.PlatformCmdCtrl, ViKey.Shift, ViKey.S);

		[CustomInput("Inputs/Game/Load", null)]
		public static readonly CustomInput Load = new CustomInput(InputContexts.GAME, ViKey.PlatformCmdCtrl, ViKey.Shift, ViKey.L);

		[CustomInput("Inputs/Game/QuickSave", null)]
		public static readonly CustomInput QuickSave = new CustomInput(InputContexts.GAME, ViKey.PlatformCmdCtrl, ViKey.S);

		[CustomInput("Inputs/Game/QuickLoad", null)]
		public static readonly CustomInput QuickLoad = new CustomInput(InputContexts.GAME, ViKey.PlatformCmdCtrl, ViKey.L);

		[CustomInput("Inputs/Game/PauseToggle", null)]
		public static readonly CustomInput PauseToggle = new CustomInput(InputContexts.SIM, new CustomInputInfo(ViKey.Space), new CustomInputInfo(ViKey.Pause), exclusiveModifiers: false);

		[CustomInput("Inputs/Game/DecreaseSpeed", null)]
		public static readonly CustomInput DecreaseSpeed = new CustomInput(InputContexts.SIM, new CustomInputInfo(ViKey.Control, ViKey.Q), new CustomInputInfo(ViKey.PageDown));

		[CustomInput("Inputs/Game/IncreaseSpeed", null)]
		public static readonly CustomInput IncreaseSpeed = new CustomInput(InputContexts.SIM, new CustomInputInfo(ViKey.Control, ViKey.E), new CustomInputInfo(ViKey.PageUp));

		[CustomInput("Inputs/Game/SelectAllShips", null)]
		public static readonly CustomInput SelectAllShips = new CustomInput(InputContexts.COMMAND, ViKey.PlatformCmdCtrl, ViKey.A);

		[CustomInput("Inputs/Game/SelectAllParts", null)]
		public static readonly CustomInput SelectAllParts = new CustomInput(InputContexts.COMMAND, ViKey.PlatformCmdCtrl, ViKey.Shift, ViKey.A);

		[CustomInput("Inputs/Game/Chat", null)]
		public static readonly CustomInput Chat = new CustomInput(InputContexts.GAME, ViKey.Enter);

		[CustomInput("Inputs/Game/CustomMarker", null)]
		public static readonly CustomInput CustomMarker = new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.M);

		public static readonly MultiPressInputButton SelectSameTypedParts = new MultiPressInputButton(App.Input, Selection, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 2
		};

		public static readonly MultiPressInputButton SelectSameTypedPartsIgnoreRotation = new MultiPressInputButton(App.Input, Selection, App.Clock, UIScaledMouseLoc)
		{
			PressesRequired = 3
		};

		[DynamicCustomInputs]
		public static IEnumerable<KeyValuePair<CustomInput, KeyString>> PartTriggers
		{
			get
			{
				foreach (var (id, ci) in s_partTriggerHotkeys)
				{
					KeyString ks = Strings.KeyString("Inputs/PartTriggers/" + id);
					yield return new KeyValuePair<CustomInput, KeyString>(ci, ks);
				}
			}
		}

		[DynamicCustomInputs]
		public static IEnumerable<KeyValuePair<CustomInput, KeyString>> PartTargeters
		{
			get
			{
				foreach (var (id, ci) in s_partTargeterHotkeys)
				{
					KeyString ks = Strings.KeyString("Inputs/PartTargeters/" + id);
					yield return new KeyValuePair<CustomInput, KeyString>(ci, ks);
				}
			}
		}

		[DynamicCustomInputs]
		public static IEnumerable<KeyValuePair<CustomInput, KeyString>> PartTargetCancelers
		{
			get
			{
				foreach (var (id, ci) in s_partTargeterCancelHotkeys)
				{
					KeyString ks = Strings.KeyString("Inputs/PartTargetCancelers/" + id);
					yield return new KeyValuePair<CustomInput, KeyString>(ci, ks);
				}
			}
		}

		[DynamicCustomInputs]
		public static IEnumerable<KeyValuePair<CustomInput, KeyString>> PartToggles
		{
			get
			{
				foreach (var (id, ci) in s_partToggleHotkeys)
				{
					KeyString ks = Strings.KeyString("Inputs/PartToggles/" + id);
					yield return new KeyValuePair<CustomInput, KeyString>(ci, ks);
				}
			}
		}
	}

	[InputCategory("Inputs/View/Name")]
	public static class View
	{
		[CustomInput("Inputs/View/PanLeft", null)]
		public static readonly CustomInput PanLeft = new CustomInput(InputContexts.GAME, new CustomInputInfo(ViKey.LeftArrow), new CustomInputInfo(ViKey.A))
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/PanRight", null)]
		public static readonly CustomInput PanRight = new CustomInput(InputContexts.GAME, new CustomInputInfo(ViKey.RightArrow), new CustomInputInfo(ViKey.D))
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/PanUp", null)]
		public static readonly CustomInput PanUp = new CustomInput(InputContexts.GAME, new CustomInputInfo(ViKey.UpArrow), new CustomInputInfo(ViKey.W))
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/PanDown", null)]
		public static readonly CustomInput PanDown = new CustomInput(InputContexts.GAME, new CustomInputInfo(ViKey.DownArrow), new CustomInputInfo(ViKey.S))
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/DragFocus", null)]
		public static readonly CustomInput DragFocus = new CustomInput(InputContexts.GAME, MouseButton.Middle, exclusiveModifiers: false)
		{
			Condition = s_worldMouseInputEnabled,
			UICursorContext = false,
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/ZoomIn", null)]
		public static readonly CustomInput ZoomIn = new CustomInput(InputContexts.GAME, new CustomInputInfo(ViKey.PlusEquals), new CustomInputInfo(ViKey.NumPadPlus));

		[CustomInput("Inputs/View/ZoomOut", null)]
		public static readonly CustomInput ZoomOut = new CustomInput(InputContexts.GAME, new CustomInputInfo(ViKey.MinusUnderscore), new CustomInputInfo(ViKey.NumPadMinus));

		[CustomInput("Inputs/View/ZoomMax", null)]
		public static readonly CustomInput ZoomMax = new CustomInput(InputContexts.GAME, new CustomInputInfo(ViKey.Control, ViKey.PlusEquals), new CustomInputInfo(ViKey.Control, ViKey.NumPadPlus));

		[CustomInput("Inputs/View/ZoomMin", null)]
		public static readonly CustomInput ZoomMin = new CustomInput(InputContexts.GAME, new CustomInputInfo(ViKey.Control, ViKey.MinusUnderscore), new CustomInputInfo(ViKey.Control, ViKey.NumPadMinus));

		[CustomInput("Inputs/View/RotateLeft", null)]
		public static readonly CustomInput RotateLeft = new CustomInput(InputContexts.GAME, ViKey.Q)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/RotateRight", null)]
		public static readonly CustomInput RotateRight = new CustomInput(InputContexts.GAME, ViKey.E)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/ResetRotation", null)]
		public static readonly CustomInput ResetRotation = new CustomInput(InputContexts.GAME, ViKey.Backspace)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/FocusCursorMode", null)]
		public static readonly CustomInput FocusCursorMode = new CustomInput(InputContexts.RTS_CONTROL, ViKey.Alt, exclusiveModifiers: false);

		[CustomInput("Inputs/View/FocusSelected", null)]
		public static readonly CustomInput FocusSelected = new CustomInput(InputContexts.GAME, ViKey.F)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		public static readonly MultiPressInputButton FocusSelectedDoublePress = new MultiPressInputButton(App.Input, FocusSelected, App.Clock)
		{
			PressesRequired = 2
		};

		[CustomInput("Inputs/View/RotationFocusSelected", null)]
		public static readonly CustomInput RotationFocusSelected = new CustomInput(InputContexts.SIM, ViKey.Alt, ViKey.F)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/FocusTargets", null)]
		public static readonly CustomInput FocusTargets = new CustomInput(InputContexts.COMMAND, ViKey.Control, ViKey.F)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/RotationFocusTargets", null)]
		public static readonly CustomInput RotationFocusTargets = new CustomInput(InputContexts.COMMAND, ViKey.Alt, ViKey.Control, ViKey.F)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/FocusMidpoint", null)]
		public static readonly CustomInput FocusMidpoint = new CustomInput(InputContexts.COMMAND, ViKey.Control, ViKey.Shift, ViKey.F)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.DIRECT_CONTROL
		};

		[CustomInput("Inputs/View/ToggleInteriors", null)]
		public static readonly CustomInput ToggleInteriors = new CustomInput(new InputContext(InputContexts.COMMAND, InputContexts.BUILD), ViKey.I);

		[CustomInput("Inputs/View/HideShipRoofUnderCursor", null)]
		public static readonly CustomInput HideShipRoofUnderCursor = new CustomInput(InputContexts.COMMAND, ViKey.Alt, exclusiveModifiers: false)
		{
			IgnoreNonExclusiveConflicts = true
		};

		public static readonly InputAxis WheelZoom = new DelegatedInputAxis(App.Input, () =>
		{
			if (!WorldMouseInputEnabled)
			{
				return 0f;
			}
			return (!Settings.InvertMouseWheelZoom) ? ((float)App.Mouse.WheelVelocity) : (0f - (float)App.Mouse.WheelVelocity);
		}, () =>
		{
			if (!WorldMouseInputEnabled)
			{
				return 0f;
			}
			return (!Settings.InvertMouseWheelZoom) ? App.Mouse.WheelVelocity.PrevValue : (0f - App.Mouse.WheelVelocity.PrevValue);
		});

		public static readonly InputAxis UIWheelZoom = new DelegatedInputAxis(App.Input, () => (!Settings.InvertMouseWheelZoom) ? ((float)App.Mouse.WheelVelocity) : (0f - (float)App.Mouse.WheelVelocity), () => (!Settings.InvertMouseWheelZoom) ? App.Mouse.WheelVelocity.PrevValue : (0f - App.Mouse.WheelVelocity.PrevValue));
	}

	[InputCategory("Inputs/Multiplayer/Name")]
	public static class Multiplayer
	{
		[CustomInput("Inputs/Multiplayer/SendChat", null)]
		public static readonly CustomInput SendChat = new CustomInput(InputContexts.CHAT, ViKey.Enter);

		[CustomInput("Inputs/Multiplayer/ToggleTeamChat", null)]
		public static readonly CustomInput ToggleTeamChat = new CustomInput(InputContexts.CHAT, ViKey.Control, ViKey.T);

		[CustomInput("Inputs/Multiplayer/ShowScoreboard", null)]
		public static readonly CustomInput ShowScoreboard = new CustomInput(InputContexts.SIM, ViKey.Tab);
	}

	[InputCategory("Inputs/Design/Name")]
	public static class Design
	{
		[CustomInput("Inputs/Design/BuildOpen", null)]
		public static readonly CustomInput BuildOpen = new CustomInput(InputContexts.SIM, new CustomInputInfo(ViKey.B), new CustomInputInfo(ViKey.Shift, ViKey.B))
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.PARTS_CONTROL || ci == BuildClose || ci == ToggleBlueprints
		};

		[CustomInput("Inputs/Design/BuildClose", null)]
		public static readonly CustomInput BuildClose = new CustomInput(InputContexts.BUILD, ViKey.B);

		[CustomInput("Inputs/Design/ToggleBlueprints", null)]
		public static readonly CustomInput ToggleBlueprints = new CustomInput(InputContexts.BUILD, ViKey.Shift, ViKey.B);

		[CustomInput("Inputs/Design/ForceBlueprints", null)]
		public static readonly CustomInput ForceBlueprints = new CustomInput(InputContexts.SIM, ViKey.Shift, exclusiveModifiers: false)
		{
			IgnoreNonExclusiveConflicts = true
		};

		[CustomInput("Inputs/Design/PaintOpenClose", null)]
		public static readonly CustomInput PaintOpenClose = new CustomInput(InputContexts.SIM, ViKey.P)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.PARTS_CONTROL
		};

		[CustomInput("Inputs/Design/Construct", null)]
		public static readonly CustomInput Construct = new CustomInput(InputContexts.BUILD, ViKey.Control, ViKey.Enter);

		[CustomInput("Inputs/Design/CancelAll", null)]
		public static readonly CustomInput CancelAll = new CustomInput(InputContexts.BUILD, ViKey.H);

		[CustomInput("Inputs/Design/EraseTool", null)]
		public static readonly CustomInput EraseTool = new CustomInput(InputContexts.DESIGN, ViKey.R);

		[CustomInput("Inputs/Design/GrabTool", null)]
		public static readonly CustomInput GrabTool = new CustomInput(InputContexts.DESIGN, ViKey.G);

		[CustomInput("Inputs/Design/RepairTool", null)]
		public static readonly CustomInput RepairTool = new CustomInput(InputContexts.BUILD, ViKey.Y);

		[CustomInput("Inputs/Design/SelectionTool", null)]
		public static readonly CustomInput SelectionTool = new CustomInput(InputContexts.DESIGN, ViKey.T);

		[CustomInput("Inputs/Design/ContiguousSelectionMode", null)]
		public static readonly CustomInput ContiguousSelectionMode = new CustomInput(InputContexts.SELECT_TOOL, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Design/ToggleMirrorMode", null)]
		public static readonly CustomInput ToggleMirrorMode = new CustomInput(InputContexts.DESIGN, ViKey.M);

		[CustomInput("Inputs/Design/SelectAll", null)]
		public static readonly CustomInput SelectAll = new CustomInput(InputContexts.DESIGN, ViKey.PlatformCmdCtrl, ViKey.A);

		[CustomInput("Inputs/Design/Delete", null)]
		public static readonly CustomInput Delete = new CustomInput(InputContexts.DESIGN, ViKey.Delete);

		[CustomInput("Inputs/Design/DeleteDoors", null)]
		public static readonly CustomInput DeleteDoors = new CustomInput(InputContexts.SELECT_TOOL, ViKey.Shift, ViKey.Delete);

		[CustomInput("Inputs/Design/NoAutoDoors", null)]
		public static readonly CustomInput NoAutoDoors = new CustomInput(InputContexts.PART_TOOL, ViKey.TildeBacktick, exclusiveModifiers: false);

		[CustomInput("Inputs/Design/FillAllDoors", null)]
		public static readonly CustomInput FillAllDoors = new CustomInput(InputContexts.DOOR_TOOL, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Design/ConfirmPartialRefund", null)]
		public static readonly CustomInput ConfirmPartialRefund = new CustomInput(InputContexts.PART_TOOL, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Design/ConfirmPartialBuild", null)]
		public static readonly CustomInput ConfirmPartialBuild = new CustomInput(InputContexts.PART_TOOL, ViKey.Control, exclusiveModifiers: false)
		{
			DontConflictWith = (CustomInput ci) => ci == ConfirmPartialRefund
		};

		[CustomInput("Inputs/Design/CopySelected", null)]
		public static readonly CustomInput CopySelected = new CustomInput(InputContexts.SELECT_TOOL, ViKey.PlatformCmdCtrl, ViKey.C);

		[CustomInput("Inputs/Design/CutSelected", null)]
		public static readonly CustomInput CutSelected = new CustomInput(InputContexts.SELECT_TOOL, ViKey.PlatformCmdCtrl, ViKey.X);

		[CustomInput("Inputs/Design/Paste", null)]
		public static readonly CustomInput Paste = new CustomInput(InputContexts.DESIGN, new CustomInputInfo(ViKey.PlatformCmdCtrl, ViKey.V), new CustomInputInfo(ViKey.Shift, ViKey.Insert));

		[CustomInput("Inputs/Design/EraseCursorMode", null)]
		public static readonly CustomInput EraseCursorMode = new CustomInput(InputContexts.DESIGN, ViKey.Alt, exclusiveModifiers: false);

		[CustomInput("Inputs/Design/RestrictShapeMode", null)]
		public static readonly CustomInput RestrictShapeMode = new CustomInput(InputContexts.PART_TOOL, ViKey.SlashQuestion, exclusiveModifiers: false);

		[CustomInput("Inputs/Design/AppendShapeMode", null)]
		public static readonly CustomInput AppendShapeMode = new CustomInput(InputContexts.PART_TOOL, ViKey.Shift, exclusiveModifiers: false);

		[CustomInput("Inputs/Design/RotateLeft", null)]
		public static readonly CustomInput RotateLeft = new CustomInput(InputContexts.DESIGN, ViKey.CommaLesser)
		{
			UICursorContext = false
		};

		[CustomInput("Inputs/Design/RotateRight", null)]
		public static readonly CustomInput RotateRight = new CustomInput(InputContexts.DESIGN, new CustomInputInfo(ViKey.PeriodGreater), new CustomInputInfo(MouseButton.Right))
		{
			UICursorContext = false
		};

		[CustomInput("Inputs/Design/FlipX", null)]
		public static readonly CustomInput FlipX = new CustomInput(InputContexts.DESIGN, new CustomInputInfo(ViKey.Control, ViKey.CommaLesser), new CustomInputInfo(ViKey.Control, MouseButton.Right));

		[CustomInput("Inputs/Design/FlipY", null)]
		public static readonly CustomInput FlipY = new CustomInput(InputContexts.DESIGN, ViKey.Control, ViKey.PeriodGreater);

		[CustomInput("Inputs/Design/Invert", null)]
		public static readonly CustomInput Invert = new CustomInput(InputContexts.PAINT, ViKey.I);

		[CustomInput("Inputs/Design/OpenDecalResizer", null)]
		public static readonly CustomInput OpenDecalResizer = new CustomInput(InputContexts.PAINT, ViKey.Z);

		[CustomInput("Inputs/Design/IncreaseDecalWidth", null)]
		public static readonly CustomInput IncreaseDecalWidth = new CustomInput(InputContexts.PAINT, ViKey.Control, ViKey.RightArrow);

		[CustomInput("Inputs/Design/DecreaseDecalWidth", null)]
		public static readonly CustomInput DecreaseDecalWidth = new CustomInput(InputContexts.PAINT, ViKey.Control, ViKey.LeftArrow);

		[CustomInput("Inputs/Design/IncreaseDecalHeight", null)]
		public static readonly CustomInput IncreaseDecalHeight = new CustomInput(InputContexts.PAINT, ViKey.Control, ViKey.UpArrow);

		[CustomInput("Inputs/Design/DecreaseDecalHeight", null)]
		public static readonly CustomInput DecreaseDecalHeight = new CustomInput(InputContexts.PAINT, ViKey.Control, ViKey.DownArrow);

		[CustomInput("Inputs/Design/Undo", null)]
		public static readonly CustomInput Undo = new CustomInput(InputContexts.DESIGN, ViKey.PlatformCmdCtrl, ViKey.Z);

		[CustomInput("Inputs/Design/Redo", null)]
		public static readonly CustomInput Redo = new CustomInput(InputContexts.DESIGN, new CustomInputInfo(ViKey.PlatformCmdCtrl, ViKey.Y), new CustomInputInfo(ViKey.PlatformCmdCtrl, ViKey.Shift, ViKey.Z));

		[CustomInput("Inputs/Design/ScrollTooltip", null)]
		public static readonly CustomInput ScrollTooltip = new CustomInput(InputContexts.SIM, ViKey.Alt, exclusiveModifiers: false)
		{
			IgnoreNonExclusiveConflicts = true
		};

		[CustomInput("Inputs/Design/ToggleSecondaryTooltip", null)]
		public static readonly CustomInput ToggleSecondaryTooltip = new CustomInput(InputContexts.SIM, ViKey.Control, exclusiveModifiers: false)
		{
			IgnoreNonExclusiveConflicts = true
		};
	}

	[InputCategory("Inputs/Brushes/Name")]
	public static class Brushes
	{
		[DynamicCustomInputs]
		public static IEnumerable<KeyValuePair<CustomInput, KeyString>> BrushHotkeys
		{
			get
			{
				foreach (KeyValuePair<string, CustomInput> s_brushHotkey in s_brushHotkeys)
				{
					var (id, ci) = s_brushHotkey;
					KeyString ks = GameApp.Rules.Game.GameGui.Brushes.SelectMany((BrushRules[] arr) => arr).First((BrushRules b) => b.ID == id).NameKey;
					yield return new KeyValuePair<CustomInput, KeyString>(ci, ks);
				}
			}
		}
	}

	[InputCategory("Inputs/Parts/Name")]
	public static class Parts
	{
		[CustomInputArray("Inputs/Parts/SelectPartGroupFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] SelectPartGroup = new CustomInput[10]
		{
			new CustomInput(InputContexts.DESIGN, ViKey.F1),
			new CustomInput(InputContexts.DESIGN, ViKey.F2),
			new CustomInput(InputContexts.DESIGN, ViKey.F3),
			new CustomInput(InputContexts.DESIGN, ViKey.F4),
			new CustomInput(InputContexts.DESIGN, ViKey.F5),
			new CustomInput(InputContexts.DESIGN, ViKey.F6),
			new CustomInput(InputContexts.DESIGN, ViKey.F7),
			new CustomInput(InputContexts.DESIGN, ViKey.F8),
			new CustomInput(InputContexts.DESIGN, ViKey.F9),
			new CustomInput(InputContexts.DESIGN, ViKey.F10)
		};

		[CustomInputArray("Inputs/Parts/SelectPartFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] SelectPart = new CustomInput[10]
		{
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad1),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad2),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad3),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad4),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad5),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad6),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad7),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad8),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad9),
			new CustomInput(InputContexts.DESIGN, ViKey.NumPad0)
		};

		[DynamicCustomInputs]
		public static IEnumerable<KeyValuePair<CustomInput, KeyString>> PartHotkeys
		{
			get
			{
				foreach (var (tuple2, customInput2) in s_partHotkeys)
				{
					ShipRules ship = tuple2.Item1;
					string part = tuple2.Item2;
					CustomInput ci = customInput2;
					KeyString ks = ((!ship.PartsByID.TryGetValue(new ID<PartRules>(part), out PartRules partRules)) ? ship.DoorsByID[new ID<DoorRules>(part)].NameKey : partRules.NameKey);
					yield return new KeyValuePair<CustomInput, KeyString>(ci, ks);
				}
			}
		}
	}

	[InputCategory("Inputs/Crew/Name")]
	public static class Crew
	{
		[CustomInput("Inputs/Crew/OpenClose", null)]
		public static readonly CustomInput OpenClose = new CustomInput(InputContexts.SIM, ViKey.C)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.PARTS_CONTROL
		};

		[CustomInput("Inputs/Crew/Roster", null)]
		public static readonly CustomInput Roster = new CustomInput(InputContexts.CREW, ViKey.R);

		[CustomInput("Inputs/Crew/TargetTool", null)]
		public static readonly CustomInput TargetTool = new CustomInput(InputContexts.CREW, ViKey.T);

		[CustomInput("Inputs/Crew/SelectAll", null)]
		public static readonly CustomInput SelectAll = new CustomInput(InputContexts.CREW, ViKey.PlatformCmdCtrl, ViKey.A);

		[CustomInput("Inputs/Crew/AddToSelection", null)]
		public static readonly CustomInput AddToSelection = new CustomInput(InputContexts.CREW, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Crew/SelectRange", null)]
		public static readonly CustomInput SelectRange = new CustomInput(InputContexts.CREW, ViKey.Shift, exclusiveModifiers: false);

		[CustomInput("Inputs/Crew/RemoveSelected", null)]
		public static readonly CustomInput RemoveSelected = new CustomInput(InputContexts.CREW, ViKey.Delete, exclusiveModifiers: false);

		[CustomInput("Inputs/Crew/ResetCrew", null)]
		public static readonly CustomInput ResetCrew = new CustomInput(InputContexts.CREW, ViKey.Control, ViKey.Shift, ViKey.C);
	}

	[InputCategory("Inputs/Resources/Name")]
	public static class Resources
	{
		[CustomInput("Inputs/Resources/OpenClose", null)]
		public static readonly CustomInput OpenClose = new CustomInput(InputContexts.SIM, ViKey.V)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.PARTS_CONTROL
		};

		[CustomInput("Inputs/Resources/GrabTool", null)]
		public static readonly CustomInput GrabTool = new CustomInput(InputContexts.RESOURCES, ViKey.G);

		[CustomInput("Inputs/Resources/ClearTool", null)]
		public static readonly CustomInput ClearTool = new CustomInput(InputContexts.RESOURCES, ViKey.R);

		[CustomInput("Inputs/Resources/ClearToolMode", null)]
		public static readonly CustomInput ClearToolMode = new CustomInput(InputContexts.SET_RESOURCE_TYPE_TOOL, ViKey.Alt, exclusiveModifiers: false);

		[CustomInput("Inputs/Resources/SetAllToolMode", null)]
		public static readonly CustomInput SetAllToolMode = new CustomInput(InputContexts.SET_RESOURCE_TYPE_TOOL, ViKey.Shift, exclusiveModifiers: false);

		[CustomInput("Inputs/Resources/SetAllSameToolMode", null)]
		public static readonly CustomInput SetAllSameToolMode = new CustomInput(InputContexts.SET_RESOURCE_TYPE_TOOL, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Resources/SupplyTool", null)]
		public static readonly CustomInput SupplyTool = new CustomInput(InputContexts.RESOURCES, ViKey.T);

		[CustomInput("Inputs/Resources/Move1", null)]
		public static readonly CustomInput Move1 = new CustomInput(InputContexts.MOVE_RESOURCES_TOOL, ViKey.Control, exclusiveModifiers: false);

		[CustomInput("Inputs/Resources/Move5", null)]
		public static readonly CustomInput Move5 = new CustomInput(InputContexts.MOVE_RESOURCES_TOOL, ViKey.Shift, exclusiveModifiers: false);

		[CustomInput("Inputs/Resources/Eject", null)]
		public static readonly CustomInput Eject = new CustomInput(InputContexts.MOVE_RESOURCES_TOOL, ViKey.Delete);

		[CustomInput("Inputs/Resources/Transfer5", null)]
		public static readonly CustomInput Transfer5 = new CustomInput(InputContexts.TRANSFER, ViKey.Shift, exclusiveModifiers: false);

		[CustomInput("Inputs/Resources/RestockResources", null)]
		public static readonly CustomInput RestockResources = new CustomInput(InputContexts.RESOURCES, ViKey.Control, ViKey.Shift, ViKey.V);
	}

	[InputCategory("Inputs/Comms/Name")]
	public static class Comms
	{
		[CustomInput("Inputs/Comms/OpenClose", null)]
		public static readonly CustomInput OpenClose = new CustomInput(InputContexts.SIM, ViKey.N)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.PARTS_CONTROL
		};
	}

	[InputCategory("Inputs/CreativeMode/Name")]
	public static class CreativeMode
	{
		[CustomInput("Inputs/CreativeMode/SelectTool", null)]
		public static readonly CustomInput SelectTool = new CustomInput(InputContexts.SIM, ViKey.Alt, ViKey.S);

		[CustomInput("Inputs/CreativeMode/EditNodesTool", null)]
		public static readonly CustomInput EditNodesTool = new CustomInput(InputContexts.MAP, ViKey.Alt, ViKey.N);

		[CustomInput("Inputs/CreativeMode/EditConnectionsTool", null)]
		public static readonly CustomInput EditConnectionsTool = new CustomInput(InputContexts.MAP, ViKey.Alt, ViKey.C);

		[CustomInput("Inputs/CreativeMode/Delete", null)]
		public static readonly CustomInput Delete = new CustomInput(InputContexts.COMMAND, ViKey.Delete, exclusiveModifiers: false);

		[CustomInput("Inputs/CreativeMode/RenameNode", null)]
		public static readonly CustomInput RenameNode = new CustomInput(InputContexts.EDIT_NODE_TOOL, MouseButton.Right)
		{
			UICursorContext = false
		};

		[CustomInput("Inputs/CreativeMode/SetNodeFaction", null)]
		public static readonly CustomInput SetNodeFaction = new CustomInput(InputContexts.EDIT_NODE_TOOL, ViKey.Control, MouseButton.Left)
		{
			UICursorContext = false
		};

		[CustomInput("Inputs/CreativeMode/DeleteNode", null)]
		public static readonly CustomInput DeleteNode = new CustomInput(InputContexts.EDIT_NODE_TOOL, ViKey.Control, MouseButton.Right)
		{
			UICursorContext = false
		};

		[CustomInput("Inputs/CreativeMode/RotateFtlGate", null)]
		public static readonly CustomInput RotateFtlGate = new CustomInput(InputContexts.PLACE_FTL_GATE, MouseButton.Right)
		{
			DontConflictWith = (CustomInput ci) => ci.Context == InputContexts.GLOBAL
		};

		[CustomInput("Inputs/CreativeMode/MoveShip", null)]
		public static readonly CustomInput MoveShip = new CustomInput(InputContexts.COMMAND, ViKey.Control, ViKey.Enter);

		[CustomInput("Inputs/CreativeMode/Randomize", null)]
		public static readonly CustomInput Randomize = new CustomInput(InputContexts.PLACE_SHIP, ViKey.Alt, ViKey.R);

		[CustomInput("Inputs/CreativeMode/PlayAsAllPlayers", null)]
		public static readonly CustomInput PlayAsAllPlayers = new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D0);

		[CustomInputArray("Inputs/CreativeMode/PlayAsFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] PlayAs = new CustomInput[8]
		{
			new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D1),
			new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D2),
			new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D3),
			new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D4),
			new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D5),
			new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D6),
			new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D7),
			new CustomInput(InputContexts.SIM, ViKey.Control, ViKey.Alt, ViKey.D8)
		};

		[CustomInput("Inputs/CreativeMode/SpawnNotReady", null)]
		public static readonly CustomInput SpawnNotReady = new CustomInput(InputContexts.PLACE_SHIP, ViKey.TildeBacktick);

		[CustomInput("Inputs/CreativeMode/AutoBattleCamera", null)]
		public static readonly CustomInput AutoBattleCamera = new CustomInput(InputContexts.SIM, ViKey.Shift, ViKey.C);

		[CustomInput("Inputs/CreativeMode/ZeroPlanetCoordinates", null)]
		public static readonly CustomInput ZeroPlanetCoordinates = new CustomInput(InputContexts.PLACE_PLANET, ViKey.Z, exclusiveModifiers: false);

		[CustomInput("Inputs/CreativeMode/NoDefaultConnections", null)]
		public static readonly CustomInput NoDefaultConnections = new CustomInput(InputContexts.EDIT_NODE_TOOL, ViKey.Shift, exclusiveModifiers: false);

		[CustomInput("Inputs/CreativeMode/RemoveNebula", null)]
		public static readonly CustomInput RemoveNebula = new CustomInput(InputContexts.SET_NEBULA_TOOL, MouseButton.Right, exclusiveModifiers: false)
		{
			Condition = s_worldMouseInputEnabled,
			UICursorContext = false,
			DontConflictWith = (CustomInput input) => input == Game.CancelTool
		};
	}

	[InputCategory("Inputs/Formations/Name")]
	public static class Formations
	{
		[CustomInputArray("Inputs/Formations/MakeFormationFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] MakeFormation = new CustomInput[10]
		{
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D1)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D2)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D3)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D4)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D5)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D6)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D7)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D8)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D9)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Alt, ViKey.D0))
		};
	}

	[InputCategory("Inputs/ControlGroups/Name")]
	public static class ControlGroups
	{
		[CustomInputArray("Inputs/ControlGroups/SelectShipGroupFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] SelectShipGroup = new CustomInput[10]
		{
			new CustomInput(InputContexts.COMMAND, new CustomInputInfo(ViKey.F1), new CustomInputInfo(ViKey.Shift, ViKey.F1)),
			new CustomInput(InputContexts.COMMAND, new CustomInputInfo(ViKey.F2), new CustomInputInfo(ViKey.Shift, ViKey.F2)),
			new CustomInput(InputContexts.COMMAND, new CustomInputInfo(ViKey.F3), new CustomInputInfo(ViKey.Shift, ViKey.F3)),
			new CustomInput(InputContexts.COMMAND, new CustomInputInfo(ViKey.F4), new CustomInputInfo(ViKey.Shift, ViKey.F4)),
			new CustomInput(InputContexts.COMMAND, new CustomInputInfo(ViKey.F5), new CustomInputInfo(ViKey.Shift, ViKey.F5)),
			new CustomInput(InputContexts.COMMAND, new CustomInputInfo(ViKey.F6), new CustomInputInfo(ViKey.Shift, ViKey.F6)),
			new CustomInput(InputContexts.COMMAND, new CustomInputInfo(ViKey.F7), new CustomInputInfo(ViKey.Shift, ViKey.F7)),
			new CustomInput(InputContexts.COMMAND, new CustomInputInfo(ViKey.F8), new CustomInputInfo(ViKey.Shift, ViKey.F8)),
			new CustomInput(InputContexts.COMMAND, null, null, true),
			new CustomInput(InputContexts.COMMAND, null, null, true)
		};

		[CustomInputArray("Inputs/ControlGroups/CreateShipGroupFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] CreateShipGroup = new CustomInput[10]
		{
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.F1), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.F1)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.F2), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.F2)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.F3), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.F3)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.F4), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.F4)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.F5), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.F5)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.F6), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.F6)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.F7), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.F7)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.F8), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.F8)),
			new CustomInput(InputContexts.SHIP_CONTROL, null, null, true),
			new CustomInput(InputContexts.SHIP_CONTROL, null, null, true)
		};

		[CustomInputArray("Inputs/ControlGroups/RemoveFromShipGroupFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] RemoveFromShipGroup = new CustomInput[10]
		{
			new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Alt, ViKey.F1),
			new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Alt, ViKey.F2),
			new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Alt, ViKey.F3),
			new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Alt, ViKey.F4),
			new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Alt, ViKey.F5),
			new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Alt, ViKey.F6),
			new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Alt, ViKey.F7),
			new CustomInput(InputContexts.SHIP_CONTROL, ViKey.Alt, ViKey.F8),
			new CustomInput(InputContexts.SHIP_CONTROL, null, null, true),
			new CustomInput(InputContexts.SHIP_CONTROL, null, null, true)
		};

		[CustomInputArray("Inputs/ControlGroups/SelectPartGroupFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] SelectPartGroup = new CustomInput[10]
		{
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D1), new CustomInputInfo(ViKey.Shift, ViKey.D1)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D2), new CustomInputInfo(ViKey.Shift, ViKey.D2)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D3), new CustomInputInfo(ViKey.Shift, ViKey.D3)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D4), new CustomInputInfo(ViKey.Shift, ViKey.D4)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D5), new CustomInputInfo(ViKey.Shift, ViKey.D5)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D6), new CustomInputInfo(ViKey.Shift, ViKey.D6)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D7), new CustomInputInfo(ViKey.Shift, ViKey.D7)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D8), new CustomInputInfo(ViKey.Shift, ViKey.D8)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D9), new CustomInputInfo(ViKey.Shift, ViKey.D9)),
			new CustomInput(InputContexts.SHIP_CONTROL, new CustomInputInfo(ViKey.D0), new CustomInputInfo(ViKey.Shift, ViKey.D0))
		};

		[CustomInputArray("Inputs/ControlGroups/CreatePartGroupFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] CreatePartGroup = new CustomInput[10]
		{
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D1), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D1)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D2), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D2)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D3), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D3)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D4), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D4)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D5), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D5)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D6), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D6)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D7), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D7)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D8), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D8)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D9), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D9)),
			new CustomInput(InputContexts.PARTS_CONTROL, new CustomInputInfo(ViKey.Control, ViKey.D0), new CustomInputInfo(ViKey.Control, ViKey.Shift, ViKey.D0))
		};

		[CustomInputArray("Inputs/ControlGroups/RemoveFromPartGroupFmt", null, IndexOffset = 1)]
		public static readonly CustomInput[] RemoveFromPartGroup = new CustomInput[10]
		{
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D1),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D2),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D3),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D4),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D5),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D6),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D7),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D8),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D9),
			new CustomInput(InputContexts.PARTS_CONTROL, ViKey.Alt, ViKey.D0)
		};
	}

	public static class Debug
	{
		public static readonly InputButton EditPart = new MultiInputButton(App.Input, ButtonCombineMode.All, s_worldMouseInputEnabled, App.Keyboard.CreateHotkey(ViKey.Shift, ViKey.TildeBacktick), App.Mouse.MiddleButton);

		public static readonly InputButton DestroyPart = App.Keyboard.CreateHotkey(ViKey.Shift, ViKey.TildeBacktick, ViKey.D);

		public static readonly InputButton ToggleFire = App.Keyboard.CreateHotkey(ViKey.Shift, ViKey.TildeBacktick, ViKey.F);
	}

	/// <summary>
	/// Scales an IInputAxis by the inverse of the UI scale.
	/// </summary>
	private class UIScaleInputAxis : InputIntAxis
	{
		private readonly InputManager _im;

		private readonly IInputAxis<int> _axis;

		/// <summary>
		/// Gets the value of this axis as of the latest call to InputManager.Poll().
		/// </summary>
		public override int Value => (int)((float)_axis.Value / GuiRoot.GlobalUIScale);

		/// <summary>
		/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
		/// </summary>
		public override int PrevValue => (int)((float)_axis.PrevValue / GuiRoot.GlobalUIScale);

		/// <summary>
		/// Creates a new UIScaleInputAxis that scales the specified IInputAxis.
		/// </summary>
		public UIScaleInputAxis(InputManager im, IInputAxis<int> axis)
		{
			if (im == null)
			{
				throw new ArgumentNullException("im");
			}
			if (axis == null)
			{
				throw new ArgumentNullException("axis");
			}
			_im = im;
			_axis = axis;
		}

		/// <summary>
		/// Returns the InputManager for this InputIntAxis.
		/// </summary>
		protected override InputManager GetInputManager()
		{
			return _im;
		}
	}

	private static readonly InputButton s_worldMouseInputEnabled = new DelegatedInputButton(App.Input, () => WorldMouseInputEnabled, () => WorldMouseInputEnabled);

	private static readonly InputButton s_commandMouseInputEnabled = new DelegatedInputButton(App.Input, () => WorldMouseInputEnabled || NonWorldCommandEnabled, () => WorldMouseInputEnabled || NonWorldCommandEnabled);

	private static readonly Dictionary<string, CustomInput> s_brushHotkeys = new Dictionary<string, CustomInput>();

	private static readonly Dictionary<(ShipRules Ship, string Part), CustomInput> s_partHotkeys = new Dictionary<(ShipRules, string), CustomInput>();

	private static readonly Dictionary<ID<PartTriggerGuiRules>, CustomInput> s_partTriggerHotkeys = new Dictionary<ID<PartTriggerGuiRules>, CustomInput>();

	private static readonly Dictionary<ID<PartTargeterGuiRules>, CustomInput> s_partTargeterHotkeys = new Dictionary<ID<PartTargeterGuiRules>, CustomInput>();

	private static readonly Dictionary<ID<PartTargeterGuiRules>, CustomInput> s_partTargeterCancelHotkeys = new Dictionary<ID<PartTargeterGuiRules>, CustomInput>();

	private static readonly Dictionary<ID<PartToggleChoice>, CustomInput> s_partToggleHotkeys = new Dictionary<ID<PartToggleChoice>, CustomInput>();

	/// <summary>
	/// Whether or not mouse input into the game world is currently enabled.
	/// </summary>
	public static bool WorldMouseInputEnabled = true;

	/// <summary>
	/// Whether or not command input can currently accept non-world command contexts.
	/// </summary>
	public static bool NonWorldCommandEnabled = false;

	/// <summary>
	/// Gets the location of the mouse cursor in UI coordinates.
	/// </summary>
	public static readonly IInput2Axis<int> UIScaledMouseLoc = new WrappingInputInt2Axis(App.Input, new UIScaleInputAxis(App.Input, App.Mouse.Location.X), new UIScaleInputAxis(App.Input, App.Mouse.Location.Y));

	public static readonly CustomInput None = new CustomInput(InputContexts.GLOBAL, null, null, true);

	/// <summary>
	/// Reads the input configuration from the specified GenericSerialReader
	/// </summary>
	public static void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Type[] nestedTypes = typeof(Inputs).GetNestedTypes();
		foreach (Type category in nestedTypes)
		{
			if (!Attribute.IsDefined(category, typeof(InputCategoryAttribute)))
			{
				continue;
			}
			FieldInfo[] fields = category.GetFields(BindingFlags.Static | BindingFlags.Public);
			foreach (FieldInfo fi in fields)
			{
				if (Attribute.IsDefined(fi, typeof(CustomInputAttribute)))
				{
					CustomInput ci = (CustomInput)fi.GetValue(null);
					string primaryPath = category.Name + "/" + fi.Name + "/Primary";
					if (reader.TryReadFromPath<CustomInputInfo>(primaryPath, out var primaryCPI))
					{
						ci.Primary = primaryCPI;
					}
					string secondaryPath = category.Name + "/" + fi.Name + "/Secondary";
					if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath, out var secondaryCPI))
					{
						ci.Secondary = secondaryCPI;
					}
				}
				else
				{
					if (!Attribute.IsDefined(fi, typeof(CustomInputArrayAttribute)))
					{
						continue;
					}
					CustomInput[] array = (CustomInput[])fi.GetValue(null);
					for (int k = 0; k < array.Length; k++)
					{
						CustomInput ci2 = array[k];
						string primaryPath2 = category.Name + "/i" + k + "/" + fi.Name + "/Primary";
						if (reader.TryReadFromPath<CustomInputInfo>(primaryPath2, out var primaryCPI2))
						{
							ci2.Primary = primaryCPI2;
						}
						string secondaryPath2 = category.Name + "/i" + k + "/" + fi.Name + "/Secondary";
						if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath2, out var secondaryCPI2))
						{
							ci2.Secondary = secondaryCPI2;
						}
					}
				}
			}
		}
		foreach (BrushRules brush in GameApp.Rules.Game.GameGui.Brushes.SelectMany((BrushRules[] arr) => arr))
		{
			CustomInput ci3 = new CustomInput(InputContexts.DESIGN, brush.DefaultEditorHotkey);
			s_brushHotkeys.Add(brush.ID, ci3);
			string primaryPath3 = "Brushes/" + brush.ID + "/Primary";
			if (reader.TryReadFromPath<CustomInputInfo>(primaryPath3, out var primaryCPI3))
			{
				ci3.Primary = primaryCPI3;
			}
			string secondaryPath3 = "Brushes/" + brush.ID + "/Secondary";
			if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath3, out var secondaryCPI3))
			{
				ci3.Secondary = secondaryCPI3;
			}
		}
		ShipRules[] ships = GameApp.Rules.Ships;
		foreach (ShipRules shipRules in ships)
		{
			string shipID = shipRules.ID.ToString().Replace(".", "___");
			PartRules[] parts = shipRules.Parts;
			foreach (PartRules part in parts)
			{
				if (part.IsBuildable)
				{
					CustomInput ci4 = new CustomInput(InputContexts.BUILD, part.DefaultEditorHotkey);
					s_partHotkeys.Add((shipRules, part.ID.ToString()), ci4);
					string partID = part.ID.ToString().Replace(".", "___");
					string primaryPath4 = "Parts/" + shipID + "/" + partID + "/Primary";
					if (reader.TryReadFromPath<CustomInputInfo>(primaryPath4, out var primaryCPI4))
					{
						ci4.Primary = primaryCPI4;
					}
					string secondaryPath4 = "Parts/" + shipID + "/" + partID + "/Secondary";
					if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath4, out var secondaryCPI4))
					{
						ci4.Secondary = secondaryCPI4;
					}
				}
			}
			DoorRules[] doors = shipRules.Doors;
			foreach (DoorRules door in doors)
			{
				if (door.IsBuildable)
				{
					CustomInput ci5 = new CustomInput(InputContexts.BUILD, door.DefaultEditorHotkey);
					s_partHotkeys.Add((shipRules, door.ID.ToString()), ci5);
					string doorID = door.ID.ToString().Replace(".", "___");
					string primaryPath5 = "Parts/" + shipID + "/" + doorID + "/Primary";
					if (reader.TryReadFromPath<CustomInputInfo>(primaryPath5, out var primaryCPI5))
					{
						ci5.Primary = primaryCPI5;
					}
					string secondaryPath5 = "Parts/" + shipID + "/" + doorID + "/Secondary";
					if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath5, out var secondaryCPI5))
					{
						ci5.Secondary = secondaryCPI5;
					}
				}
			}
		}
		PartTriggerGuiRules[] partTriggers = GameApp.Rules.Game.GameGui.PartTriggers;
		foreach (PartTriggerGuiRules partTrigger in partTriggers)
		{
			CustomInput ci6 = new CustomInput(partTrigger.ShowWithShipCommands ? InputContexts.COMMAND : InputContexts.PARTS_CONTROL, partTrigger.DefaultHotkey);
			s_partTriggerHotkeys.Add(partTrigger.TriggerID, ci6);
			string primaryPath6 = "PartTriggers/" + partTrigger.TriggerID.ToString() + "/Primary";
			if (reader.TryReadFromPath<CustomInputInfo>(primaryPath6, out var primaryCPI6))
			{
				ci6.Primary = primaryCPI6;
			}
			string secondaryPath6 = "PartTriggers/" + partTrigger.TriggerID.ToString() + "/Secondary";
			if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath6, out var secondaryCPI6))
			{
				ci6.Secondary = secondaryCPI6;
			}
		}
		PartTargeterGuiRules[] partTargeters = GameApp.Rules.Game.GameGui.PartTargeters;
		foreach (PartTargeterGuiRules partTargeter in partTargeters)
		{
			CustomInput ci7 = new CustomInput(partTargeter.ShowWithShipCommands ? InputContexts.COMMAND : InputContexts.PARTS_CONTROL, partTargeter.DefaultHotkey);
			s_partTargeterHotkeys.Add(partTargeter.TargeterID, ci7);
			string primaryPath7 = "PartTargeters/" + partTargeter.TargeterID.ToString() + "/Primary";
			if (reader.TryReadFromPath<CustomInputInfo>(primaryPath7, out var primaryCPI7))
			{
				ci7.Primary = primaryCPI7;
			}
			string secondaryPath7 = "PartTargeters/" + partTargeter.TargeterID.ToString() + "/Secondary";
			if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath7, out var secondaryCPI7))
			{
				ci7.Secondary = secondaryCPI7;
			}
			if (partTargeter.HasCancelButton)
			{
				ci7 = new CustomInput(partTargeter.ShowWithShipCommands ? InputContexts.COMMAND : InputContexts.PARTS_CONTROL, partTargeter.DefaultCancelHotkey);
				s_partTargeterCancelHotkeys.Add(partTargeter.TargeterID, ci7);
				primaryPath7 = "PartTargeterCancels/" + partTargeter.TargeterID.ToString() + "/Primary";
				if (reader.TryReadFromPath<CustomInputInfo>(primaryPath7, out var cancelPrimaryCPI))
				{
					ci7.Primary = cancelPrimaryCPI;
				}
				secondaryPath7 = "PartTargeterCancels/" + partTargeter.TargeterID.ToString() + "/Secondary";
				if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath7, out var cancelSecondaryCPI))
				{
					ci7.Secondary = cancelSecondaryCPI;
				}
			}
		}
		PartToggleGuiRules[] partToggles = GameApp.Rules.Game.GameGui.PartToggles;
		foreach (PartToggleGuiRules partToggle in partToggles)
		{
			List<CustomInput> inputsForThisToggle = new List<CustomInput>();
			PartToggleChoice[] choices = partToggle.Choices;
			foreach (PartToggleChoice choice in choices)
			{
				if (choice.CreateHotkey)
				{
					CustomInput ci8 = new CustomInput(partToggle.ShowWithShipCommands ? InputContexts.COMMAND : InputContexts.PARTS_CONTROL, choice.DefaultHotkey);
					s_partToggleHotkeys.Add(choice.ChoiceID, ci8);
					inputsForThisToggle.Add(ci8);
					ci8.DontConflictWith = (CustomInput item) => inputsForThisToggle.Contains(item);
					string primaryPath8 = "PartToggles/" + choice.ChoiceID.ToString() + "/Primary";
					if (reader.TryReadFromPath<CustomInputInfo>(primaryPath8, out var primaryCPI8))
					{
						ci8.Primary = primaryCPI8;
					}
					string secondaryPath8 = "PartToggles/" + choice.ChoiceID.ToString() + "/Secondary";
					if (reader.TryReadFromPath<CustomInputInfo>(secondaryPath8, out var secondaryCPI8))
					{
						ci8.Secondary = secondaryCPI8;
					}
				}
			}
		}
	}

	/// <summary>
	/// Writes the game settings to the specified GenericSerialWriter.
	/// </summary>
	public static void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		Type[] nestedTypes = typeof(Inputs).GetNestedTypes();
		foreach (Type category in nestedTypes)
		{
			if (!Attribute.IsDefined(category, typeof(InputCategoryAttribute)))
			{
				continue;
			}
			FieldInfo[] fields = category.GetFields(BindingFlags.Static | BindingFlags.Public);
			foreach (FieldInfo fi in fields)
			{
				if (Attribute.IsDefined(fi, typeof(CustomInputAttribute)))
				{
					CustomInput ci = (CustomInput)fi.GetValue(null);
					if (!ci.PrimaryIsDefault)
					{
						string primaryPath = category.Name + "/" + fi.Name + "/Primary";
						writer.WriteToPath(primaryPath, ci.Primary, typeof(CustomInputInfo));
					}
					if (!ci.SecondaryIsDefault)
					{
						string secondaryPath = category.Name + "/" + fi.Name + "/Secondary";
						writer.WriteToPath(secondaryPath, ci.Secondary, typeof(CustomInputInfo));
					}
				}
				else
				{
					if (!Attribute.IsDefined(fi, typeof(CustomInputArrayAttribute)))
					{
						continue;
					}
					CustomInput[] array = (CustomInput[])fi.GetValue(null);
					for (int k = 0; k < array.Length; k++)
					{
						CustomInput ci2 = array[k];
						if (!ci2.PrimaryIsDefault)
						{
							string primaryPath2 = category.Name + "/i" + k + "/" + fi.Name + "/Primary";
							writer.WriteToPath(primaryPath2, ci2.Primary, typeof(CustomInputInfo));
						}
						if (!ci2.SecondaryIsDefault)
						{
							string secondaryPath2 = category.Name + "/i" + k + "/" + fi.Name + "/Secondary";
							writer.WriteToPath(secondaryPath2, ci2.Secondary, typeof(CustomInputInfo));
						}
					}
				}
			}
		}
		CustomInput value;
		foreach (KeyValuePair<string, CustomInput> s_brushHotkey in s_brushHotkeys)
		{
			s_brushHotkey.Deconstruct(out var key, out value);
			string id = key;
			CustomInput ci3 = value;
			if (!ci3.PrimaryIsDefault)
			{
				string primaryPath3 = "Brushes/" + id + "/Primary";
				writer.WriteToPath(primaryPath3, ci3.Primary, typeof(CustomInputInfo));
			}
			if (!ci3.SecondaryIsDefault)
			{
				string secondaryPath3 = "Brushes/" + id + "/Secondary";
				writer.WriteToPath(secondaryPath3, ci3.Secondary, typeof(CustomInputInfo));
			}
		}
		foreach (KeyValuePair<(ShipRules, string), CustomInput> s_partHotkey in s_partHotkeys)
		{
			s_partHotkey.Deconstruct(out var key2, out value);
			(ShipRules, string) tuple = key2;
			ShipRules ship = tuple.Item1;
			string part = tuple.Item2;
			CustomInput ci4 = value;
			string shipID = ship.ID.ToString().Replace(".", "___");
			string partID = part.Replace(".", "___");
			if (!ci4.PrimaryIsDefault)
			{
				string primaryPath4 = "Parts/" + shipID + "/" + partID + "/Primary";
				writer.WriteToPath(primaryPath4, ci4.Primary, typeof(CustomInputInfo));
			}
			if (!ci4.SecondaryIsDefault)
			{
				string secondaryPath4 = "Parts/" + shipID + "/" + partID + "/Secondary";
				writer.WriteToPath(secondaryPath4, ci4.Secondary, typeof(CustomInputInfo));
			}
		}
		foreach (KeyValuePair<ID<PartTriggerGuiRules>, CustomInput> s_partTriggerHotkey in s_partTriggerHotkeys)
		{
			s_partTriggerHotkey.Deconstruct(out var key3, out value);
			ID<PartTriggerGuiRules> id2 = key3;
			CustomInput ci5 = value;
			if (!ci5.PrimaryIsDefault)
			{
				string primaryPath5 = "PartTriggers/" + id2.ToString() + "/Primary";
				writer.WriteToPath(primaryPath5, ci5.Primary, typeof(CustomInputInfo));
			}
			if (!ci5.SecondaryIsDefault)
			{
				string secondaryPath5 = "PartTriggers/" + id2.ToString() + "/Secondary";
				writer.WriteToPath(secondaryPath5, ci5.Secondary, typeof(CustomInputInfo));
			}
		}
		ID<PartTargeterGuiRules> key4;
		foreach (KeyValuePair<ID<PartTargeterGuiRules>, CustomInput> s_partTargeterHotkey in s_partTargeterHotkeys)
		{
			s_partTargeterHotkey.Deconstruct(out key4, out value);
			ID<PartTargeterGuiRules> id3 = key4;
			CustomInput ci6 = value;
			if (!ci6.PrimaryIsDefault)
			{
				string primaryPath6 = "PartTargeters/" + id3.ToString() + "/Primary";
				writer.WriteToPath(primaryPath6, ci6.Primary, typeof(CustomInputInfo));
			}
			if (!ci6.SecondaryIsDefault)
			{
				string secondaryPath6 = "PartTargeters/" + id3.ToString() + "/Secondary";
				writer.WriteToPath(secondaryPath6, ci6.Secondary, typeof(CustomInputInfo));
			}
		}
		foreach (KeyValuePair<ID<PartTargeterGuiRules>, CustomInput> s_partTargeterCancelHotkey in s_partTargeterCancelHotkeys)
		{
			s_partTargeterCancelHotkey.Deconstruct(out key4, out value);
			ID<PartTargeterGuiRules> id4 = key4;
			CustomInput ci7 = value;
			if (!ci7.PrimaryIsDefault)
			{
				string primaryPath7 = "PartTargeterCancels/" + id4.ToString() + "/Primary";
				writer.WriteToPath(primaryPath7, ci7.Primary, typeof(CustomInputInfo));
			}
			if (!ci7.SecondaryIsDefault)
			{
				string secondaryPath7 = "PartTargeterCancels/" + id4.ToString() + "/Secondary";
				writer.WriteToPath(secondaryPath7, ci7.Secondary, typeof(CustomInputInfo));
			}
		}
		foreach (KeyValuePair<ID<PartToggleChoice>, CustomInput> s_partToggleHotkey in s_partToggleHotkeys)
		{
			s_partToggleHotkey.Deconstruct(out var key5, out value);
			ID<PartToggleChoice> id5 = key5;
			CustomInput ci8 = value;
			if (!ci8.PrimaryIsDefault)
			{
				string primaryPath8 = "PartToggles/" + id5.ToString() + "/Primary";
				writer.WriteToPath(primaryPath8, ci8.Primary, typeof(CustomInputInfo));
			}
			if (!ci8.SecondaryIsDefault)
			{
				string secondaryPath8 = "PartToggles/" + id5.ToString() + "/Secondary";
				writer.WriteToPath(secondaryPath8, ci8.Secondary, typeof(CustomInputInfo));
			}
		}
	}

	/// <summary>
	/// Returns the hotkey to select the specified brush.
	/// </summary>
	public static CustomInput GetBrushHotkey(BrushRules brush)
	{
		if (s_brushHotkeys.TryGetValue(brush.ID, out CustomInput ci))
		{
			return ci;
		}
		return None;
	}

	/// <summary>
	/// Returns the hotkey to select the specified part.
	/// </summary>
	public static CustomInput GetPartHotkey(PartRules part)
	{
		return GetPartOrDoorHotkey(part.ShipRules, part.ID.ToString());
	}

	/// <summary>
	/// Returns the hotkey to select the specified door.
	/// </summary>
	public static CustomInput GetDoorHotkey(DoorRules door)
	{
		return GetPartOrDoorHotkey(door.ShipRules, door.ID.ToString());
	}

	/// <summary>
	/// Returns the hotkey to select the specified part or door.
	/// </summary>
	public static CustomInput GetPartOrDoorHotkey(ShipRules shipRules, string id)
	{
		if (s_partHotkeys.TryGetValue((shipRules, id), out CustomInput ci))
		{
			return ci;
		}
		return None;
	}

	/// <summary>
	/// Returns the hotkey for the specified PartTriggerGuiRules.
	/// </summary>
	public static CustomInput GetPartTriggerHotkey(PartTriggerGuiRules trigger)
	{
		return s_partTriggerHotkeys[trigger.TriggerID];
	}

	/// <summary>
	/// Returns the hotkey for the specified part trigger ID.
	/// </summary>
	public static CustomInput GetPartTriggerHotkey(ID<PartTriggerGuiRules> triggerID)
	{
		return s_partTriggerHotkeys[triggerID];
	}

	/// <summary>
	/// Returns the hotkey for the specified PartTargeterGuiRules.
	/// </summary>
	public static CustomInput GetPartTargeterHotkey(PartTargeterGuiRules targeter)
	{
		return s_partTargeterHotkeys[targeter.TargeterID];
	}

	/// <summary>
	/// Returns the hotkey for the specified part targeter ID.
	/// </summary>
	public static CustomInput GetPartTargeterHotkey(ID<PartTargeterGuiRules> targeterID)
	{
		return s_partTargeterHotkeys[targeterID];
	}

	/// <summary>
	/// Returns the cancel hotkey for the specified PartTargeterGuiRules.
	/// </summary>
	public static CustomInput GetPartTargeterCancelHotkey(PartTargeterGuiRules targeter)
	{
		return s_partTargeterCancelHotkeys[targeter.TargeterID];
	}

	/// <summary>
	/// Returns the cancel hotkey for the specified part targeter ID.
	/// </summary>
	public static CustomInput GetPartTargeterCancelHotkey(ID<PartTargeterGuiRules> targeterID)
	{
		return s_partTargeterCancelHotkeys[targeterID];
	}

	/// <summary>
	/// Returns the hotkey for the specified PartToggleChoice.
	/// </summary>
	public static CustomInput GetPartToggleHotkey(PartToggleChoice toggleChoice)
	{
		return s_partToggleHotkeys[toggleChoice.ChoiceID];
	}

	/// <summary>
	/// Returns the hotkey for the specified part toggle choice ID.
	/// </summary>
	public static CustomInput GetPartToggleHotkey(ID<PartToggleChoice> choiceID)
	{
		return s_partToggleHotkeys[choiceID];
	}
}
