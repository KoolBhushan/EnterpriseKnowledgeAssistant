using EnterpriseKnowledgeAssistant.Application.Abstractions.AI;
using EnterpriseKnowledgeAssistant.Application.Abstractions.Ingestion;
using EnterpriseKnowledgeAssistant.Application.Abstractions.Persistence;
using EnterpriseKnowledgeAssistant.Application.Abstractions.Security;
using EnterpriseKnowledgeAssistant.Application.Abstractions.Time;
using EnterpriseKnowledgeAssistant.Application.Abstractions.VectorStore;
using EnterpriseKnowledgeAssistant.Infrastructure.AI;
using EnterpriseKnowledgeAssistant.Infrastructure.Ingestion;
using EnterpriseKnowledgeAssistant.Infrastructure.Options;
using EnterpriseKnowledgeAssistant.Infrastructure.Persistence;
using EnterpriseKnowledgeAssistant.Infrastructure.Persistence.Repositories;
using EnterpriseKnowledgeAssistant.Infrastructure.Security;
using EnterpriseKnowledgeAssistant.Infrastructure.Time;
using EnterpriseKnowledgeAssistant.Infrastructure.VectorStore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EnterpriseKnowledgeAssistant.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), "Storage ConnectionString is required.")
            .ValidateOnStart();

        services.AddOptions<AiOptions>()
            .Bind(configuration.GetSection(AiOptions.SectionName))
            .Validate(o => o.RequestTimeoutSeconds is >= 5 and <= 300, "Ai RequestTimeoutSeconds must be between 5 and 300.")
            .Validate(o => string.Equals(o.Provider, "LocalDeterministic", StringComparison.OrdinalIgnoreCase)
                        || Uri.TryCreate(o.Endpoint, UriKind.Absolute, out _),
                "Ai Endpoint must be a valid absolute URI for remote/local HTTP providers.")
            .ValidateOnStart();

        services.AddHttpClient("AiHttpClient", (sp, client) =>
        {
            var aiOptions = sp.GetRequiredService<IOptions<AiOptions>>().Value;
            if (Uri.TryCreate(aiOptions.Endpoint, UriKind.Absolute, out var uri))
                client.BaseAddress = uri;
            client.Timeout = TimeSpan.FromSeconds(aiOptions.RequestTimeoutSeconds);
        });

        services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(sp =>
        {
            var aiOptions = sp.GetRequiredService<IOptions<AiOptions>>().Value;
            var httpFactory = sp.GetRequiredService<IHttpClientFactory>();
            var embeddingProvider = string.IsNullOrWhiteSpace(aiOptions.EmbeddingProvider)
                ? aiOptions.Provider
                : aiOptions.EmbeddingProvider;

            return embeddingProvider.ToLowerInvariant() switch
            {
                "ollama" => new OllamaEmbeddingGenerator(httpFactory.CreateClient("AiHttpClient"), aiOptions.EmbeddingModel),
                "openaicompatible" => new OpenAICompatibleEmbeddingGenerator(httpFactory.CreateClient("AiHttpClient"), aiOptions.EmbeddingModel, aiOptions.ApiKey),
                _ => new DeterministicEmbeddingGenerator()
            };
        });

        services.AddSingleton<IChatClient>(sp =>
        {
            var aiOptions = sp.GetRequiredService<IOptions<AiOptions>>().Value;
            var httpFactory = sp.GetRequiredService<IHttpClientFactory>();

            return aiOptions.Provider.ToLowerInvariant() switch
            {
                "ollama" => new OllamaChatClient(httpFactory.CreateClient("AiHttpClient"), aiOptions.ChatModel),
                "openaicompatible" => new OpenAICompatibleChatClient(httpFactory.CreateClient("AiHttpClient"), aiOptions.ChatModel, aiOptions.ApiKey),
                _ => new DeterministicGroundedChatClient()
            };
        });

        services.AddSingleton<IEmbeddingService, MeaiEmbeddingService>();
        services.AddSingleton<IChatCompletionService, MeaiChatCompletionService>();

        services.AddDbContext<KnowledgeDbContext>((sp, options) =>
        {
            var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            options.UseSqlite(storageOptions.ConnectionString);
        });

        services.AddScoped<IDocumentRepository, SqliteDocumentRepository>();
        services.AddScoped<IVectorStore, SqliteHybridVectorStore>();

        services.AddSingleton<ITextExtractor, PlainTextAndMarkdownExtractor>();
        services.AddSingleton<ITextExtractor, PdfTextExtractor>();
        services.AddSingleton<ITextExtractor, DocxTextExtractor>();
        services.AddSingleton<ITextExtractor, JsonTextExtractor>();
        services.AddSingleton<IDocumentChunker, SlidingWindowDocumentChunker>();

        services.AddSingleton<IUserContextProvider, InMemoryUserContextProvider>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        return services;
    }

    public static async Task InitializeDatabaseAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
    }
}
