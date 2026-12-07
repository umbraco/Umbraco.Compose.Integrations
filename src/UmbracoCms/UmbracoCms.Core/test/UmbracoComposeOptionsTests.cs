using Umbraco.Cms.Core.Models.DeliveryApi;

namespace Umbraco.Compose.Integrations.UmbracoCms.Core.Tests.Unit;

public sealed class UmbracoComposeOptionsTests
{
    [Fact]
    public void GetCollectionAlias_ReturnsRegisteredResolverValue()
    {
        UmbracoComposeOptions options = new()
        {
            Collections = new()
            {
                Content = "content",
                Media = "media"
            }
        };

        options
            .RegisterCollectionAliasResolver<IApiContent>(o => o.Collections.Content!)
            .RegisterCollectionAliasResolver<IApiMedia>(o => o.Collections.Media);

        Assert.Equal("content", options.GetCollectionAlias<IApiContent>());
        Assert.Equal("media", options.GetCollectionAlias<IApiMedia>());
    }

    [Fact]
    public void GetCollectionAlias_ReturnsNull_WhenNoResolverRegistered()
    {
        UmbracoComposeOptions options = new();

        Assert.Null(options.GetCollectionAlias<IApiContent>());
    }

    [Fact]
    public void RegisterCollectionAliasResolver_ReturnsSameInstance()
    {
        UmbracoComposeOptions options = new();

        UmbracoComposeOptions result = options.RegisterCollectionAliasResolver<IApiContent>(_ => "content");

        Assert.Same(options, result);
    }
}
