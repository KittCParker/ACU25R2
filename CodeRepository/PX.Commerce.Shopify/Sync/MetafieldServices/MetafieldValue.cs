using PX.Commerce.Shopify.API.GraphQL;

namespace PX.Commerce.Shopify
{

	/// <summary>
	/// Holds the value, type and category of a metafield instance.
	/// </summary>
	public class MetafieldValue
	{

		public MetafieldValue(string value, MetafieldCategory category, ShopifyMetafieldType type, string originalShopifyType)
		{
			Value = value;
			Type = type;
			Category = category;
			OriginalShopifyType = originalShopifyType;
		}
		public string Value { get; private set; }
		private ShopifyMetafieldType Type { get; set; }
		public MetafieldCategory Category { get; private set; }
		public string OriginalShopifyType { get; private set; }

		public string GetShopifyType()
		{

			if (Type == ShopifyMetafieldType.NotSupportedShopifyType)
				return this.OriginalShopifyType;

			if ((Category == MetafieldCategory.List || Category == MetafieldCategory.jSonList) && Type != ShopifyMetafieldType.multi_line_text_field)
				return $"list.{Type.ToString()}";


			return Type.ToString();
		}
	}

}
