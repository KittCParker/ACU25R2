using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Objects.CA;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Amazon
{
	public class AmazonHelper : CommerceHelper
	{
		private string[] _itemStatuses = [InventoryItemStatus.Active, InventoryItemStatus.NoPurchases, InventoryItemStatus.NoRequest];

		///<inheritdoc />
		public override string[] GetUpdatableOrderStatuses()
			=> [
				PX.Objects.SO.Messages.Open,
				PX.Objects.SO.Messages.Hold,
				BCObjectsMessages.RiskHold,
				PX.Objects.SO.Messages.CreditHold];

		public virtual void SetFilterDate(FilterOrders filter, DateTime? minDateTime, DateTime? maxDateTime, DateTime? syncOrdersFrom)
		{
			if (minDateTime != null || maxDateTime != null)
			{
				DateTime? localMinDateTime = minDateTime?.ToDate();
				filter.LastUpdatedAfter = localMinDateTime >= syncOrdersFrom ? localMinDateTime : syncOrdersFrom;
				if (maxDateTime != null)
				{
					filter.LastUpdatedBefore = maxDateTime.ToDate();
				}
			}
			else if (syncOrdersFrom != null)
			{
				filter.CreatedAfter = syncOrdersFrom.Value;
			}
		}

		/// <summary>
		/// Creates a <see cref="TransactionFilter"/> for incremental operations.
		/// Adjusts the start date by subtracting 2 days to account for Amazon's 48-hour delay in financial event reporting.
		/// Sets the end date to 2 minutes before the request time, as required by Amazon.
		/// </summary>
		/// <param name="startDate">The start date for the filter.</param>
		/// <param name="endDate">The end date for the filter.</param>
		/// <param name="marketplaceId">The marketplace identifier.</param>
		/// <param name="transactionStatus">The transaction status to filter by.</param>
		/// <returns>A configured <see cref="TransactionFilter"/> for incremental operations.</returns>
		public virtual TransactionFilter GetTransactionFilterForIncrementalOperation(DateTime startDate, DateTime endDate, string marketplaceId, string transactionStatus)
		{
			TransactionFilter filter = new TransactionFilter() { MarketplaceId = marketplaceId, TransactionStatus = transactionStatus };

			int shiftedDays = WebConfig.GetInt(AmazonConstants.AmazonPaymentsFetchDaysBack, AmazonConstants.AmazonPaymentsFetchDaysBackDefaultValue);
			// Financial events might not include orders from the last 48 hours
			filter.PostedAfter = startDate.AddDays(-shiftedDays);

			//The date-time must be more than two minutes before the time of the request.
			filter.PostedBefore = endDate.AddMinutes(-2);

			return filter;
		}

		/// <summary>
		/// Creates a <see cref="TransactionFilter"/> for full operations.
		/// Sets both the start and end date to two minutes before the request time, as required by Amazon.
		/// </summary>
		/// <param name="startDate">The start date for the filter.</param>
		/// <param name="endDate">The end date for the filter.</param>
		/// <param name="marketplaceId">The marketplace identifier.</param>
		/// <param name="transactionStatus">The transaction status to filter by.</param>
		/// <returns>A configured <see cref="TransactionFilter"/> for full operations.</returns>
		public virtual TransactionFilter GetTransactionFilterForFullOperation(DateTime startDate, DateTime endDate, string marketplaceId, string transactionStatus)
		{
			TransactionFilter filter = new TransactionFilter() { MarketplaceId = marketplaceId, TransactionStatus = transactionStatus };

			//The date-time must be more than two minutes before the time of the request.
			filter.PostedAfter = startDate.AddMinutes(-2);

			//The date-time must be more than two minutes before the time of the request.
			filter.PostedBefore = endDate.AddMinutes(-2);

			return filter;
		}

		[Obsolete(BCMessages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public virtual string GetInventoryCDByExternID(string sku, string asin, string message, out string uom)
		{
			SearchInventoryItemOption searchInventoryItemOption = new()
			{
				ExternSku = sku,
				ExternName = asin,
				NotFoundMessage = message
			};
			SearchInventoryItemResult inventoryItemResult = GetInventoryCDByExternID(searchInventoryItemOption);

			uom = inventoryItemResult.UOM;
			return inventoryItemResult.InventoryCD;
		}

		public virtual SearchInventoryItemResult GetInventoryCDByExternID(SearchInventoryItemOption searchOption)
		{
			string[] currentAlternateIDs = (new string[] { searchOption.ExternSku, searchOption.ExternName, searchOption.AlternateSku }).WhereNotNull().ToArray();
			string notFoundMessage = searchOption.NotFoundMessage;

			var (item, calculateUOM) = GetInventoryCDByExternID(searchOption.ExternSku, searchOption.ExternName, currentAlternateIDs);

			if (item == null)
				throw new PXException(notFoundMessage, searchOption.ExternSku, searchOption.ExternName);

			return SearchInventoryItemResult.CreateFrom(item, calculateUOM);
		}

		private (InventoryItem, string) GetInventoryCDByExternID(string sku, string asin, string[] currentAlternateIDs)
		{
			Dictionary<string, string> crossrefUOMs = new Dictionary<string, string>();

			InventoryItem item = TryGetInventoryByInventoryCD(currentAlternateIDs);

			if (item == null && (sku != null || asin != null)) //Search by cross references
			{
				InventoryItem itemCandidate = null;
				HashSet<string> matchItems = new();
				foreach (PXResult<INItemXRef, InventoryItem> result in PXSelectJoin<
					INItemXRef,
					InnerJoin<InventoryItem,
						On<INItemXRef.inventoryID, Equal<InventoryItem.inventoryID>>>,
					Where<INItemXRef.alternateType, Equal<INAlternateType.global>,
						And<INItemXRef.alternateID, In<Required<INItemXRef.alternateID>>,
							And<InventoryItem.itemStatus, In<Required<InventoryItem.itemStatus>>>>>>
					.Select(this, currentAlternateIDs, _itemStatuses))
				{
					if (itemCandidate != null && itemCandidate.InventoryID != result.GetItem<InventoryItem>().InventoryID)
					{
						matchItems.Add(result.GetItem<InventoryItem>().InventoryCD.Trim());
						continue;
					}

					itemCandidate = result.GetItem<InventoryItem>();
					matchItems.Add(result.GetItem<InventoryItem>().InventoryCD.Trim());
					INItemXRef crossrefCandidate = result.GetItem<INItemXRef>();
					crossrefUOMs.Add(crossrefCandidate?.AlternateID.ToUpper().Trim(), crossrefCandidate?.UOM);
				}

				if (matchItems.Count > 1)
					throw new PXException(AmazonMessages.MultipleItemsSameCrossRefAmazon, string.IsNullOrEmpty(sku) ? asin : sku, string.Join(", ", matchItems));

				item = itemCandidate;
			}

			string uom = GetUOMFromCrossRefs(crossrefUOMs, currentAlternateIDs);
			uom = string.IsNullOrWhiteSpace(uom) ? item?.SalesUnit?.Trim() : uom;

			return (item, uom);
		}

		public virtual (InventoryItem inventoryItem, string uom) GetInventoryCDByExternID(string sku, string asin, string fsku)
		{
			string[] currentAlternateIDs = [sku.Trim().ToUpper(), fsku.Trim().ToUpper(), asin.Trim().ToUpper()];
			var (item, calcultedUOM) = GetInventoryCDByExternID(sku, asin, currentAlternateIDs);

			return (item, calcultedUOM);
		}

		public virtual InventoryItem TryGetInventoryByInventoryCD(string[] searchValues)
		{
			var inventoryItems = PXSelect<
							InventoryItem,
							Where<InventoryItem.inventoryCD, In<Required<InventoryItem.inventoryCD>>,
								And<InventoryItem.itemStatus, In<Required<InventoryItem.itemStatus>>>>>
							.Select(this, searchValues, _itemStatuses)
							.RowCast<InventoryItem>().ToHashSet();

			foreach (var value in searchValues)
			{
				var matchedItem = inventoryItems.FirstOrDefault(x => string.Equals(x.InventoryCD.Trim(), value, StringComparison.OrdinalIgnoreCase));
				if (matchedItem is not null)
				{
					return matchedItem;
				}
			}

			return null;
		}

		public virtual string GetUOMFromCrossRefs(Dictionary<string, string> crossrefUOMs, string[] identifiers)
		{
			foreach (var identifier in identifiers)
			{
				crossrefUOMs.TryGetValue(identifier, out string uom);
				if (!string.IsNullOrWhiteSpace(uom)) return uom;
			}

			return string.Empty;
		}

		public virtual BCPaymentMethods GetPaymentMethodMapping(string gateway, string currency, out string cashAccount, bool throwError = true)
		{
			cashAccount = null;
			BCPaymentMethods result = null;
			if (!PaymentMethods().Any(x => string.Equals(currency, x.StoreCurrency, StringComparison.OrdinalIgnoreCase) && string.Equals(x.StorePaymentMethod, gateway, StringComparison.OrdinalIgnoreCase)))
			{
				PXCache cache = base.Caches[typeof(BCPaymentMethods)];
				BCPaymentMethods newMapping = new BCPaymentMethods()
				{
					BindingID = _processor.Operation.Binding,
					StoreCurrency = currency,
					StorePaymentMethod = gateway.ToUpper(),
					Active = true,
				};
				newMapping = (BCPaymentMethods)cache.Insert(newMapping);
				cache.Persist(newMapping, PXDBOperation.Insert);
				if (throwError)
					throw new PXException(BCMessages.OrderPaymentMethodIsMissing, gateway?.ToUpper(), null, currency);
			}
			else if (!PaymentMethods().Any(x => string.Equals(currency, x.StoreCurrency, StringComparison.OrdinalIgnoreCase) && string.Equals(x.StorePaymentMethod, gateway, StringComparison.OrdinalIgnoreCase) && x.Active == true))
			{
				if (throwError)// note this parameter is passed as false for refunds
					throw new PXException(BCMessages.OrderPaymentMethodIsMissing, gateway?.ToUpper(), null, currency);
				return null;
			}
			else
			{
				result = PaymentMethods().FirstOrDefault(x => string.Equals(currency, x.StoreCurrency, StringComparison.OrdinalIgnoreCase) && string.Equals(x.StorePaymentMethod, gateway, StringComparison.OrdinalIgnoreCase) && x.Active == true);

				CashAccount ca = PXSelect<CashAccount, Where<CashAccount.cashAccountID, Equal<Required<CashAccount.cashAccountID>>>>.Select(this, result?.CashAccountID);

				cashAccount = ca?.CashAccountCD;

				if (cashAccount == null || result?.PaymentMethodID == null)
				{
					throw new PXException(BCMessages.OrderPaymentMethodIsMissing, gateway?.ToUpper(), null, currency);
				}
			}

			return result;
		}

		public virtual (string InventoryCD, string UOM) GetInventoryCDForGiftWrap(int? giftWrapInventoryID)
		{
			InventoryItem inventory = PX.Objects.IN.InventoryItem.PK.Find(this, giftWrapInventoryID);
			return (inventory?.InventoryCD?.Trim() ?? string.Empty, inventory?.BaseUnit?.Trim() ?? string.Empty);
		}

		public virtual (string InventoryCD, string UOM) GetInventoryCDForShippingItem(int? shippingInventoryID)
		{
			if (shippingInventoryID == null)
			{
				throw new PXException(AmazonMessages.TheShippingItemIsNotSpecified);
			}

			InventoryItem inventory = PX.Objects.IN.InventoryItem.PK.Find(this, shippingInventoryID);

			if (inventory?.InventoryCD == null)
				throw new PXException(AmazonMessages.ShippingPriceItemDoesNotExist);

			return (inventory.InventoryCD.Trim(), inventory.BaseUnit.Trim());
		}
	}
}
