namespace Umbraco.Compose.Integrations.UmbracoCms.Ingestion;

/// <summary>
/// Options for Umbraco Compose ingestion.
/// </summary>
public sealed class UmbracoComposeIngestionOptions
{
    /// <summary>
    /// The collection alias to ingest content into.
    /// </summary>
    [Obsolete("This will be removed in v20, use the individual configuration in Collections instead.")]
    public string CollectionAlias { get; set; } = default!;

    ///<summary>
    /// Whether the options are valid.
    /// </summary>
    [Obsolete("This will be removed in v20.")]
    public bool IsValid =>
        CollectionAlias is not null;
}
