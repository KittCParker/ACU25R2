using System;

namespace PX.Commerce.Shopify
{
	public static class ShopifyConstants
	{
		//Constant Value
		public const int ApiCallLimitDefault = 2;
		public const int ApiCallLimitPlus = 4;
		public const int ProductOptionsLimit = 3;
		public const int ProductVarantsLimit = 2048;
		public const string ShopifyConnector = "SPC";
		public const string ShopifyName = "Shopify";
		public const string ShopifyCarrier = "Carrier";
		public const string ShopifyDefaultID = "0";

		[Obsolete("The API version is not supported since version 2023R120 or later")]
		public const string ApiVersion_202404 = "2024-04";
		[Obsolete("The API version is not supported since version 2023R218 or later")]
		public const string ApiVersion_202407 = "2024-07";
		[Obsolete("The API version is not supported since version 2023R219 or later")]
		public const string ApiVersion_202410 = "2024-10";
		[Obsolete("The API version is not supported since version 2024R120 or later")]
		public const string ApiVersion_202501 = "2025-01";
		[Obsolete("The API version is not supported since version 2025R2 or later")]
		public const string ApiVersion_202504 = "2025-04";
		[Obsolete("The API version is not supported since version 2026R1 or later")]
		public const string ApiVersion_202507 = "2025-07";
		public const string ApiVersion_202510 = "2025-10";
		public const string InventoryManagement_Shopify = "shopify";

		public const string ValueType_SingleString = "single_line_text_field";
		public const string ValueType_MultiString = "multi_line_text_field";
		public const string Variant = "Variant";
		public const string Order = "Order";
		public const string POSSource = "pos";
		public const string ProductImage = "ProductImage";
		public const string Bogus = "bogus";
		public const string GiftNote = "gift-note";
		public const string ShopifyPayments = "shopify_payments";
		public const string ShopifyInstallments = "shop_pay_installments";
		public const string ShopCash = "shop_cash";
		public const string GiftCard = "gift_card";
		public const string Action = "action";
		public const string GiftCardID = "gift_card_id";
		public const string GiftCardLastCharacters = "gift_card_last_characters";
		public const string ExternalDiscount = "External Discount";
		public const string TikTokPayments = "TikTok_Payments";
		public const string TipItemTitle = "Tip";
		public const string ShopCashPayments = "shop_cash";
		public const string AuthorizeNet = "Authorize.Net";

		public const string CommerceShopifyMaxAttempts = "CommerceShopifyMaxApiCallAttempts";
		public const string CommerceShopifyDelayTimeIfFailed = "CommerceShopifyApiCallDelayTimeIfFailed";
		public const string XShopifyAccessToken = "X-Shopify-Access-Token";
		public const string ShopifyAPIVersion = "CommerceShopifyApiVersion";

		//Shopify roles names - must not be in the BCCaptions as these strings must not be translated.
		public const string ShopifyLocationAdmin = "Location admin"; //Translated to Admin in the ERP
		public const string ShopifyOrderingOnly = "Ordering only"; // Translated to User in the ERP

		public const string ShopifyWeightUnitOz = "oz";
		public const string ShopifyWeightUnitKg = "kg";
		public const string ShopifyWeightUnitGr = "g";
		public const string ShopifyWeightUnitLb = "lb";

		public const decimal ShopifyWeightUnitOzToKg = 0.0283495m;
		public const decimal ShopifyWeightUnitGrToKg = 0.001m;

		public const string RegularProductDefaultOptionName = "Title";
		public const string ERPOrderStatus = "AcuOrderStatus";
		public const int ShopifyCurrencyRateDecimals = 6;//As shopify currency has 6 decimal places

		public static class AdditionalInfoKeys
		{
			public const string Topic = "X-Shopify-Topic";
			public const string HmacSHA256 = "X-Shopify-Hmac-Sha256";
			public const string ApiVersion = "X-Shopify-API-Version";
			public const string ShopDomain = "X-Shopify-Shop-Domain";
			public const string BindingId = "bindingId";
		}
	}

	public static class PaymentMethodName
	{
		public const string Card = "CARD";
	}

	public static class ShopifyGraphQLConstants
	{
		public const string TokenHeaderName = "X-Shopify-Access-Token";
		public const string Endpoint = "{0}/api/{1}/graphql.json";
		public const string Cost = "cost";
		public const string OWNERTYPE_PRODUCT = "PRODUCT";
		public const string OWNERTYPE_PRODUCTVARIANT = "PRODUCTVARIANT";
		public const string OWNERTYPE_CUSTOMER = "CUSTOMER";
		public const string OWNERTYPE_ORDER = "ORDER";
		public const int BreakQtyLimit = 11;
		public const string DefaultVariantOptionValue = "Default Title";
		public const string DefaultVariantOptionName = "Title";
		public const string HasOnlyDefaultVariantFilterName = "has_only_default_variant";
		public const string VarianProductIdtFilterName = "product_id";
		public const string ExceptionExtensionCodeKey = "code";
		public const string ExceptionExtensionTooManyRequestsForProduct = "TOO_MANY_PARALLEL_REQUESTS_FOR_THIS_PRODUCT";
		public const string ExceptionExtensionThrottled = "THROTTLED";
		public const string ExceptionExtensionInternalServerError = "INTERNAL_SERVER_ERROR";

		public static class Objects
		{
			public const string Company = "Company";
			public const string CompanyLocationCatalog = "CompanyLocationCatalog";
			public const string CompanyContact = "CompanyContact";
			public const string CompanyLocation = "CompanyLocation";
			public const string Customer = "Customer";
			public const string DraftOrder = "DraftOrder";
			public const string Fulfillment = "Fulfillment";
			public const string FulfillmentOrder = "FulfillmentOrder";
			public const string LineItem = "LineItem";
			public const string Location = "Location";
			public const string Order = "Order";
			public const string Refund = "Refund";
			public const string OrderTransaction = "OrderTransaction";
			public const string MailingAddress = "MailingAddress";
			public const string Product = "Product";
			public const string ProductVariant = "ProductVariant";
			public const string PriceList = "PriceList";
			public const string WebhookSubscription = "WebhookSubscription";
			public const string InventoryItem = "InventoryItem";
			public const string MediaImage = "MediaImage";
			public const string Publication = "Publication";
			public const string PaymentTermsTemplate = "PaymentTermsTemplate";
		}

		public static class ModuleNames
		{
			public const string CustomerAddress = "CustomerAddress";
		}
	}

}
