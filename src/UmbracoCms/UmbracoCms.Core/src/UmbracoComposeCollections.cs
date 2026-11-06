using System.ComponentModel.DataAnnotations;

namespace Umbraco.Compose.Integrations.UmbracoCms.Core;

/// <summary>
/// Umbraco Compose collections.
/// </summary>
public sealed class UmbracoComposeCollections
{
    /// <summary>
    /// The collection alias to ingest content into,
    /// </summary>
    [Required]
    public string Content { get; set; } = default!;

    /// <summary>
    /// The collection alias to ingest media into,
    /// </summary>
    [Required]
    public string Media { get; set; } = default!;
}
