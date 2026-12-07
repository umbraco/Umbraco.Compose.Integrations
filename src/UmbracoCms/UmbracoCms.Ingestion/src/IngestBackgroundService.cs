using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Compose.Integrations.UmbracoCms.Core;
using Umbraco.Compose.Integrations.UmbracoCms.Ingestion.Persistence;

namespace Umbraco.Compose.Integrations.UmbracoCms.Ingestion;

internal sealed class IngestBackgroundService : BackgroundService
{
    // TODO: Replace with named DeliveryApi options?
    private static readonly JsonSerializerOptions s_jsonSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReferenceHandler = ReferenceHandler.IgnoreCycles
    };

    private readonly Channel<IngestQueueItem> _channel;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<IngestBackgroundService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IScopeProvider _scopeProvider;

    private readonly ConcurrentDictionary<Type, Func<IServiceProvider, IngestQueueItem, CancellationToken, IAsyncEnumerable<IngestEntry>>> _processors = [];

    private UmbracoComposeOptions _composeOptions;

    public IngestBackgroundService(
        Channel<IngestQueueItem> channel,
        IHttpClientFactory httpClientFactory,
        IOptionsMonitor<UmbracoComposeOptions> composeOptions,
        ILogger<IngestBackgroundService> logger,
        IServiceProvider serviceProvider,
        IScopeProvider scopeProvider)
    {
        ArgumentNullException.ThrowIfNull(channel);
        ArgumentNullException.ThrowIfNull(httpClientFactory);
        ArgumentNullException.ThrowIfNull(composeOptions);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(scopeProvider);

        _channel = channel;
        _httpClientFactory = httpClientFactory;
        _composeOptions = composeOptions.CurrentValue;
        _logger = logger;
        _serviceProvider = serviceProvider;
        _scopeProvider = scopeProvider;

        composeOptions.OnChange(OnComposeOptionsChange);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (IngestQueueItem queueItem in _channel.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
            {
                await using AsyncServiceScope serviceScope = _serviceProvider.CreateAsyncScope();
                IIngestQueueRepository queueRepository = serviceScope.ServiceProvider.GetRequiredService<IIngestQueueRepository>();

                try
                {
                    IReadOnlyCollection<IngestEntry> entries = await ProcessItemAsync(
                        queueItem, serviceScope.ServiceProvider, stoppingToken)
                        .ConfigureAwait(false);

                    if (entries.Count is 0)
                    {
                        _logger.LogInformation("No items to ingest");
                        continue;
                    }

                    using HttpClient httpClient = _httpClientFactory.CreateClient(nameof(IngestBackgroundService));

                    using HttpResponseMessage response = await httpClient
                        .PutAsJsonAsync(
                            _composeOptions.GetCollectionAlias(queueItem.GetItemType()),
                            entries,
                            s_jsonSerializerOptions,
                            cancellationToken: stoppingToken)
                        .ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // ignore
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error ingesting content");
                }
                finally
                {
                    try
                    {
                        await queueRepository.DeleteByIdAsync(queueItem.Id, stoppingToken).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to delete queue item {QueueItemId} from database", queueItem.Id);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // ignore
        }
    }

    private async Task<IReadOnlyCollection<IngestEntry>> ProcessItemAsync(
        IngestQueueItem queueItem,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        Func<IServiceProvider, IngestQueueItem, CancellationToken, IAsyncEnumerable<IngestEntry>> processorDelegate =
            _processors.GetOrAdd(queueItem.GetType(), CreateProcessor);

        using IScope scope = _scopeProvider.CreateScope();

        List<IngestEntry> entries = await processorDelegate(serviceProvider, queueItem, cancellationToken)
            .ToListAsync(cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        scope.Complete();

        return entries;
    }

    private void OnComposeOptionsChange(UmbracoComposeOptions options, string? name)
    {
        if (name != Options.DefaultName)
        {
            return;
        }

        _composeOptions = options;
    }

    private static Func<IServiceProvider, IngestQueueItem, CancellationToken, IAsyncEnumerable<IngestEntry>> CreateProcessor(Type type)
    {
#pragma warning disable // S3011: Make sure that this accessibility bypass is safe here.
        MethodInfo factory = typeof(IngestBackgroundService)
            .GetMethod(nameof(CreateProcessorTyped), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(type);
#pragma warning restore // S3011: Make sure that this accessibility bypass is safe here.

        return (Func<IServiceProvider, IngestQueueItem, CancellationToken, IAsyncEnumerable<IngestEntry>>)factory.Invoke(null, null)!;
    }

    private static Func<IServiceProvider, IngestQueueItem, CancellationToken, IAsyncEnumerable<IngestEntry>> CreateProcessorTyped<T>()
        where T : IngestQueueItem =>
        (services, item, ct) =>
        {
            IIngestQueueItemProcessor<T> processor = services.GetRequiredService<IIngestQueueItemProcessor<T>>();
            return processor.ProcessAsync((T)item, ct);
        };
}
