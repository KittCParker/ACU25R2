using PX.Commerce.Core;
using PX.Data;
using System;
using System.Collections.Generic;
using PX.Commerce.Core.API;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// Data Provider interface to implement data provider for the Price List Processor.
	/// </summary>
	public interface IPriceListInternalDataProvider
	{
		/// <summary>
		/// Retrieve All Price Class records with/without specified PriceClassIds
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="priceClassIds"></param>
		/// <returns></returns>
		IEnumerable<PriceListSalesPrice> GetPriceClasses(PXGraph graph, List<string> priceClassIds = null);

		/// <summary>
		/// Retrieve the specified Price Class record
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="priceClassNoteId"></param>
		/// <returns></returns>
		PriceListSalesPrice GetPriceClass(PXGraph graph, Guid priceClassNoteId);

		/// <summary>
		/// Return the whole list of prices for a specified priceClass Id
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="priceClassNoteId"></param>
		/// <returns></returns>ConvertToStr
		IEnumerable<SalesPriceDetail> GetSalesPrices(PXGraph graph, Guid priceClassNoteId);

		/// <summary>
		/// Retrieve All Customer Locations associated with specified PriceClassId
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="priceClassId"></param>
		/// <returns></returns>
		IEnumerable<CustomerLocation> GetCustomerLocationsWithPriceClass(PXGraph graph, string priceClassId);

		/// <summary>
		/// Get the BCSyncDetails for all inventoryItems that exported to Shopify
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="operation"></param>
		/// <param name="inventoryIDs"></param>
		/// <returns></returns>
		IEnumerable<SaturatedSyncDetail> GetBCSyncDetailsForInventoryItem(PXGraph graph, ConnectorOperation operation, Guid?[] inventoryIDs);

		/// <summary>
		/// Get the BCSyncDetails for all Company Locations that exported to Shopify
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="operation"></param>
		/// <param name="customerLocationIDs"></param>
		/// <returns></returns>
		IEnumerable<BCSyncDetail> GetBCSyncDetailsForLocations(PXGraph graph, ConnectorOperation operation, Guid?[] customerLocationIDs);

		/// <summary>
		/// Get the BCSyncDetails for all matrix items from the TemplateItem that exported to Shopify
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="operation"></param>
		/// <param name="inventoryIDs"></param>
		/// <returns></returns>
		IEnumerable<BCSyncDetail> GetBCSyncDetailsForTemplateItem(PXGraph graph, ConnectorOperation operation, Guid?[] inventoryIDs);
	}
}
