using Autofac;
using IdentityServer4.Models;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.API.GraphQL.DataRepository;
using PX.Commerce.Shopify.API.REST;
using PX.Commerce.Shopify.Sync.Processors.Utility;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Shopify
{
	public class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			Client shopifyAppClient = ShopifyAppConnectedApplication.ShopifyAppClientForRegistration();

			builder
				.RegisterInstance(shopifyAppClient)
				.Keyed<Client>(Guid.Parse(ShopifyAppConnectedApplication.ShopifyAppClientId));

			#region Rest Data Providers Factories
			builder.RegisterType<CustomerAddressRestDataProviderFactory>().As<ISPRestDataProviderFactory<IChildRestDataProvider<CustomerAddressData>>>();
			builder.RegisterType<CustomerRestDataProviderFactory>().As<ISPRestDataProviderFactory<ICustomerRestDataProvider<CustomerData>>>();
			builder.RegisterType<FulfillmentRestDataProviderFactory>().As<ISPRestDataProviderFactory<IFulfillmentRestDataProvider>>();
			builder.RegisterType<FulfillmentOrderRestDataProviderFactory>().As<ISPRestDataProviderFactory<IFulfillmentOrderRestDataProvider>>();
			builder.RegisterType<InventoryLevelRestDataProviderFactory>().As<ISPRestDataProviderFactory<IInventoryLevelRestDataProvider<InventoryLevelData>>>();
			builder.RegisterType<InventoryLocationRestDataProviderFactory>().As<ISPRestDataProviderFactory<IParentRestDataProvider<InventoryLocationData>>>();
			builder.RegisterType<OrderRestDataProviderFactory>().As<ISPRestDataProviderFactory<IOrderRestDataProvider>>();
			builder.RegisterType<ProductImageRestDataProviderFactory>().As<ISPRestDataProviderFactory<IChildRestDataProvider<ProductImageData>>>();
			builder.RegisterType<ProductRestDataProviderFactory>().As<ISPRestDataProviderFactory<IProductRestDataProvider<ProductData>>>();
			builder.RegisterType<ProductVariantRestDataProviderFactory>().As<ISPRestDataProviderFactory<IChildRestDataProvider<ProductVariantData>>>();
			builder.RegisterType<StoreRestDataProviderFactory>().As<ISPRestDataProviderFactory<IStoreRestDataProvider>>();
			#endregion

			#region Graph Data Provider Factories

			builder.RegisterType<InventoryGQLDataProviderFactory>().As<ISPGraphQLDataProviderFactory<IInventoryGQLDataProvider>>();
			builder.RegisterType<CompanyGQLDataProviderFactory>().As<ISPGraphQLDataProviderFactory<CompanyGQLDataProvider>>();
			builder.RegisterType<MetafieldsGQLDataProviderFactory>().As<ISPGraphQLDataProviderFactory<MetaFieldsGQLDataProvider>>();
			builder.RegisterType<OrderGQLDataProviderFactory>().As<ISPGraphQLDataProviderFactory<OrderGQLDataProvider>>();
			builder.RegisterType<CustomerGQLDataProviderFactory>().As<ISPGraphQLDataProviderFactory<CustomerGQLDataProvider>>();
			builder.RegisterType<ProductGQLDataProviderFactory>().As<ISPGraphQLDataProviderFactory<IProductGQLDataProvider>>();
			#endregion

			builder.RegisterType<CommerceLogProvider>().As<ICommerceLogProvider>();
			builder.RegisterType<ShopifyRestClientFactory>().As<IShopifyRestClientFactory>().SingleInstance();
			builder.RegisterType<SPGraphQLAPIClientFactory>().As<ISPGraphQLAPIClientFactory>().SingleInstance();
			builder.RegisterType<WebHookGQLDataProvider>().As<IWebHookGQLDataProvider>();
			builder.RegisterType<ShopGQLDataProvider>().As<IShopGQLDataProvider>();
			builder.RegisterType<SPMetafieldsMappingServiceFactory>().As<ISPMetafieldsMappingServiceFactory>();
			builder.RegisterType<MetaFieldsGQLDataProvider>().As<IMetafieldsGQLDataProvider>();
			builder.RegisterType<SPMetafieldsMappingService>().As<ISPMetafieldsMappingService>();
			builder.RegisterType<OrderGQLDataProviderFactory>().As<ISPGraphQLDataProviderFactory<OrderGQLDataProvider>>();
			builder.RegisterType<CustomerGQLDataProvider>().As<ICustomerGQLDataProvider>();
			builder.RegisterType<PriceListInternalDataProvider>().As<IPriceListInternalDataProvider>();
			builder.RegisterType<ProductImportSettingsBuilder>().As<IProductImportSettingsBuilder>();
			builder.RegisterType<AvailabilityProviderFactory>().As<IAvailabilityProviderFactory>();
			builder.RegisterType<CompanyGQLDataProvider>().As<ICompanyGQLDataProvider>();
			builder.RegisterType<FulfillmentOrderGQLDataProvider>().As<IFulfillmentOrderGQLDataProvider>();
			builder.RegisterType<FulfillmentGQLDataProvider>().As<IFulfillmentGQLDataProvider>();
			builder.RegisterType<OrderGQLDataProvider>().As<IOrderGQLDataProvider>();

			builder.RegisterType<ProductMediaDataProvider>().As<IProductMediaDataProvider>();
			builder.RegisterType<PriceListGQLDataProvider>().As<IPriceListDataGQLProvider>();
			builder.RegisterType<ProductGQLDataProvider>().As<IProductGQLDataProvider>();
			builder.RegisterType<InventoryGQLDataProvider>().As<IInventoryGQLDataProvider>();
			builder.RegisterType<SPImageDataProvider>().As<IImageDataProvider<SPImageProcessor>>();
			builder.RegisterType<SPOrderPaymentChargeService>().As<IPaymentChargeService<ChargeServiceParameters<IEnumerable<OrderTransactionFeeGQL>>, IEnumerable<OrderTransactionFeeGQL>>>();
			builder.RegisterType<SPPaymentMethodOrderFeeTypeService>().As<IPaymentMethodFeeTypeService>();
			builder.RegisterType<CustomerLocationResolverService>().As<ICustomerLocationResolverService>();
			builder.RegisterType<DraftOrderProvider>().As<IDraftOrderProvider>();
		}
	}
}
