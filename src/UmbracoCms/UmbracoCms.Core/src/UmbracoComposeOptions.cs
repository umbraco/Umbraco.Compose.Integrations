using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Umbraco.Compose.Integrations.UmbracoCms.Core;

/// <summary>
/// Options for Umbraco Compose
/// </summary>
public sealed class UmbracoComposeOptions
{
    private readonly Dictionary<Type, Func<UmbracoComposeOptions, string>> _collectionAliasMap = [];

    private Func<PublishedItemType, string, string> _typeSchemaAliasResolver =
        (_, contentTypeAlias) => contentTypeAlias;

    /// <summary>
    /// The client id of the Umbraco Compose application
    /// </summary>
    [Required]
    public string ClientId { get; set; } = default!;

    /// <summary>
    /// The client secret of the Umbraco Compose application
    /// </summary>
    [Required]
    public string ClientSecret { get; set; } = default!;

    /// <summary>
    /// The alias of the Umbraco Compose projects environment
    /// </summary>
    [Required]
    public string EnvironmentAlias { get; set; } = default!;

    /// <summary>
    /// The alias of the Umbraco Compose project
    /// </summary>
    [Required]
    public string ProjectAlias { get; set; } = default!;

    /// <summary>
    /// The region of the Umbraco Compose project
    /// </summary>
    [Required]
    public string Region { get; set; } = default!;

    /// <summary>
    /// The endpoints of the Umbraco Compose project
    /// </summary>
    [Required]
    public UmbracoComposeEndpoints Endpoints { get; set; } = new();

    ///<summary>
    /// Collections configuration.
    /// </summary>
    public UmbracoComposeCollections Collections { get; set; } = new();

    /// <summary>
    /// Sets a delegate that resolves a type schema alias from the content type alias.
    /// </summary>
    /// <remarks>
    /// The default implementation returns the same alias which can cause conflicts if content and media types have the same alias.
    /// </remarks>
    /// <param name="resolver">The resolver method.</param>
    /// <returns>The current instance of <see cref="UmbracoComposeOptions" />.</returns>
    public UmbracoComposeOptions SetTypeSchemaAliasResolver(Func<PublishedItemType, string, string> resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);

        _typeSchemaAliasResolver = resolver;
        return this;
    }

    /// <summary>
    /// Gets a type schema alias for the content type alias.
    /// </summary>
    /// <param name="publishedItemType">The content type item type.</param>
    /// <param name="contentTypeAlias">The content type alias to resolve the type schema alias for.</param>
    public string GetTypeSchemaAlias(PublishedItemType publishedItemType, string contentTypeAlias)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentTypeAlias);

        return _typeSchemaAliasResolver(publishedItemType, contentTypeAlias);
    }

    /// <summary>
    /// The base URL of the Umbraco Compose management API
    /// </summary>
    public Uri GetManagementBaseUrl()
    {
        return new UriBuilder(Endpoints.ManagementUrl ?? new($"https://management.{BaseDomainHostAndPort}"))
        {
            Path = "v1"
        }.Uri;
    }

    /// <summary>
    /// The base URL of the Umbraco Compose management API
    /// </summary>
    public Uri GetManagementUrl()
    {
        return new UriBuilder(GetManagementBaseUrl())
        {
            Path = $"v1/projects/{ProjectAlias}/environments/{EnvironmentAlias}/"
        }.Uri;
    }

    /// <summary>
    /// The base URL of the Umbraco Compose ingestion API
    /// </summary>
    public Uri GetIngestionUrl()
    {
        return new UriBuilder(Endpoints.IngestionUrl ?? new($"https://ingest.{Region}.{BaseDomainHostAndPort}"))
        {
            Path = $"v1/{ProjectAlias}/{EnvironmentAlias}/"
        }.Uri;
    }

    /// <summary>
    /// The base URL of the Umbraco Compose GraphQL API
    /// </summary>
    public Uri GetGraphQLUrl()
    {
        return new UriBuilder(Endpoints.GraphQLUrl ?? new($"https://graphql.{Region}.{BaseDomainHostAndPort}"))
        {
            Path = $"{ProjectAlias}/{EnvironmentAlias}/"
        }.Uri;
    }

    /// <summary>
    /// Registers a method that for given a <see langword="type"/> returns a collection alias.
    /// </summary>
    /// <typeparam name="T">The <see langword="type"/> to register the resolver for.</typeparam>
    /// <param name="resolver">The resolver method.</param>
    /// <returns>The current instance of <see cref="UmbracoComposeOptions" />.</returns>
    public UmbracoComposeOptions RegisterCollectionAliasResolver<T>(
        Func<UmbracoComposeOptions, string> resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);

        _collectionAliasMap[typeof(T)] = resolver;
        return this;
    }

    /// <summary>
    /// Tries to registers a method that for given a <see langword="type"/> returns a collection alias.
    /// </summary>
    /// <typeparam name="T">The <see langword="type"/> to try to register the resolver for.</typeparam>
    /// <param name="resolver">The resolver method.</param>
    /// <returns>The current instance of <see cref="UmbracoComposeOptions" />.</returns>
    public UmbracoComposeOptions TryRegisterCollectionAliasResolver<T>(
        Func<UmbracoComposeOptions, string> resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);

        _collectionAliasMap.TryAdd(typeof(T), resolver);
        return this;
    }

    /// <summary>
    /// Gets the collection alias for the given a <see langword="type"/>.
    /// </summary>
    /// <typeparam name="T">The type to get the collection alias for.</typeparam>
    /// <returns>
    /// The collection alias or <c>null</c> if no resolver is registered for the <see langword="type"/>.
    /// </returns>
    public string? GetCollectionAlias<T>() =>
        GetCollectionAlias(typeof(T));

    internal string? GetCollectionAlias(Type type) =>
        _collectionAliasMap.TryGetValue(type, out Func<UmbracoComposeOptions, string>? resolver) ?
            resolver(this) :
            null;

    /// <summary>
    /// Whether the options are valid
    /// </summary>
    public bool IsValid =>
        ClientId is not null &&
            ClientSecret is not null &&
            EnvironmentAlias is not null &&
            ProjectAlias is not null &&
            Region is not null;

    private string BaseDomainHostAndPort =>
        Endpoints.BaseDomain.GetComponents(UriComponents.HostAndPort, UriFormat.Unescaped);
}
