#nullable enable

using PX.Commerce.Core;

namespace PX.Commerce.Shopify;

public record SaturatedSyncDetail(BCSyncDetail Detail, string ExternalProductId);
