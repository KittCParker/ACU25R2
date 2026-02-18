using PX.Commerce.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Provides functionality for performing CRUD tasks with priceList in an external system.
	/// </summary>
	public interface IPriceListDataGQLProvider : IGQLDataProviderBase
	{
		/// <summary>
		/// Create a new catalog in the store.
		/// </summary>
		/// <param name="catalogInput"></param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The created catalog.</returns>
		public Task<CompanyLocationCatalogGQL> CreateCatalog(CatalogCreateInput catalogInput, CancellationToken cancellationToken = default);

		/// <summary>
		/// Update a catalog in the store.
		/// </summary>
		/// <param name="catalogId">Catalog ID</param>
		/// <param name="catalogInput"></param>
		/// <param name="cancellationToken"></param>
		/// <returns>The updated catalog</returns>
		public Task<CompanyLocationCatalogGQL> UpdateCatalog(string catalogId, CatalogUpdateInput catalogInput, CancellationToken cancellationToken = default);

		/// <summary>
		/// Delete a catalog in the store
		/// </summary>
		/// <param name="catalogId">Catalog ID</param>
		/// <param name="deleteDependentResources"></param>
		/// <param name="cancellationToken"></param>
		/// <returns>The deleted catalog ID</returns>
		public Task<string> DeleteCatalog(string catalogId, bool deleteDependentResources = true, CancellationToken cancellationToken = default);

		/// <summary>
		/// Create a new Publication
		/// </summary>
		/// <param name="publicationInput"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public Task<PublicationGQL> CreatePublication(PublicationCreateInput publicationInput, CancellationToken cancellationToken = default);

		/// <summary>
		/// Invoke https://shopify.dev/docs/api/admin-graphql/2024-10/mutations/publicationUpdate
		/// </summary>
		/// <returns>Updated publication.</returns>
		public Task<PublicationGQL> UpdatePublication(string publicationId, List<string> publishablesToAdd, List<string> publishablesToRemove, CancellationToken cancellationToken = default);

		/// <summary>
		/// Create a new priceList in the store.
		/// </summary>
		/// <param name="priceListInput"></param>
		/// <param name="cancellationToken"></param>
		/// <returns>The created PriceList</returns>
		public Task<PriceListGQL> CreatePriceList(PriceListCreateInput priceListInput, CancellationToken cancellationToken = default);

		/// <summary>
		/// Update a PriceList in the store
		/// </summary>
		/// <param name="priceListId">PriceList ID</param>
		/// <param name="priceListInput"></param>
		/// <param name="cancellationToken"></param>
		/// <returns>The updated PriceList</returns>
		public Task<PriceListGQL> UpdatePriceList(string priceListId, PriceListUpdateInput priceListInput, CancellationToken cancellationToken = default);

		/// <summary>
		/// Delete a PriceList in the store
		/// </summary>
		/// <param name="priceListId"></param>
		/// <param name="cancellationToken"></param>
		/// <returns>The deleted PriceList ID</returns>
		public Task<string> DeletePriceList(string priceListId, CancellationToken cancellationToken = default);

		/// <summary>
		/// Get Catalogs in the store with/without filter string
		/// </summary>
		/// <param name="filter">The query filter.</param>
		/// <param name="includedSubFields">The value that defines if the subfields to be included.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <param name="specifiedFieldsOnly">The list of fields to be included.</param>
		/// <returns>The list of catalogs.</returns>
		public Task<IEnumerable<CompanyLocationCatalogGQL>> GetCatalogs(IGQLFilter filter, bool includedSubFields = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

		/// <summary>
		/// Get PriceLists in the store with/without filter string
		/// </summary>
		/// <param name="filter">The query filter.</param>
		/// <param name="includedSubFields">The value that defines if the subfields to be included.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <param name="specifiedFieldsOnly">The list of fields to be included.</param>
		/// <returns>The price lists.</returns>
		public Task<IEnumerable<PriceListGQL>> GetPriceLists(IGQLFilter filter, bool includedSubFields = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

		/// <summary>
		/// Get the Catalog by ID
		/// </summary>
		/// <param name="id"></param>
		/// <param name="withSubFields"></param>
		/// <param name="cancellationToken"></param>
		/// <param name="specifiedFieldsOnly"></param>
		/// <returns></returns>
		public  Task<CompanyLocationCatalogGQL> GetCatalogByID(string id, bool withSubFields = true, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);


		/// <summary>
		/// Get the PriceList by ID
		/// </summary>
		/// <param name="id"></param>
		/// <param name="withSubFields"></param>
		/// <param name="withSubConnections"></param>
		/// <param name="cancellationToken"></param>
		/// <param name="specifiedFieldsOnly"></param>
		/// <returns></returns>
		public Task<PriceListGQL> GetPriceListByID(string id, bool withSubFields = true, bool withSubConnections = false, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

		/// <summary>
		/// Get the Publication by ID
		/// </summary>
		/// <param name="id"></param>
		/// <param name="withSubFields"></param>
		/// <param name="cancellationToken"></param>
		/// <param name="specifiedFieldsOnly"></param>
		/// <returns></returns>
		public Task<PublicationGQL> GetPublicationById(string id, bool withSubFields = true, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

		/// <summary>
		/// Get the Shop info
		/// </summary>
		/// <param name="cancellationToken"></param>
		/// <param name="specifiedFieldsOnly"></param>
		/// <returns></returns>
		public Task<ShopGQL> GetShop(CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);

		/// <summary>
		/// Updates the context of a catalog.
		/// </summary>
		/// <param name="catalogId">The ID of the catalog for which to update the context.</param>
		/// <param name="contextToAdd">The contexts to add to the catalog.</param>
		/// <param name="contextToRemove">The contexts to remove from the catalog.</param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public Task<CompanyLocationCatalogGQL> UpdateCatalogContext(string catalogId, CatalogContextInput contextToAdd = null, CatalogContextInput contextToRemove = null, CancellationToken cancellationToken = default);

		/// <summary>
		///  Updates quantity pricing on a price list.
		/// </summary>
		/// <param name="priceListID"></param>
		/// <param name="QuantityPricingByVariantUpdateInput"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		public Task<IEnumerable<ProductVariantGQL>>  UpdateQuantityPricingByVariant(string priceListID, QuantityPricingByVariantUpdateInput quantityRuleInput,
			CancellationToken cancellationToken = default);

		/// <summary>
		/// Gets the list of publications.
		/// </summary>
		/// <param name="queryConfig">The GQL query config.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		/// <param name="specifiedFieldsOnly">The list of fields to be fetched.</param>
		/// <returns>The list of publications.</returns>
		Task<IEnumerable<PublicationGQL>> GetPublicationsAsync(GraphQLQueryBuilderConfig queryConfig = GraphQLQueryBuilderConfig.Default, CancellationToken cancellationToken = default, params string[] specifiedFieldsOnly);
	}
}
