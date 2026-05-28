using System.ComponentModel.DataAnnotations;

namespace ServerFood.Options
{
    public sealed class AiProvidersOptions
    {
        public const string SectionName = "AI";

        [Required]
        public GigaChatOptions GigaChat { get; init; } = new();
    }

    public sealed class GigaChatOptions
    {
        public string Credentials { get; init; } = string.Empty;

        [Required]
        public string OAuthUrl { get; init; } = "https://ngw.devices.sberbank.ru:9443/api/v2/oauth";

        [Required]
        public string ApiBaseUrl { get; init; } = "https://gigachat.devices.sberbank.ru/api";

        [Required]
        public string Scope { get; init; } = "GIGACHAT_API_PERS";

        [Required]
        public string ChatModel { get; init; } = "GigaChat-Pro";

        [Required]
        public string ImageModel { get; init; } = "GigaChat";

        [Required]
        public string VisionModel { get; init; } = "GigaChat-Pro";

        [Range(5, 300)]
        public int RequestTimeoutSeconds { get; init; } = 90;

        [Range(256, 8192)]
        public int RecipeMaxTokens { get; init; } = 1800;
    }
}
