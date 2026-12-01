using OllamaSharp;

namespace policylens.Api
{
    public static class AISetup
    {
        public static IServiceCollection AddPolicyLensAI(this IServiceCollection services, IConfiguration configuration)
        {
            var provider = configuration["AI:Provider"] ?? "Ollama";

            if (provider == "Ollama")
            {
                var config = configuration.GetSection("AI:Ollama");
                
                var uri = new Uri(config["Uri"]!);

                services.AddChatClient(new OllamaApiClient(uri, config["Model"]!));

                services.AddEmbeddingGenerator(new OllamaApiClient(uri, config["EmbeddingModel"]!));

            }
            else if (provider == "OpenAI")
            {

            }

            return services;
        }
    }
}
