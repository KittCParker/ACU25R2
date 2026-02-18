using PX.Commerce.Core.API;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The package that includes all input data for creating/updating/deleting Catalog, PriceList and PriceListPrice
	/// </summary>
	public class PriceListMutationPackage
	{
		public CatalogCreateInput CatalogCreation { get; set; }

		public CatalogUpdateInput CatalogUpdate { get; set; }

		public CatalogContextInput ContextUpdateToAdd { get; set; }

		public string CatalogId { get; set; }

		public PriceListCreateInput PriceListCreation { get; set; }

		public PriceListUpdateInput PriceListUpdate { get; set; }

		public string PriceListId { get; set; }

		public string PriceListName { get; set; }

		public List<PriceListPriceInput> PriceListPriceInputs { get; set; } = new List<PriceListPriceInput>();

		public QuantityPricingByVariantUpdateInput QuantityPricingByVariantUpdateInput { get; set; } 

		public List<string> VariantsToDelete { get; set; } = new List<string>();

		public CompanyLocationCatalogGQL CatalogData { get; set; }

		public PriceListGQL PriceListData { get; set; }

		public PriceListGQL ExistingPriceListData { get; set; }

		public bool PriceListToDelete { get; set; }

		public bool PriceListToArchived { get; set; }

		public IEnumerable<ProductVariantGQL> PriceListPriceDetails { get; set; } = new List<ProductVariantGQL>();

		public Dictionary<string, List<SalesPriceDetail>> SalesPriceMappings { get; set; } = new Dictionary<string, List<SalesPriceDetail>>();

		public string CustomerPriceClass { get; set; }

		public List<string> ExternalProductIdsToPersist { get; } = new();

		public List<string> ProductIdsAlreadyPresent { get; } = new();

		public List<string> ProductIdsWithExpiredPrices { get; } = new();
	}
}
