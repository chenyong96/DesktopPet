using System.Collections.Generic;

namespace DesktopPet.Models
{
    public class AppConfig
    {
        public AIConfig AI { get; set; } = new();
        public PetConfig Pet { get; set; } = new();
        public AppSettings App { get; set; } = new();
        public List<ChatMessage>? ChatHistory { get; set; }
    }

    public class AIConfig
    {
        /// <summary>openai / anthropic / claude-cli</summary>
        public string Provider { get; set; } = "openai";
        public string ApiKey { get; set; } = "";
        public string Model { get; set; } = "deepseek-chat";
        public string BaseUrl { get; set; } = "https://api.deepseek.com/v1";
        /// <summary>自定义系统提示词，为空则使用默认</summary>
        public string SystemPrompt { get; set; } = "";
        public List<ModelPreset> CustomModels { get; set; } = new();
    }

    public class ModelPreset
    {
        public string Name { get; set; } = "";
        public string BaseUrl { get; set; } = "";
        public string Model { get; set; } = "";
    }

    public class PetConfig
    {
        public bool UseEmoji { get; set; } = true;
        public string Emoji { get; set; } = "🐱";
        public string ImagePath { get; set; } = "";
        public double Scale { get; set; } = 1.0;
    }

    public class AppSettings
    {
        /// <summary>开机自启动</summary>
        public bool AutoStart { get; set; } = false;
        /// <summary>宠物随机移动</summary>
        public bool RandomMovement { get; set; } = false;
        /// <summary>移动间隔（秒）</summary>
        public int MovementIntervalSec { get; set; } = 10;
        /// <summary>鼠标吸引</summary>
        public bool MouseAttraction { get; set; } = false;
        /// <summary>边缘弹跳</summary>
        public bool EdgeBounce { get; set; } = false;
        /// <summary>自动睡觉</summary>
        public bool AutoSleep { get; set; } = false;
    }

    public class ChatMessage
    {
        public string Role { get; set; } = "";
        public string Content { get; set; } = "";
        public string Timestamp { get; set; } = "";
        public bool IsUser { get; set; }
    }
}
