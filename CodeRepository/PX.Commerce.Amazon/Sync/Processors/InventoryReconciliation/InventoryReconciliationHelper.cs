#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using PX.Api;
using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using PX.Data;
using PX.Objects.IN;

namespace PX.Commerce.Amazon;

public class InventoryReconciliationHelper : BaseHelper
{
	private const string SemicolonSeperator = "; ";
	private const string CommaSeperator = ", ";
	private const string Trimmer = "...";

	public virtual Dictionary<string, (InventoryItem inventoryItem, string uom)> GetInventoryInfo(IEnumerable<(string? Sku, string? Asin, string? FnSku)> shipmentItems, string message, IMappedEntity mappedEntity)
	{
		List<string> erroredItems = new();
		Dictionary<string, (InventoryItem inventoryItem, string uom)> result = new();
		foreach ((string? Sku, string? Asin, string? FnSku) shipmentItem in shipmentItems)
		{
			(InventoryItem inventoryItem, string uom) item = _processor.GetHelper<AmazonHelper>().GetInventoryCDByExternID(shipmentItem.Sku, shipmentItem.Asin, shipmentItem.FnSku);
			if ((item.inventoryItem == null || (item.inventoryItem?.StkItem == false && item.inventoryItem?.KitItem == false) || item.inventoryItem?.IsTemplate == true) && message != null)
				erroredItems.Add(string.Join(CommaSeperator, shipmentItem.Sku, shipmentItem.FnSku));
			result[shipmentItem.Sku] = item;
		}

		if (erroredItems.Any() && message != null)
		{
			string errorMessage = PXMessages.LocalizeFormatNoPrefixNLA(message, erroredItems.JoinToString(SemicolonSeperator));
			Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(_processor.Operation, mappedEntity), errorMessage);
			throw new PXException( PXMessages.LocalizeFormatNoPrefixNLA(message, TrimMessage(erroredItems, SemicolonSeperator)));
		}

		return result;
	}

	public virtual DateTime? GetReportStartDate()
	{
		DateTime dateNow = DateTime.UtcNow;
		DateTime? minDate = _processor.GetBindingExt<BCBindingAmazon>().EarliestShipmentDate.ToDate();
		DateTime? calculatedDate = dateNow.Date.AddDays(-AmazonConstants.MaxLedgerReportDays);
		return (minDate > calculatedDate ? minDate : calculatedDate);
	}

	public virtual string TrimMessage(List<string> erroredItems, string seperator)
	{
		return (erroredItems.Take(5).JoinToString(string.Empty, seperator, erroredItems.Count > 5 ? Trimmer : string.Empty));
	}
}
