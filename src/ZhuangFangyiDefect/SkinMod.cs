using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace ZhuangFangyiDefect;

[ModInitializer("Init")]
public static class SkinMod
{
	public sealed class SkinConfig
	{
		public float Scale { get; init; } = 1f;

		public float OffsetX { get; init; }

		public float OffsetY { get; init; }

		public bool FlipH { get; init; }

		public int DisplayHeight { get; init; } = 245;

		public float MerchantDisplayHeight { get; init; } = 440f;

		public float RestSiteDisplayHeight { get; init; } = 690f;

		public Dictionary<string, string> CardImages { get; init; } = new Dictionary<string, string>();
	}

	public sealed class Clip
	{
		[JsonPropertyName("file")]
		public string? File { get; init; }

		[JsonPropertyName("cols")]
		public int Cols { get; init; } = 1;

		[JsonPropertyName("rows")]
		public int Rows { get; init; } = 1;

		[JsonPropertyName("frames")]
		public int Frames { get; init; } = 1;

		[JsonPropertyName("fps")]
		public double Fps { get; init; } = 12.0;

		[JsonPropertyName("frame_w")]
		public int FrameW { get; init; }

		[JsonPropertyName("frame_h")]
		public int FrameH { get; init; }

		[JsonPropertyName("loop")]
		public bool Loop { get; init; }

		public bool TrySize(Texture2D texture, out int width, out int height)
		{
			width = (height = 0);
			int cols = Cols;
			bool flag = ((cols < 1 || cols > 256) ? true : false);
			bool flag2 = flag;
			if (!flag2)
			{
				int rows = Rows;
				bool flag3 = ((rows < 1 || rows > 256) ? true : false);
				flag2 = flag3;
			}
			bool flag4 = flag2 || Frames < 1 || Frames > Cols * Rows || !double.IsFinite(Fps);
			if (!flag4)
			{
				double fps = Fps;
				bool flag3 = ((fps <= 0.0 || fps > 120.0) ? true : false);
				flag4 = flag3;
			}
			if (flag4)
			{
				return false;
			}
			width = ((FrameW == 0) ? (texture.GetWidth() / Cols) : FrameW);
			height = ((FrameH == 0) ? (texture.GetHeight() / Rows) : FrameH);
			if (width > 0 && height > 0 && (long)width * (long)Cols <= texture.GetWidth())
			{
				return (long)height * (long)Rows <= texture.GetHeight();
			}
			return false;
		}
	}

	private const string Tag = "ZhuangFangyiDefect";

	private static readonly string Folder = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()), "mods", "ZhuangFangyiDefect");

	private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

	private static readonly ConditionalWeakTable<LocTable, object> AppliedLocTables = new ConditionalWeakTable<LocTable, object>();

	private static readonly HashSet<string> ArchitectKeys = new HashSet<string>(StringComparer.Ordinal) { "THE_ARCHITECT.talk.DEFECT.0-0r.ancient", "THE_ARCHITECT.talk.DEFECT.0-1r.char", "THE_ARCHITECT.talk.DEFECT.0-2r.ancient", "THE_ARCHITECT.talk.DEFECT.1-0r.ancient", "THE_ARCHITECT.talk.DEFECT.1-1r.char", "THE_ARCHITECT.talk.DEFECT.1-2r.ancient" };

	private static readonly FieldInfo? OrbSpriteField = AccessTools.Field(typeof(NOrb), "_sprite");

	private static readonly FieldInfo? OrbCreatureField = AccessTools.Field(typeof(NOrbManager), "_creatureNode");

	private const string OrbArtNode = "ZhuangFangyiOrbArt";

	private const string RoomArtNode = "ZhuangFangyiRoomArt";

	private const string DefectMerchantScene = "res://scenes/merchant/characters/defect_merchant.tscn";

	private const string SmallIcon = "mowan.png";

	private const string SmallIconOutline = "mowan_outline.png";

	private const string GuzhouRelicIcon = "guzhou_relic_small.png";

	private const string GuzhouRelicOutline = "guzhou_relic_outline.png";

	private const string GuzhouRelicBigIcon = "guzhou_relic_large.png";

	private const string DefectOutlinePath = "res://images/ui/top_panel/character_icon_defect_outline.png";

	private static readonly FieldInfo? SelectRelicIconField = AccessTools.Field(typeof(NCharacterSelectScreen), "_relicIcon");

	private static readonly FieldInfo? SelectRelicOutlineField = AccessTools.Field(typeof(NCharacterSelectScreen), "_relicIconOutline");

	private static readonly HashSet<string> ShownOrbKinds = new HashSet<string>(StringComparer.Ordinal);

	private static readonly HashSet<string> ShownOrbTips = new HashSet<string>(StringComparer.Ordinal);

	private static readonly MethodInfo? HoverTipIconSetter = AccessTools.PropertySetter(typeof(HoverTip), "Icon");

	private static bool loggedOrbFailure;

	private static bool loggedRelicIcon;

	private static bool loggedTipFailure;

	private static readonly HashSet<string> IconPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "res://images/ui/top_panel/character_icon_defect.png", "res://images/packed/map/icons/map_marker_defect.png", "res://images/packed/common_ui/map/icons/map_marker_defect.png", "res://images/atlases/ui_atlas.sprites/map/icons/map_marker_defect.tres" };

	private static SkinConfig settings = new SkinConfig();

	private static Dictionary<string, Clip> clips = new Dictionary<string, Clip>(StringComparer.OrdinalIgnoreCase);

	private static Dictionary<string, string> characterText = new Dictionary<string, string>(StringComparer.Ordinal);

	private static Dictionary<string, string> architectText = new Dictionary<string, string>(StringComparer.Ordinal);

	private static Dictionary<string, Dictionary<string, string>> guzhouText = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

	private static readonly HashSet<string> GuzhouTables = new HashSet<string>(StringComparer.Ordinal) { "cards", "relics", "powers", "orbs", "static_hover_tips" };

	private static string? OrbArtFile(OrbModel? orb)
	{
		if (!(orb is LightningOrb))
		{
			if (!(orb is FrostOrb))
			{
				if (!(orb is DarkOrb))
				{
					if (!(orb is PlasmaOrb))
					{
						if (orb is GlassOrb)
						{
							return "glass_orb_zhuang_fangyi.png";
						}
						return null;
					}
					return "plasma_orb_zhuang_fangyi.png";
				}
				return "dark_orb_zhuang_fangyi.png";
			}
			return "frost_orb_zhuang_fangyi.png";
		}
		return "lightning_orb_zhuang_fangyi.png";
	}

	public static void Init()
	{
		ModConfig.Load();
		RitsuLibBridge.TryRegisterSettings();
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Expected O, but got Unknown
		settings = Load<SkinConfig>("skin_config.json") ?? new SkinConfig();
		clips = Load<Dictionary<string, Clip>>("anim_manifest.json") ?? new Dictionary<string, Clip>();
		Dictionary<string, string>? source = Load<Dictionary<string, string>>("characters.json") ?? new Dictionary<string, string>();
		characterText = source.Where((KeyValuePair<string, string> pair) => pair.Key.StartsWith("DEFECT.", StringComparison.Ordinal) && pair.Value != null).ToDictionary<KeyValuePair<string, string>, string, string>((KeyValuePair<string, string> pair) => pair.Key, (KeyValuePair<string, string> pair) => pair.Value, StringComparer.Ordinal);
		architectText = source.Where((KeyValuePair<string, string> pair) => ArchitectKeys.Contains(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value)).ToDictionary<KeyValuePair<string, string>, string, string>((KeyValuePair<string, string> pair) => pair.Key, (KeyValuePair<string, string> pair) => pair.Value, StringComparer.Ordinal);
		guzhouText = (Load<Dictionary<string, Dictionary<string, string>>>("guzhou_text_zhs.json") ?? new Dictionary<string, Dictionary<string, string>>()).Where(delegate(KeyValuePair<string, Dictionary<string, string>> pair)
		{
			if (GuzhouTables.Contains(pair.Key))
			{
				Dictionary<string, string> value = pair.Value;
				if (value != null)
				{
					return value.Count > 0;
				}
				return false;
			}
			return false;
		}).ToDictionary<KeyValuePair<string, Dictionary<string, string>>, string, Dictionary<string, string>>((KeyValuePair<string, Dictionary<string, string>> pair) => pair.Key, (KeyValuePair<string, Dictionary<string, string>> pair) => pair.Value, StringComparer.Ordinal);
		Harmony harmony = new Harmony("zhuangfangyi.defect.visuals");
		string[] array = new string[4] { "Init", "UnlockIfPossible", "DebugUnlock", "LockForAnimation" };
		foreach (string text in array)
		{
			Hook(harmony, AccessTools.Method(typeof(NCharacterSelectButton), text, (Type[])null, (Type[])null), "CharacterButtonUpdated");
		}
		Hook(harmony, AccessTools.Method(typeof(NCharacterSelectScreen), "SelectCharacter", new Type[1] { typeof(NCharacterSelectButton) }, (Type[])null), "CharacterSelected");
		Hook(harmony, AccessTools.PropertyGetter(typeof(CharacterModel), "Icon"), "CharacterIconCreated");
		Hook(harmony, AccessTools.Method(typeof(NCardLibrary), "_Ready", (Type[])null, (Type[])null), "CardLibraryReady");
		array = new string[3] { "IconTexture", "IconOutlineTexture", "MapMarker" };
		foreach (string text2 in array)
		{
			MethodInfo methodInfo = AccessTools.PropertyGetter(typeof(CharacterModel), text2);
			if (methodInfo?.ReturnType == typeof(Texture2D))
			{
				Hook(harmony, methodInfo, (text2 == "IconOutlineTexture") ? "CharacterIconOutline" : "CharacterIconTexture");
			}
		}
		MethodInfo methodInfo2 = AccessTools.Method(typeof(AssetCache), "GetTexture2D", new Type[1] { typeof(string) }, (Type[])null);
		if (methodInfo2?.ReturnType == typeof(Texture2D))
		{
			Hook(harmony, methodInfo2, "DefectTextureLookup", prefix: true);
		}
		array = new string[3] { "Icon", "IconOutline", "BigIcon" };
		foreach (string text3 in array)
		{
			Hook(harmony, AccessTools.PropertyGetter(typeof(RelicModel), text3), "GuzhouRelicTexture");
		}
		Hook(harmony, AccessTools.DeclaredMethod(typeof(NRelic), "Reload", Type.EmptyTypes, (Type[])null), "RelicViewReloaded");
		Hook(harmony, AccessTools.DeclaredMethod(typeof(NRelic), "_Ready", Type.EmptyTypes, (Type[])null), "RelicViewReloaded");
		Hook(harmony, AccessTools.DeclaredConstructor(typeof(HoverTip), new Type[2]
		{
			typeof(OrbModel),
			typeof(LocString)
		}, false), "OrbHoverTipCreated");
		Hook(harmony, AccessTools.DeclaredMethod(typeof(NHoverTipSet), "Init", new Type[2]
		{
			typeof(Control),
			typeof(IEnumerable<IHoverTip>)
		}, (Type[])null), "OrbHoverPanelReady");
		if ((object)OrbSpriteField != null && (object)OrbCreatureField != null)
		{
			Hook(harmony, AccessTools.Method(typeof(NOrb), "UpdateVisuals", new Type[1] { typeof(bool) }, (Type[])null), "OrbVisualsUpdated");
		}
		else
		{
			GD.PushWarning("[ZhuangFangyiDefect] Orb view layout unavailable; keeping original orbs.");
		}
		if (characterText.Count > 0 || architectText.Count > 0 || guzhouText.Count > 0)
		{
			Hook(harmony, AccessTools.Method(typeof(LocManager), "GetTable", new Type[1] { typeof(string) }, (Type[])null), "LocalizationTableLoaded");
		}
		Hook(harmony, AccessTools.Method(typeof(NCreature), "_Ready", (Type[])null, (Type[])null), "CreatureReady");
		Hook(harmony, AccessTools.Method(typeof(NCreature), "SetAnimationTrigger", (Type[])null, (Type[])null), "AnimationTriggered");
		Hook(harmony, AccessTools.DeclaredMethod(typeof(NRestSiteCharacter), "_Ready", Type.EmptyTypes, (Type[])null), "RestSiteCharacterReady");
		Hook(harmony, AccessTools.DeclaredMethod(typeof(NMerchantCharacter), "_Ready", Type.EmptyTypes, (Type[])null), "MerchantCharacterReady");
		Dictionary<string, string> cardImages = settings.CardImages;
		if (cardImages != null && cardImages.Count > 0)
		{
			array = new string[2] { "Portrait", "BigPortrait" };
			foreach (string text4 in array)
			{
				MethodInfo methodInfo3 = AccessTools.PropertyGetter(typeof(CardModel), text4);
				if (methodInfo3?.ReturnType == typeof(Texture2D))
				{
					Hook(harmony, methodInfo3, "CardPortrait", prefix: true);
					continue;
				}
				GD.PushWarning($"[{"ZhuangFangyiDefect"}] No compatible texture getter: {text4}.");
			}
		}
		GD.Print("[ZhuangFangyiDefect] Initialized.");
	}

	public static void OrbHoverTipCreated(ref HoverTip __instance, OrbModel __0)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			string text = OrbArtFile(__0);
			if (text == null || (object)HoverTipIconSetter == null)
			{
				return;
			}
			Texture2D texture = GetTexture(text);
			if (texture != null)
			{
				object obj = __instance;
				HoverTipIconSetter.Invoke(obj, new object[1] { texture });
				__instance = (HoverTip)obj;
				if (ShownOrbTips.Add(text))
				{
					GD.Print($"[{"ZhuangFangyiDefect"}] Orb hover icon applied: {text}.");
				}
			}
		}
		catch (Exception ex)
		{
			if (!loggedTipFailure)
			{
				loggedTipFailure = true;
				GD.PushWarning("[ZhuangFangyiDefect] Orb hover icon: " + ex.Message);
			}
		}
	}

	public static void OrbHoverPanelReady(NHoverTipSet __instance, Control __0, VFlowContainer ____textHoverTipContainer)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		try
		{
			Node parent = ((Node)__0).GetParent();
			NOrb val = (NOrb)(object)((parent is NOrb) ? parent : null);
			if (val == null)
			{
				return;
			}
			OrbModel model = val.Model;
			if (model == null)
			{
				return;
			}
			string text = OrbArtFile(model);
			if (text == null)
			{
				return;
			}
			Texture2D texture = GetTexture(text);
			if (texture == null)
			{
				return;
			}
			foreach (Node child in ((Node)____textHoverTipContainer).GetChildren(false))
			{
				if (child.SceneFilePath != "res://scenes/ui/hover_tip.tscn")
				{
					continue;
				}
				TextureRect nodeOrNull = child.GetNodeOrNull<TextureRect>("%Icon");
				if (nodeOrNull != null)
				{
					nodeOrNull.Texture = texture;
					if (ShownOrbTips.Add(text))
					{
						GD.Print($"[{"ZhuangFangyiDefect"}] Orb hover panel icon set: {text}.");
					}
					break;
				}
			}
		}
		catch (Exception ex)
		{
			if (!loggedTipFailure)
			{
				loggedTipFailure = true;
				GD.PushWarning("[ZhuangFangyiDefect] Orb hover panel: " + ex.Message);
			}
		}
	}

	public static void LocalizationTableLoaded(LocManager __instance, string __0, LocTable __result)
	{
		Dictionary<string, string> dictionary = ((__0 == "characters") ? characterText : ((!(__0 == "ancients")) ? ((!(__instance.Language == "zhs")) ? null : guzhouText.GetValueOrDefault(__0)) : architectText));
		Dictionary<string, string> dictionary2 = dictionary;
		if (dictionary2 == null || dictionary2.Count <= 0 || __result == null)
		{
			return;
		}
		try
		{
			lock (AppliedLocTables)
			{
				if (!AppliedLocTables.TryGetValue(__result, out object _))
				{
					__result.MergeWith(dictionary2);
					AppliedLocTables.Add(__result, new object());
				}
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning($"[{"ZhuangFangyiDefect"}] Localization table {__0}: {ex.Message}");
		}
	}

	public static void GuzhouRelicTexture(RelicModel __instance, MethodBase __originalMethod, ref Texture2D __result)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		if (!string.Equals(((AbstractModel)__instance).Id.Entry, "CRACKED_CORE", StringComparison.Ordinal))
		{
			return;
		}
		try
		{
			Texture2D texture = GetTexture(__originalMethod.Name switch
			{
				"get_Icon" => "guzhou_relic_small.png",
				"get_IconOutline" => "guzhou_relic_outline.png",
				"get_BigIcon" => "guzhou_relic_large.png",
				_ => null,
			});
			if (texture != null)
			{
				__result = texture;
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Guzhou relic texture: " + ex.Message);
		}
	}

	public static void RelicViewReloaded(NRelic __instance, RelicModel? ____model)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		try
		{
			if (!string.Equals((____model != null) ? ((AbstractModel)____model).Id.Entry : null, "CRACKED_CORE", StringComparison.Ordinal))
			{
				return;
			}
			TextureRect icon = __instance.Icon;
			if (icon == null)
			{
				return;
			}
			TextureRect outline = __instance.Outline;
			if (outline == null)
			{
				return;
			}
			Texture2D texture = GetTexture(((CanvasItem)outline).Visible ? "guzhou_relic_small.png" : "guzhou_relic_large.png");
			if (texture == null)
			{
				return;
			}
			icon.Texture = texture;
			if (((CanvasItem)outline).Visible)
			{
				Texture2D texture2 = GetTexture("guzhou_relic_outline.png");
				if (texture2 != null)
				{
					outline.Texture = texture2;
				}
			}
			if (!loggedRelicIcon)
			{
				loggedRelicIcon = true;
				GD.Print("[ZhuangFangyiDefect] Cracked Core relic control icon set.");
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Cracked Core relic control: " + ex.Message);
		}
	}

	public static bool DefectTextureLookup(string __0, ref Texture2D __result)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return true;
		}
		try
		{
			string text = (IconPaths.Contains(__0) ? "mowan.png" : (string.Equals(__0, "res://images/ui/top_panel/character_icon_defect_outline.png", StringComparison.OrdinalIgnoreCase) ? "mowan_outline.png" : null));
			if (text != null)
			{
				Texture2D texture = GetTexture(text);
				if (texture != null)
				{
					__result = texture;
					return false;
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Icon texture lookup: " + ex.Message);
			return true;
		}
	}

	public static void CharacterIconTexture(CharacterModel __instance, ref Texture2D __result)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		try
		{
			if (__instance is Defect)
			{
				Texture2D texture = GetTexture("mowan.png");
				if (texture != null)
				{
					__result = texture;
				}
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Character icon: " + ex.Message);
		}
	}

	public static void CharacterIconOutline(CharacterModel __instance, ref Texture2D __result)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		try
		{
			if (__instance is Defect)
			{
				Texture2D texture = GetTexture("mowan_outline.png");
				if (texture != null)
				{
					__result = texture;
				}
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Character icon outline: " + ex.Message);
		}
	}

	public static void CharacterIconCreated(CharacterModel __instance, Control __result)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		try
		{
			if (!(__instance is Defect))
			{
				return;
			}
			TextureRect val = (TextureRect)(object)((__result is TextureRect) ? __result : null);
			if (val != null)
			{
				Texture2D texture = GetTexture("mowan.png");
				if (texture != null)
				{
					val.Texture = texture;
				}
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Character icon scene: " + ex.Message);
		}
	}

	public static void CardLibraryReady(NCardLibrary __instance)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		try
		{
			Texture2D texture = GetTexture("mowan.png");
			if (texture != null)
			{
				TextureRect nodeOrNull = ((Node)__instance).GetNodeOrNull<TextureRect>("Sidebar/MarginContainer/TopVBox/PoolFilters/DefectPool/Image");
				if (nodeOrNull != null)
				{
					nodeOrNull.Texture = texture;
				}
				TextureRect nodeOrNull2 = ((Node)__instance).GetNodeOrNull<TextureRect>("Sidebar/MarginContainer/TopVBox/PoolFilters/DefectPool/Image/Shadow");
				if (nodeOrNull2 != null)
				{
					nodeOrNull2.Texture = texture;
				}
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Card library icon: " + ex.Message);
		}
	}

	public static void CharacterButtonUpdated(NCharacterSelectButton __instance)
	{
		if (!ModConfig.ReplaceCharacterArt)
		{
			return;
		}
		try
		{
			if (__instance.IsRandom || !(__instance.Character is Defect))
			{
				return;
			}
			Texture2D texture = GetTexture(__instance.IsLocked ? "mowan.png" : "char_select_zhuang_fangyi.png");
			if (texture != null)
			{
				object? obj = AccessTools.Field(typeof(NCharacterSelectButton), "_icon")?.GetValue(__instance);
				TextureRect val = (TextureRect)((obj is TextureRect) ? obj : null);
				if (val != null)
				{
					val.Texture = texture;
				}
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Character button: " + ex.Message);
		}
	}

	public static void OrbVisualsUpdated(NOrb __instance)
	{
		if (!ModConfig.ReplaceIcons)
		{
			return;
		}
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Expected O, but got Unknown
		try
		{
			string text = OrbArtFile(__instance.Model);
			if (text == null)
			{
				return;
			}
			object? obj = OrbSpriteField?.GetValue(__instance);
			Node2D val = (Node2D)((obj is Node2D) ? obj : null);
			if (val == null || !GodotObject.IsInstanceValid((GodotObject)(object)val) || ((GodotObject)val).IsQueuedForDeletion())
			{
				return;
			}
			Node parent = ((Node)__instance).GetParent();
			while (parent != null && !(parent is NOrbManager))
			{
				parent = parent.GetParent();
			}
			NOrbManager val2 = (NOrbManager)(object)((parent is NOrbManager) ? parent : null);
			if (val2 == null)
			{
				return;
			}
			object? obj2 = OrbCreatureField?.GetValue(val2);
			NCreature val3 = (NCreature)((obj2 is NCreature) ? obj2 : null);
			if (val3 == null)
			{
				return;
			}
			Player player = val3.Entity.Player;
			if (!(((player != null) ? player.Character : null) is Defect) || ((Node)val).GetNodeOrNull<Sprite2D>("ZhuangFangyiOrbArt") != null)
			{
				return;
			}
			CanvasItem nodeOrNull = ((Node)val).GetNodeOrNull<CanvasItem>("SpineSkeleton");
			if (nodeOrNull == null)
			{
				return;
			}
			Texture2D texture = GetTexture(text);
			if (texture == null)
			{
				return;
			}
			float num = 44f / (float)texture.GetWidth();
			Sprite2D val4 = new Sprite2D
			{
				Name = "ZhuangFangyiOrbArt",
				Texture = texture,
				Scale = new Vector2(num, num)
			};
			((Node)val).AddChild((Node)(object)val4, false, (Node.InternalMode)0);
			if ((object)((Node)val4).GetParent() != val)
			{
				((Node)val4).QueueFree();
				return;
			}
			((Node)val).MoveChild((Node)(object)val4, ((Node)nodeOrNull).GetIndex(false) + 1);
			nodeOrNull.Hide();
			if (ShownOrbKinds.Add(text))
			{
				GD.Print($"[{"ZhuangFangyiDefect"}] Orb art attached: {text}.");
			}
		}
		catch (Exception ex)
		{
			if (!loggedOrbFailure)
			{
				loggedOrbFailure = true;
				GD.PushWarning("[ZhuangFangyiDefect] Orb art: " + ex.Message);
			}
		}
	}

	public static void RestSiteCharacterReady(NRestSiteCharacter __instance)
	{
		if (!ModConfig.ReplaceCharacterArt)
		{
			return;
		}
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Player player = __instance.Player;
			if (((player != null) ? player.Character : null) is Defect)
			{
				AttachRoomArt((Node2D)(object)__instance, "campfire_zhuang_fangyi_rest_site.png", settings.RestSiteDisplayHeight * ModConfig.ScaleFactor, new Vector2(0f, -180f), 473f, 455f, 777f);
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Rest-site art: " + ex.Message);
		}
	}

	public static void MerchantCharacterReady(NMerchantCharacter __instance)
	{
		if (!ModConfig.ReplaceCharacterArt)
		{
			return;
		}
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (string.Equals(((Node)__instance).SceneFilePath, "res://scenes/merchant/characters/defect_merchant.tscn", StringComparison.Ordinal))
			{
				AttachRoomArt((Node2D)(object)__instance, "merchant_zhuang_fangyi_standing_1024.png", settings.MerchantDisplayHeight * ModConfig.ScaleFactor, Vector2.Zero, 635f, 1009f);
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Merchant-room art: " + ex.Message);
		}
	}

	private static void AttachRoomArt(Node2D host, string file, float height, Vector2 correction, float pivotX, float pivotY, float? referenceHeight = null)
	{
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Expected O, but got Unknown
		if (((Node)host).GetNodeOrNull<Sprite2D>("ZhuangFangyiRoomArt") != null)
		{
			return;
		}
		Node2D nodeOrNull = ((Node)host).GetNodeOrNull<Node2D>("SpineSprite");
		if (nodeOrNull != null)
		{
			Texture2D texture = GetTexture(file);
			if (texture != null)
			{
				Image image = texture.GetImage();
				try
				{
					Rect2I usedRect = image.GetUsedRect();
					if (usedRect.Size.Y <= 0 || usedRect.Size.X <= 0)
					{
						return;
					}
					float num = (float.IsFinite(height) ? Math.Clamp(height, 32f, 1200f) : ((float)usedRect.Size.Y)) / (referenceHeight ?? ((float)usedRect.Size.Y));
					Sprite2D val = new Sprite2D
					{
						Name = "ZhuangFangyiRoomArt",
						Texture = texture,
						Centered = false,
						Offset = new Vector2(0f - pivotX, 0f - pivotY),
						Position = nodeOrNull.Position + correction,
						Scale = new Vector2(num, num),
						ZIndex = ((CanvasItem)nodeOrNull).ZIndex,
						ZAsRelative = ((CanvasItem)nodeOrNull).ZAsRelative,
						Modulate = ((CanvasItem)nodeOrNull).Modulate
					};
					try
					{
						((Node)host).AddChild((Node)(object)val, false, (Node.InternalMode)0);
						if ((object)((Node)val).GetParent() != host)
						{
							((Node)val).QueueFree();
							return;
						}
						((Node)host).MoveChild((Node)(object)val, ((Node)nodeOrNull).GetIndex(false) + 1);
					}
					catch
					{
						((Node)val).QueueFree();
						throw;
					}
					((CanvasItem)nodeOrNull).Hide();
					GD.Print($"[{"ZhuangFangyiDefect"}] Room art attached: {file}.");
					return;
				}
				finally
				{
					((IDisposable)image)?.Dispose();
				}
			}
		}
		GD.PushWarning($"[{"ZhuangFangyiDefect"}] Missing {file} or the original room body; keeping original art.");
	}

	public static void CharacterSelected(NCharacterSelectScreen __instance, NCharacterSelectButton __0)
	{
		if (!ModConfig.ReplaceCharacterArt)
		{
			return;
		}
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Expected O, but got Unknown
		try
		{
			if (__0.IsRandom || __0.IsLocked || !(__0.Character is Defect))
			{
				return;
			}
			object? obj = SelectRelicIconField?.GetValue(__instance);
			TextureRect val = (TextureRect)((obj is TextureRect) ? obj : null);
			if (val != null)
			{
				Texture2D texture = GetTexture("guzhou_relic_small.png");
				if (texture != null)
				{
					val.Texture = texture;
				}
			}
			object? obj2 = SelectRelicOutlineField?.GetValue(__instance);
			TextureRect val2 = (TextureRect)((obj2 is TextureRect) ? obj2 : null);
			if (val2 != null)
			{
				Texture2D texture2 = GetTexture("guzhou_relic_outline.png");
				if (texture2 != null)
				{
					val2.Texture = texture2;
				}
			}
			CharacterButtonUpdated(__0);
			Texture2D texture3 = GetTexture("characterselect_zhuang_fangyi.png");
			if (texture3 == null)
			{
				return;
			}
			Control nodeOrNull = ((Node)__instance).GetNodeOrNull<Control>("AnimatedBg");
			if (nodeOrNull == null)
			{
				return;
			}
			Godot.Collections.Array<Node> children = ((Node)nodeOrNull).GetChildren(false);
			TextureRect val3 = new TextureRect
			{
				Name = "ZhuangFangyiSelectArt",
				Texture = texture3,
				ExpandMode = (TextureRect.ExpandModeEnum)1,
				StretchMode = (TextureRect.StretchModeEnum)6,
				MouseFilter = (Control.MouseFilterEnum)2,
				FocusMode = (Control.FocusModeEnum)0
			};
			((Node)nodeOrNull).AddChild((Node)(object)val3, false, (Node.InternalMode)0);
			((Control)val3).SetAnchorsAndOffsetsPreset((Control.LayoutPreset)15, (Control.LayoutPresetMode)0, 0);
			foreach (Node item in children)
			{
				CanvasItem val4 = (CanvasItem)(object)((item is CanvasItem) ? item : null);
				if (val4 != null)
				{
					val4.Hide();
				}
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Character select background: " + ex.Message);
		}
	}

	private static void Hook(Harmony harmony, MethodBase? target, string handler, bool prefix = false)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected O, but got Unknown
		if ((object)target == null)
		{
			GD.PushWarning($"[{"ZhuangFangyiDefect"}] No target for {handler}.");
			return;
		}
		try
		{
			HarmonyMethod val = new HarmonyMethod(typeof(SkinMod), handler, (Type[])null);
			harmony.Patch(target, prefix ? val : null, prefix ? null : val, (HarmonyMethod)null, (HarmonyMethod)null);
			GD.Print($"[{"ZhuangFangyiDefect"}] Hooked {target.DeclaringType?.Name}.{target.Name}.");
		}
		catch (Exception ex)
		{
			GD.PushWarning($"[{"ZhuangFangyiDefect"}] Could not hook {handler}: {ex.Message}");
		}
	}

	private static T? Load<T>(string file) where T : class
	{
		try
		{
			string path = "res://" + file;
			if (!Godot.FileAccess.FileExists(path))
			{
				return null;
			}
			using Godot.FileAccess fa = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
			return JsonSerializer.Deserialize<T>(fa.GetAsText());
		}
		catch (Exception ex)
		{
			GD.PushWarning($"[{"ZhuangFangyiDefect"}] {file}: {ex.Message}");
			return null;
		}
	}

	private static Texture2D? GetTexture(string? file)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected O, but got Unknown
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrWhiteSpace(file) || Path.GetFileName(file) != file || !file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		if (Textures.TryGetValue(file, out Texture2D value))
		{
			return value;
		}
		string text = "res://assets/" + file;
		if (!Godot.FileAccess.FileExists(text))
		{
			return null;
		}
		Image val = new Image();
		try
		{
			if ((int)val.Load(text) != 0 || val.IsEmpty())
			{
				GD.PushWarning($"[{"ZhuangFangyiDefect"}] Cannot load {file}; retaining original art.");
				return null;
			}
			return Textures[file] = (Texture2D)(object)ImageTexture.CreateFromImage(val);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public static bool CardPortrait(CardModel __instance, ref Texture2D __result)
	{
		if (!ModConfig.ReplaceCardArt)
		{
			return true;
		}
		try
		{
			if (settings.CardImages != null && settings.CardImages.TryGetValue(((object)__instance).GetType().Name, out string value))
			{
				Texture2D texture = GetTexture(value);
				if (texture != null)
				{
					__result = texture;
					return false;
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Card art: " + ex.Message);
			return true;
		}
	}

	public static void CreatureReady(NCreature __instance)
	{
		if (!ModConfig.ReplaceCharacterArt)
		{
			return;
		}
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Expected O, but got Unknown
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Expected O, but got Unknown
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_0296: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c7: Expected O, but got Unknown
		AnimatedSprite2D sprite = null;
		CanvasItem val = null;
		bool flag = false;
		try
		{
			Player player = __instance.Entity.Player;
			if (!(((player != null) ? player.Character : null) is Defect))
			{
				return;
			}
			NCreatureVisuals visuals = __instance.Visuals;
			val = ((Node)visuals).GetNodeOrNull<CanvasItem>("%Visuals");
			if (val != null && (object)val != visuals)
			{
				Node parent = ((Node)val).GetParent();
				Node2D val2 = (Node2D)(object)((parent is Node2D) ? parent : null);
				if (val2 != null)
				{
					if (((Node)visuals).GetNodeOrNull<AnimatedSprite2D>("%FangyiArt") != null)
					{
						return;
					}
					SpriteFrames val3 = new SpriteFrames();
					if (val3.HasAnimation("default"))
					{
						val3.RemoveAnimation("default");
					}
					Rect2 region = default(Rect2);
					foreach (KeyValuePair<string, Clip> clip2 in clips)
					{
						clip2.Deconstruct(out var key, out var value);
						string text = key;
						Clip clip = value;
						Texture2D texture = GetTexture(clip.File);
						if (texture != null && clip.TrySize(texture, out var width, out var height))
						{
							val3.AddAnimation(text);
							val3.SetAnimationSpeed(text, clip.Fps);
							val3.SetAnimationLoop(text, clip.Loop);
							for (int i = 0; i < clip.Frames; i++)
							{
								region = new Rect2((float)(i % clip.Cols * width), (float)(i / clip.Cols * height), (float)width, (float)height);
								val3.AddFrame(text, (Texture2D)new AtlasTexture
								{
									Atlas = texture,
									Region = region,
									FilterClip = true
								}, 1f, -1);
							}
						}
					}
					if (!val3.HasAnimation("idle"))
					{
						return;
					}
					Texture2D frameTexture = val3.GetFrameTexture("idle", 0);
					float num = (float)Math.Clamp(settings.DisplayHeight, 32, 1200) / (float)frameTexture.GetHeight() * Math.Clamp(settings.Scale, 0.1f, 5f) * ModConfig.ScaleFactor;
					AnimatedSprite2D val4 = new AnimatedSprite2D
					{
						Name = "FangyiArt",
						SpriteFrames = val3,
						FlipH = settings.FlipH
					};
					Node2D val5 = (Node2D)(object)((val is Node2D) ? val : null);
					((Node2D)val4).Position = ((val5 != null) ? val5.Position : Vector2.Zero) + new Vector2(settings.OffsetX, settings.OffsetY);
					((Node2D)val4).Scale = new Vector2(num, num);
					val4.Centered = false;
					((CanvasItem)val4).ZIndex = val.ZIndex;
					sprite = val4;
					sprite.FrameChanged += delegate
					{
						AlignFrame(sprite);
					};
					sprite.AnimationChanged += delegate
					{
						AlignFrame(sprite);
					};
					sprite.AnimationFinished += delegate
					{
						if (sprite.Animation != "die")
						{
							sprite.Play("idle", 1f, false);
						}
					};
					((Node)val2).AddChild((Node)(object)sprite, false, (Node.InternalMode)0);
					((Node)sprite).Owner = (Node)(object)visuals;
					((Node)sprite).UniqueNameInOwner = true;
					sprite.Play("idle", 1f, false);
					AlignFrame(sprite);
					flag = val.Visible;
					val.Hide();
					GD.Print("[ZhuangFangyiDefect] Defect battle sprite attached.");
					return;
				}
			}
			GD.PushWarning("[ZhuangFangyiDefect] Defect body not found; retaining original art.");
		}
		catch (Exception ex)
		{
			AnimatedSprite2D obj = sprite;
			if (((obj != null) ? ((Node)obj).GetParent() : null) != null)
			{
				((Node)sprite).QueueFree();
			}
			if (flag && val != null)
			{
				val.Show();
			}
			GD.PushWarning("[ZhuangFangyiDefect] Battle art: " + ex.Message);
		}
	}

	private static void AlignFrame(AnimatedSprite2D sprite)
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		SpriteFrames spriteFrames = sprite.SpriteFrames;
		if (spriteFrames != null && spriteFrames.HasAnimation(sprite.Animation) && sprite.Frame < spriteFrames.GetFrameCount(sprite.Animation))
		{
			Texture2D frameTexture = spriteFrames.GetFrameTexture(sprite.Animation, sprite.Frame);
			sprite.Offset = new Vector2((float)(-frameTexture.GetWidth()) / 2f, (float)(-frameTexture.GetHeight()));
		}
	}

	public static void AnimationTriggered(NCreature __instance, object[] __args)
	{
		try
		{
			NCreatureVisuals visuals = __instance.Visuals;
			AnimatedSprite2D val = ((visuals != null) ? ((Node)visuals).GetNodeOrNull<AnimatedSprite2D>("%FangyiArt") : null);
			if (val != null)
			{
				string text;
				switch (__args.FirstOrDefault()?.ToString()?.ToLowerInvariant())
				{
				case "idle":
				case "relaxed":
					text = "idle";
					break;
				case "hurt":
				case "hit":
					text = "hit";
					break;
				case "attack":
					text = "attack";
					break;
				case "cast":
					text = "cast";
					break;
				case "dead":
				case "die":
				case "death":
					text = "die";
					break;
				default:
					text = null;
					break;
				}
				string text2 = text;
				if (text2 != null && val.SpriteFrames.HasAnimation(text2))
				{
					val.Stop();
					val.Play(text2, 1f, false);
				}
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Animation: " + ex.Message);
		}
	}
}
