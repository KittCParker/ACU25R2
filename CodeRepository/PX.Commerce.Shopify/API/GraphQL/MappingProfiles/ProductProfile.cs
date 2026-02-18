#nullable enable
using AutoMapper;
using PX.Commerce.Core;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines the AutoMapper profile for the <see cref="ProductDataGQL"/>.
/// </summary>
public class ProductProfile : Profile
{
	/// <summary>
	/// Initializes a new instance of the <see cref="ProductProfile"/>.
	/// </summary>
	public ProductProfile()
	{
		AllowNullCollections = true;

		CreateMap<ProductDataGQL, ProductCreateInput>()
			.ForMember(d => d.Category, o => o.Ignore())
			.ForMember(d => d.GiftCardTemplateSuffix, o => o.Ignore())
			.ForMember(d => d.Metafields, o => o.MapFrom(s => s.MetafieldsConnection.Nodes))
			.ForMember(d => d.DescriptionHtml, o => o.MapFrom(s => s.BodyHTML))
			.ForMember(d => d.SEO, o =>
			{
				o.PreCondition(s => s.Seo?.Description != null || s.Seo?.Title != null);
				o.MapFrom(s => s.Seo);
			})
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductDataGQL, ProductUpdateInput>()
			.ForMember(d => d.Category, o => o.Ignore())
			.ForMember(d => d.GiftCardTemplateSuffix, o => o.Ignore())
			.ForMember(d => d.Metafields, o => o.MapFrom(s => s.MetafieldsConnection.Nodes))
			.ForMember(d => d.DescriptionHtml, o => o.MapFrom(s => s.BodyHTML))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<MetafieldGQL, MetafieldInput>()
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
		CreateMap<MetafieldGQL, MetafieldsSetInput>()
			.ForMember(d => d.CompareDigest, o => o.Ignore())
			.ForMember(d => d.JSON, o => o.Ignore())
			.ForMember(d => d.ExternCreatedTS, o => o.Ignore())
			.ForMember(d => d.IsNewSync, o => o.Ignore())
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductDataGQL, ProductDeleteInput>();

		CreateMap<ProductOptionGQL, OptionCreateInput>()
			.ForMember(d => d.LinkedMetafield, o => o.Ignore())
			.ForMember(s => s.Values, o => o.MapFrom(s => s.OptionValues))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductOptionGQL, OptionUpdateInput>()
			.ForMember(d => d.LinkedMetafield, o => o.Ignore())
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductOptionGQL, OptionSetInput>()
			.ForMember(s => s.Values, o => o.MapFrom(s => s.OptionValues))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<SelectedOptionGQL, VariantOptionValueInput>()
			.ForMember(d => d.OptionId, o => o.Ignore())
			.ForMember(d => d.Id, o => o.MapFrom(source => source.OptionValue.Id))
			.ForMember(d => d.OptionName, o => o.MapFrom(source => source.Name))
			.ForMember(d => d.Name, o => o.MapFrom(source => source.Value))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductOptionGQL, VariantOptionValueInput>()
			.ForMember(d => d.Id, o => o.MapFrom(s => s.OptionValues.Select(x => x.Id).FirstOrDefault()))
			.ForMember(d => d.Name, o => o.MapFrom(s => s.OptionValues.Select(x => x.Name).FirstOrDefault()))
			.ForMember(d => d.OptionName, o => o.MapFrom(s => s.Name))
			.ForMember(d => d.OptionId, o => o.MapFrom(s => s.Id))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductOptionValueGQL, OptionValueSetInput>()
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
		CreateMap<ProductOptionValueGQL, OptionValueCreateInput>()
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
		CreateMap<ProductOptionValueGQL, OptionValueUpdateInput>()
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
		CreateMap<SEOGQL, SEOInput>()
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
		CreateMap<InventoryItemMeasurementGQL, InventoryItemMeasurementInput>()
			.ForAllMembers(opts => opts.Condition((source, destination, context) => !source.IsEmpty));
		CreateMap<WeightGQL, WeightInput>()
			.ForAllMembers(opts => opts.Condition((source, destination, context) => !source.IsEmpty));

		CreateMap<InventoryItemGQL, InventoryItemInput>()
			.ForMember(d => d.IsTracked, o => o.MapFrom(s => s.IsTracked))
			.ForMember(d => d.Sku, o => o.MapFrom(s => s.Sku))
			.ForMember(d => d.IsRequireShipping, o => o.MapFrom(s => s.IsRequireShipping))
			.ForMember(d => d.Cost, o => o.MapFrom(s => s.UnitCost.Amount))
			.ForMember(d => d.CountryCodeOfOrigin, o => o.MapFrom(s => s.CountryCodeOfOrigin))
			.ForMember(d => d.HarmonizedSystemCode, o => o.MapFrom(s => s.HarmonizedSystemCode))
			.ForMember(d => d.ProvinceCodeOfOrigin, o => o.MapFrom(s => s.ProvinceCodeOfOrigin))
			.ForMember(d => d.Measurement, o => o.Condition(src => src?.Measurement?.IsEmpty != true))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductDataGQL, IEnumerable<ProductVariantInput>>()
			.ConvertUsing((source, destination, context) => context.Mapper.Map<IEnumerable<ProductVariantInput>>(source.VariantsConnection?.Nodes ?? []));
		CreateMap<ProductVariantGQL, ProductVariantInput>()
			.ForMember(d => d.Position, o => o.Ignore())
			.ForMember(d => d.MediaId, o => o.Ignore())
			.ForMember(d => d.MediaSrc, o => o.Ignore())
			.ForMember(d => d.ProductId, o => o.Ignore())
			.ForMember(d => d.RequiresComponents, o => o.Ignore())
			.ForMember(d => d.InventoryQuantities, o => o.Ignore())
			.ForMember(d => d.IsTaxable, o => o.MapFrom(source => source.Taxable))
			.ForMember(d => d.Options, o => o.MapFrom(source => source.SelectedOptions.Select(selectedOption => selectedOption.Name)))
			.ForMember(d => d.Metafields, o => o.MapFrom(source => source.VariantMetafieldsConnection.Nodes))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductDataGQL, IEnumerable<ProductVariantsBulkInput>>()
			.ConvertUsing((source, destination, context) => context.Mapper.Map<IEnumerable<ProductVariantsBulkInput>>(source.VariantsConnection?.Nodes ?? []));
		CreateMap<ProductVariantGQL, ProductVariantsBulkInput>()
			.ForMember(d => d.MediaId, o => o.Ignore())
			.ForMember(d => d.MediaSrc, o => o.Ignore())
			.ForMember(d => d.IsTaxable, o => o.MapFrom(source => source.Taxable))
			.ForMember(d => d.InventoryQuantities, o => o.Ignore())
			.ForMember(d => d.OptionValues, o => o.MapFrom(source => source.SelectedOptions))
			.ForMember(d => d.Metafields, o => o.MapFrom(source => source.VariantMetafieldsConnection.Nodes))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<InventoryLevelGQL, InventorySetQuantitiesInput>()
			.ConvertUsing((source, destination, context) =>
			{
				InventorySetQuantitiesInput inventorySetQuantitiesInput = new()
				{
					Quantities = source.Quantities.Select(inventoryQuantityGQL => new InventoryQuantityInput()
					{
						InventoryItemId = inventoryQuantityGQL?.InventoryItemId?.ConvertIdToGid(ShopifyGraphQLConstants.Objects.InventoryItem),
						LocationId = inventoryQuantityGQL?.LocationId?.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Location),
						Quantity = inventoryQuantityGQL?.Quantity,
						CompareQuantity = inventoryQuantityGQL?.CompareQuantity,
					}),
					Name = source.InventoryChangeName,
					IgnoreCompareQuantity = source.IgnoreCompareQuantity,
					Reason = source.InventoryChangeReason
				};
				return inventorySetQuantitiesInput;
			});

		CreateMap<ProductDataGQL, IEnumerable<CreateMediaInput>>()
			.ConvertUsing((source, destination, context) => context.Mapper.Map<IEnumerable<CreateMediaInput>>(source.MediaConnection?.Nodes ?? []));
		CreateMap<MediaGQL, CreateMediaInput>()
			.ForMember(d => d.Alt, o => o.MapFrom(s => s.Alt))
			.ForMember(d => d.OriginalSource, o => o.MapFrom(s => s.Image.Url))
			.ForMember(d => d.ContentType, o => o.MapFrom(s => s.MediaContentType))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductDataGQL, IEnumerable<UpdateMediaInput>>()
			.ConvertUsing((source, destination, context) => context.Mapper.Map<IEnumerable<UpdateMediaInput>>(source.MediaConnection?.Nodes ?? []));
		CreateMap<MediaGQL, UpdateMediaInput>()
			.ForMember(d => d.Alt, o => o.MapFrom(s => s.Alt))
			.ForMember(d => d.PreviewImageSource, o => o.MapFrom(s => s.Image.Url))
			.ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<PublicationGQL, PublicationInput>()
			.ForMember(d => d.PublicationId, o => o.MapFrom(s => s.Id))
			.ForMember(d => d.PublishDate, o => o.MapFrom(s => s.PublicationDate))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<MetafieldGQL, MetafieldIdentifierInput>()
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductDataGQL, ProductSetInput>()
			.ForMember(d => d.Category, o => o.Ignore())
			.ForMember(d => d.DescriptionHtml, o => o.MapFrom(s => s.BodyHTML))
			.ForMember(d => d.GiftCardTemplateSuffix, o => o.Ignore())
			.ForMember(d => d.Metafields, o => o.MapFrom(s => s.MetafieldsConnection.Nodes))
			.ForMember(d => d.RedirectNewHandle, o => o.Ignore())
			.ForMember(d => d.RequiresSellingPlan, o => o.Ignore())
			.ForMember(d => d.ProductVariants, o => o.MapFrom(s => s.VariantsConnection.Nodes))
			.ForMember(d => d.Options, o => o.MapFrom(s => s.Options))
			.ForMember(d => d.SEO, o =>
			{
				o.PreCondition(s => s.Seo?.Description != null || s.Seo?.Title != null);
				o.MapFrom(s => s.Seo);
			})
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<ProductVariantGQL, ProductVariantSetInput>()
			.ForMember(d => d.InventoryQuantities, o => o.Ignore())
			.ForMember(d => d.IsTaxable, o => o.MapFrom(source => source.Taxable))
			.ForMember(d => d.Metafields, o => o.MapFrom(source => source.VariantMetafieldsConnection.Nodes))
			.ForMember(d => d.OptionValues, o => o.MapFrom(source => source.SelectedOptions))
			.ForMember(d => d.RequiresComponents, o => o.Ignore())
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
	}
}
