namespace DesktopPet.Models
{
    public static class SharedConstants
    {
        public static readonly string[] AllEmojis = {
            "🐱", "🐶", "🐰", "🐼", "🐨", "🐸", "🦊", "🐧", "🦄", "🐙",
            "🐻", "🐷", "🐮", "🐹", "🐺", "🦁", "🐯", "🐵"
        };

        public static readonly string[] OpenAIModels = {
            "deepseek-chat", "deepseek-reasoner",
            "gpt-4o", "gpt-4o-mini", "gpt-4-turbo",
            "moonshot-v1-8k", "glm-4-flash", "qwen-turbo"
        };

        public static readonly string[] AnthropicModels = {
            "claude-sonnet-4-6", "claude-opus-4-8",
            "claude-haiku-4-5-20251001",
            "claude-3-5-sonnet-20241022", "claude-3-opus-20240229"
        };

        public static readonly string[] PresetBaseUrls = {
            "https://api.deepseek.com/v1",
            "https://api.openai.com/v1",
            "https://api.anthropic.com/v1",
            "https://api.moonshot.cn/v1",
            "https://api.zhipuai.cn/v1",
            "https://dashscope.aliyuncs.com/compatible-mode/v1"
        };

        public static readonly string[] RightClickModels = {
            "deepseek-chat", "deepseek-reasoner",
            "gpt-4o", "gpt-4o-mini", "gpt-4-turbo",
            "claude-sonnet-4-6", "claude-opus-4-8",
            "moonshot-v1-8k", "glm-4-flash", "qwen-turbo"
        };

        // 默认 system prompt
        public const string DefaultSystemPrompt =
            "你是一个友好的桌面宠物助手。请用简洁、活泼的语气回复，回复尽量简短（一般不超过100字）。";

        // 动画时间常量
        public const int DoubleClickDelayMs = 350;
        public const int BounceDurationMs = 150;
        public const int IdleAnimDurationSec = 2;
        public const int HideRestoreDelaySec = 5;
        public const int ChatBubbleMaxWidth = 300;
        public const int WindowMargin = 20;
        public const int PetWidth = 200;
        public const int PetHeight = 200;
    }
}
