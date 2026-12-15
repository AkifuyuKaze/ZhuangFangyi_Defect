using System;
using System.IO;
using System.Text.Json;
using Godot;

namespace ZhuangFangyiDefect;

/// <summary>
/// 玩家可调的配置。字段保持 public get/set，RitsuLib 的设置页会直接读写它们。
/// 没有安装 RitsuLib 时，这些值就是默认值，MOD 按全开工作。
/// </summary>
public sealed class ModConfigData
{
	/// <summary>是否替换卡面立绘。</summary>
	public bool ReplaceCardArt { get; set; } = true;

	/// <summary>是否替换角色立绘（选人、战斗、营地、商店）。</summary>
	public bool ReplaceCharacterArt { get; set; } = true;

	/// <summary>是否替换图标与 UI（角色图标、地图标记、遗物图标、能量球）。</summary>
	public bool ReplaceIcons { get; set; } = true;

	/// <summary>立绘缩放系数，0.5 ~ 2.0。</summary>
	public double SpriteScale { get; set; } = 1.0;
}

/// <summary>
/// 配置读写门面。MOD 里所有判断都从这里取值，不直接碰文件。
/// </summary>
public static class ModConfig
{
	private const string FileName = "zhuangfangyi_defect_config.json";

	private static ModConfigData data = new ModConfigData();

	public static ModConfigData Data => data;

	public static bool ReplaceCardArt => data.ReplaceCardArt;

	public static bool ReplaceCharacterArt => data.ReplaceCharacterArt;

	public static bool ReplaceIcons => data.ReplaceIcons;

	/// <summary>已做范围保护的缩放系数，直接乘在立绘上。</summary>
	public static float ScaleFactor => (float)Math.Clamp(data.SpriteScale, 0.5, 2.0);

	public static void Load()
	{
		try
		{
			string path = Path.Combine(ProjectSettings.GlobalizePath("user://"), FileName);
			if (!File.Exists(path))
			{
				return;
			}
			ModConfigData parsed = JsonSerializer.Deserialize<ModConfigData>(File.ReadAllText(path));
			if (parsed != null)
			{
				data = parsed;
			}
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Config load failed, using defaults: " + ex.Message);
		}
	}

	public static void Save()
	{
		try
		{
			string path = Path.Combine(ProjectSettings.GlobalizePath("user://"), FileName);
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllText(path, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
		}
		catch (Exception ex)
		{
			GD.PushWarning("[ZhuangFangyiDefect] Config save failed: " + ex.Message);
		}
	}
}