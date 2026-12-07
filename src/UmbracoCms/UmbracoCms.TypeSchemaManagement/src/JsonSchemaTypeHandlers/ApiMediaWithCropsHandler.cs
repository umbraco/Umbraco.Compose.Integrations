using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Compose.Integrations.UmbracoCms.Core;
using Umbraco.Compose.Integrations.UmbracoCms.Core.Json;

namespace Umbraco.Compose.Integrations.UmbracoCms.TypeSchemaManagement.JsonSchemaTypeHandlers;

internal sealed class ApiMediaWithCropsHandler(
    IOptions<UmbracoComposeOptions> composeOptions) : JsonSchemaTypeHandler<IApiMediaWithCrops>
{
    /// <inheritdoc />
    public override string GetTypeName(JsonSchemaGeneratorContext context, Type type) =>
        "ApiMediaWithCrops";

    /// <inheritdoc />
    public override JsonSchema Handle(JsonSchemaGeneratorContext context, Type type)
    {
        if (!context.TryGetSchema(typeof(ImageFocalPoint), out JsonSchema? focalPointSchema))
        {
            focalPointSchema = context.Generate<ImageFocalPoint>();
        }

        if (!context.TryGetSchema(typeof(ImageCrop), out JsonSchema? imageCropSchema))
        {
            imageCropSchema = context.Generate<ImageCrop>();
        }

        JsonSchemaBuilder builder = context.CreateBuilder(JsonPropertyType.Object);

        return builder.Property(
            "id",
            builder => builder
                .Type(JsonPropertyType.Object)
                .Ref(context.Generate<IApiMedia>().TypeName ?? nameof(IApiMedia))
                .CustomKeyword(
                    "$delivery",
                    builder =>
                    {
                        object refCollection = (object?)composeOptions.Value.GetCollectionAlias<IApiMedia>() ?? true;

                        return builder.CustomKeyword("refCollection", refCollection)
                            .CustomKeyword("fieldName", "media");
                    }))
            .Property("focalPoint", builder => builder.Ref(focalPointSchema.TypeName ?? nameof(ImageFocalPoint)))
            .Property(
                "crops",
                builder => builder.Type(JsonPropertyType.Array)
                    .Items(builder => builder.Ref(imageCropSchema.TypeName ?? nameof(ImageCrop))))
            .Build();
    }
}
