using System;
using System.Reflection;
using Godot;
using STS2RitsuLib;
using STS2RitsuLib.Settings;

namespace ZhuangFangyiDefect;

/// <summary>
/// RitsuLib 接入层。所有对 RitsuLib 的强类型调用都集中在这个文件里。
///
/// 两个必须处理的情况：
/// 1. 玩家没装 RitsuLib：程序集缺失，RegisterCore 解析失败会被 try 捕获，MOD 其余部分照常工作。
/// 2. RitsuLib 比本 MOD 后加载：MOD 的初始化顺序是固定的，本 MOD 排在第 4 位左右，
///    RitsuLib 的加载器排在它后面，所以 Init 时框架还不存在。这里用延迟重试轮询，
///    直到框架可用再注册，玩家无感知。
/// </summary>
public static class RitsuLibBridge
{
	private const string ModId = "ZhuangFangyiDefect";

	private const int MaxRetryFrames = 900;

	private static int retryFrames;

	private static bool gaveUp;

	public static bool Available { get; private set; }

	public static bool SettingsRegistered { get; private set; }

	/// <summary>Init 里调用一次，注册失败会自动挂延迟重试。</summary>
	public static void TryRegisterSettings()
	{
		if (TryRegisterOnce())
		{
			return;
		}
		ArmRetry();
	}

	private static bool TryRegisterOnce()
	{
		if (SettingsRegistered)
		{
			return true;
		}
		try
		{
			if (FindFrameworkType() == null)
			{
				return false;
			}
			RegisterCore();
			return SettingsRegistered;
		}
		catch (TypeLoadException)
		{
			gaveUp = true;
			GD.Print("[ZhuangFangyiDefect] RitsuLib 类型不可用，跳过设置页注册，使用默认配置。");
			return true;
		}
		catch (Exception ex)
		{
			gaveUp = true;
			GD.PushWarning("[ZhuangFangyiDefect] 注册 RitsuLib 设置页失败：" + ex.Message);
			return true;
		}
	}

	private static void ArmRetry()
	{
		if (gaveUp)
		{
			return;
		}
		try
		{
			Callable.From(RetryStep).CallDeferred();
		}
		catch (Exception ex)
		{
			gaveUp = true;
			GD.PushWarning("[ZhuangFangyiDefect] 设置页延迟注册失败：" + ex.Message);
		}
	}

	private static void RetryStep()
	{
		if (TryRegisterOnce())
		{
			return;
		}
		if (++retryFrames > MaxRetryFrames)
		{
			gaveUp = true;
			GD.Print("[ZhuangFangyiDefect] 未检测到可用的 RitsuLib，跳过设置页注册，使用默认配置。");
			return;
		}
		Callable.From(RetryStep).CallDeferred();
	}

	/// <summary>
	/// 只在已经加载的程序集里找，避免按名字加载时去游戏根目录找不到 workshop 里的 dll。
	/// </summary>
	private static Type FindFrameworkType()
	{
		foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
		{
			try
			{
				Type type = assembly.GetType("STS2RitsuLib.RitsuLibFramework", false);
				if (type != null)
				{
					return type;
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private static void RegisterCore()
	{
		if (!RitsuLibFramework.IsActive)
		{
			return;
		}
		Available = true;
		RitsuLibFramework.RegisterModSettings(ModId, BuildPage, "main");
		RitsuLibFramework.RegisterModSettingsSidebarOrder(ModId, 130);
		SettingsRegistered = true;
		GD.Print("[ZhuangFangyiDefect] RitsuLib 设置页注册成功。");
	}

	private static void BuildPage(ModSettingsPageBuilder page)
	{
		page.WithTitle(ModSettingsText.Literal("庄方宜 · 设置"));
		page.WithModDisplayName(ModSettingsText.Literal("庄方宜替换故障机器人"));
		page.WithDescription(ModSettingsText.Literal("只影响外观，不改变玩法。开关立即写入配置文件，重进战斗或重新打开界面后生效。"));
		page.WithSortOrder(90);

		page.AddSection("art", delegate(ModSettingsSectionBuilder section)
		{
			section.WithTitle(ModSettingsText.Literal("外观替换"));
			section.WithDescription(ModSettingsText.Literal("关掉某一项即恢复该部分的原版资源。"));
			section.Collapsible(false);

			section.AddToggle(
				"card_art",
				ModSettingsText.Literal("卡面立绘"),
				Bind(nameof(ModConfigData.ReplaceCardArt), () => ModConfig.ReplaceCardArt, delegate(bool v) { ModConfig.Data.ReplaceCardArt = v; }),
				ModSettingsText.Literal("关闭后全部卡面恢复原版。"),
				null);

			section.AddToggle(
				"character_art",
				ModSettingsText.Literal("角色立绘"),
				Bind(nameof(ModConfigData.ReplaceCharacterArt), () => ModConfig.ReplaceCharacterArt, delegate(bool v) { ModConfig.Data.ReplaceCharacterArt = v; }),
				ModSettingsText.Literal("关闭后选人、战斗、营地、商店恢复原版形象。"),
				null);

			section.AddToggle(
				"icons",
				ModSettingsText.Literal("图标与界面"),
				Bind(nameof(ModConfigData.ReplaceIcons), () => ModConfig.ReplaceIcons, delegate(bool v) { ModConfig.Data.ReplaceIcons = v; }),
				ModSettingsText.Literal("关闭后角色图标、地图标记、遗物图标、能量球恢复原版。"),
				null);
		});

		page.AddSection("tuning", delegate(ModSettingsSectionBuilder section)
		{
			section.WithTitle(ModSettingsText.Literal("显示微调"));
			section.WithDescription(ModSettingsText.Literal("调整立绘大小，改完回主菜单再进一次生效。"));
			section.Collapsible(true);

			section.AddSlider(
				"sprite_scale",
				ModSettingsText.Literal("立绘缩放"),
				Bind(nameof(ModConfigData.SpriteScale), () => ModConfig.Data.SpriteScale, delegate(double v) { ModConfig.Data.SpriteScale = v; }),
				0.5,
				2.0,
				0.05,
				delegate(double v) { return string.Format("{0:0.00}x", v); },
				ModSettingsText.Literal("同时作用于战斗、营地、商店立绘。默认 1.00x。"));
		});
	}

	/// <summary>
	/// 生成一个和 MOD 自己配置双向绑定的控件值。读走 getter，写走 setter，
	/// 最后一个参数是保存回调，控件改动后落盘。
	/// </summary>
	private static IModSettingsValueBinding<T> Bind<T>(string dataKey, Func<T> getter, Action<T> setter)
	{
		return ModSettingsBindings.Callback<T>(ModId, dataKey, getter, setter, ModConfig.Save);
	}
}