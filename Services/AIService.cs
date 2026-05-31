using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DesktopPet.Models;

namespace DesktopPet.Services
{
    public class AIService : IDisposable
    {
        private static readonly HttpClient _sharedHttp = new() { Timeout = TimeSpan.FromSeconds(120) };

        private string _provider = "openai";
        private string _baseUrl = "";
        private string _apiKey = "";
        private string _model = "";
        private string _systemPrompt = SharedConstants.DefaultSystemPrompt;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true
        };

        public AIService()
        {
            ReloadConfig();
        }

        public void ReloadConfig()
        {
            var config = ConfigService.Load();
            _provider = config.AI.Provider;
            _baseUrl = config.AI.BaseUrl.TrimEnd('/');
            _apiKey = config.AI.ApiKey;
            _model = config.AI.Model;
            _systemPrompt = string.IsNullOrWhiteSpace(config.AI.SystemPrompt)
                ? SharedConstants.DefaultSystemPrompt
                : config.AI.SystemPrompt;
        }

        public async Task<string> ChatAsync(string userMessage, Action<string>? onChunk,
            CancellationToken cancellationToken = default)
        {
            return _provider switch
            {
                "claude-cli" => await ChatViaClaudeCLI(userMessage, cancellationToken),
                "anthropic" => await ChatViaAnthropicAPI(userMessage),
                _ => await ChatViaOpenAICompatible(userMessage),
            };
        }

        // ============================================================
        //  OpenAI 兼容 API
        // ============================================================
        private async Task<string> ChatViaOpenAICompatible(string userMessage)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
                return "请先在设置中配置 API Key。";

            var body = new
            {
                model = _model,
                messages = new[]
                {
                    new { role = "system", content = _systemPrompt },
                    new { role = "user", content = userMessage }
                },
                max_tokens = 500
            };

            var json = JsonSerializer.Serialize(body, JsonOpts);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/chat/completions");
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Content = content;

            var response = await _sharedHttp.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return $"API 错误 ({response.StatusCode}): {Truncate(responseBody, 200)}";

            return ParseOpenAIResponse(responseBody);
        }

        // ============================================================
        //  Anthropic Messages API
        // ============================================================
        private async Task<string> ChatViaAnthropicAPI(string userMessage)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
                return "请先在设置中配置 Anthropic API Key。";

            var body = new
            {
                model = string.IsNullOrEmpty(_model) ? "claude-sonnet-4-6" : _model,
                max_tokens = 500,
                system = _systemPrompt,
                messages = new[]
                {
                    new { role = "user", content = userMessage }
                }
            };

            var json = JsonSerializer.Serialize(body, JsonOpts);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var apiUrl = string.IsNullOrEmpty(_baseUrl) || _baseUrl.Contains("api.openai")
                ? "https://api.anthropic.com/v1"
                : _baseUrl;
            var request = new HttpRequestMessage(HttpMethod.Post, $"{apiUrl}/messages");
            request.Headers.Add("x-api-key", _apiKey);
            request.Headers.Add("anthropic-version", "2023-06-01");
            request.Content = content;

            var response = await _sharedHttp.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return $"Anthropic API 错误 ({response.StatusCode}): {Truncate(responseBody, 200)}";

            using var doc = JsonDocument.Parse(responseBody);
            var blocks = doc.RootElement.GetProperty("content");
            var text = "";
            foreach (var block in blocks.EnumerateArray())
            {
                if (block.GetProperty("type").GetString() == "text")
                    text += block.GetProperty("text").GetString();
            }

            return string.IsNullOrEmpty(text) ? "(空回复)" : text.Trim();
        }

        // ============================================================
        //  Claude Code CLI（本地命令行）
        // ============================================================
        private async Task<string> ChatViaClaudeCLI(string userMessage, CancellationToken ct)
        {
            try
            {
                // 使用 Base64 传递消息，避免 shell 注入
                var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(userMessage));
                var psi = new ProcessStartInfo
                {
                    FileName = "claude",
                    Arguments = $"-p --input-format base64 \"{encoded}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                using var process = Process.Start(psi);
                if (process == null)
                    return "❌ 无法启动 Claude Code CLI。";

                // 并发读取 stdout 和 stderr，避免管道死锁
                var stdoutTask = process.StandardOutput.ReadToEndAsync();
                var stderrTask = process.StandardError.ReadToEndAsync();

                // 等待进程退出或取消
                try
                {
                    await process.WaitForExitAsync(ct);
                }
                catch (OperationCanceledException)
                {
                    try { process.Kill(entireProcessTree: true); } catch { }
                    return "❌ 请求已取消。";
                }

                var output = await stdoutTask;
                var error = await stderrTask;

                if (process.ExitCode != 0 && string.IsNullOrWhiteSpace(output))
                    return $"❌ Claude Code 错误: {Truncate(error, 300)}";

                return string.IsNullOrWhiteSpace(output) ? "(空回复)" : output.Trim();
            }
            catch (OperationCanceledException)
            {
                return "❌ 请求已取消。";
            }
            catch (Exception ex)
            {
                return $"❌ Claude Code CLI 调用失败: {ex.Message}\n\n请确认已安装: npm install -g @anthropic-ai/claude-code";
            }
        }

        // ============================================================
        //  辅助方法
        // ============================================================
        private static string ParseOpenAIResponse(string responseBody)
        {
            using var doc = JsonDocument.Parse(responseBody);
            var choices = doc.RootElement.GetProperty("choices");
            var message = choices[0].GetProperty("message");
            return (message.GetProperty("content").GetString() ?? "(空回复)").Trim();
        }

        private static string Truncate(string text, int maxLen)
            => text.Length <= maxLen ? text : text[..maxLen] + "...";

        public void Dispose()
        {
            // 共享 HttpClient 不需要释放，由 AppDomain 管理
        }
    }
}
