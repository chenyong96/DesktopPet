using System;
using System.IO;
using System.Text.Json;
using DesktopPet.Models;

namespace DesktopPet.Services
{
    public static class ConfigService
    {
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DesktopPet");

        private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");
        private static readonly string BackupPath = Path.Combine(ConfigDir, "config.json.bak");

        /// <summary>从磁盘加载配置（每次返回新对象）</summary>
        public static AppConfig Load()
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                if (File.Exists(ConfigPath))
                {
                    var json = File.ReadAllText(ConfigPath);
                    var config = JsonSerializer.Deserialize<AppConfig>(json);
                    if (config != null) return config;

                    // JSON 解析返回 null，尝试从备份恢复
                    throw new InvalidDataException("反序列化返回 null");
                }
            }
            catch (Exception ex)
            {
                // 尝试从备份恢复
                if (File.Exists(BackupPath))
                {
                    try
                    {
                        var backupJson = File.ReadAllText(BackupPath);
                        var backupConfig = JsonSerializer.Deserialize<AppConfig>(backupJson);
                        if (backupConfig != null)
                        {
                            // 恢复备份到主配置
                            SaveInternal(backupConfig, ConfigPath);
                            return backupConfig;
                        }
                    }
                    catch { /* 备份也坏了，只能用默认值 */ }
                }

                // 创建默认配置前先备份损坏的文件
                if (File.Exists(ConfigPath))
                {
                    try { File.Copy(ConfigPath, ConfigPath + ".corrupted", overwrite: true); }
                    catch { }
                }
            }

            var defaultConfig = new AppConfig();
            Save(defaultConfig);
            return defaultConfig;
        }

        /// <summary>保存配置到磁盘</summary>
        public static void Save(AppConfig config)
        {
            if (config == null) return;

            // 先备份旧文件
            if (File.Exists(ConfigPath))
            {
                try { File.Copy(ConfigPath, BackupPath, overwrite: true); }
                catch { }
            }

            SaveInternal(config, ConfigPath);
        }

        private static void SaveInternal(AppConfig config, string path)
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(config, options);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ConfigService.Save 失败: {ex.Message}");
            }
        }

        public static string GetConfigPath() => ConfigPath;
    }
}
