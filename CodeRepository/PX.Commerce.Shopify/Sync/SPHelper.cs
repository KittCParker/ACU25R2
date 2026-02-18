using Newtonsoft.Json.Linq;
using PX.Api;
using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.API.REST;
using PX.Commerce.Shopify.Utilities;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CA;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// Provides external system agnostic helper functions to Shopify.
	/// </summary>
	public class SPHelper : CommerceHelper
	{
		#region Inventory

		[Obsolete(BCMessages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public virtual string GetInventoryCDByExternID(String productID, String variantID, String sku, String description, bool? isGiftCard, out string uom, out string alternateID)
		{
			return GetInventoryCDByExternID(productID, variantID, sku, description, isGiftCard, out uom, out alternateID, out string itemStatus);
		}

		[Obsolete(BCMessages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public virtual String GetInventoryCDByExternID(String productID, String variantID, String sku, String description, bool? isGiftCard, out string uom, out string alternateID, out string itemStatus)
		{
			return GetInventoryCDByExternID(productID, variantID, sku, description, isGiftCard, out uom, out alternateID, out itemStatus, out var _, out var _, out _);
		}

		[Obsolete(BCMessages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public virtual String GetInventoryCDByExternID(String productID, String variantID, String sku, String description, bool? isGiftCard, out string uom, out string alternateID, out string itemStatus, out bool? stkItem, out bool? nonStockShip)
			=> GetInventoryCDByExternID(productID, variantID, sku, description, isGiftCard, out uom, out alternateID, out itemStatus, out stkItem, out nonStockShip, out _);

		[Obsolete(BCMessages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public virtual String GetInventoryCDByExternID(String productID, String variantID, String sku, String description, bool? isGiftCard, out string uom, out string alternateID, out string itemStatus, out bool? stkItem, out bool? nonStockShip, out int? inventoryID)
		{
			SearchInventoryItemOption searchInventoryItemOption = new()
			{
				ExternProductId = productID,
				ExternVariantId = variantID,
				ExternSku = sku,
				ExternName = description,
				IsGiftCard = isGiftCard,
			};
			SearchInventoryItemResult inventoryItemResult = GetInventoryCDByExternID(searchInventoryItemOption);

			uom = inventoryItemResult.UOM;
			alternateID = inventoryItemResult.AlternateID;
			itemStatus = inventoryItemResult.ItemStatus;
			stkItem = inventoryItemResult.IsStockItem;
			nonStockShip = inventoryItemResult.NonStockShip;
			inventoryID = inventoryItemResult.InventoryID;

			return inventoryItemResult.InventoryCD;
		}

		public virtual SearchInventoryItemResult GetInventoryCDByExternID(SearchInventoryItemOption searchOption)
		{
			if (searchOption.IsGiftCard == true)
			{
				Int32? giftCertItem = _processor.GetBindingExt<BCBindingExt>().GiftCertificateItemID;
				PX.Objects.IN.InventoryItem inventory = giftCertItem != null ? PX.Objects.IN.InventoryItem.PK.Find(this, giftCertItem) : null;
				if (inventory?.InventoryCD == null)
					throw new PXException(ShopifyMessages.NoGiftCertificateItem);

				return SearchInventoryItemResult.CreateFrom(inventory);
			}

			String priorityUOM = null, alternateID = null;
			PX.Objects.IN.InventoryItem item = null;
			if (!string.IsNullOrEmpty(searchOption.ExternProductId) && !string.IsNullOrEmpty(searchOption.ExternVariantId))
			{
				item = PXSelectJoin<
					PX.Objects.IN.InventoryItem,
					InnerJoin<BCSyncDetail,
						On<PX.Objects.IN.InventoryItem.noteID, Equal<BCSyncDetail.localID>>,
					InnerJoin<BCSyncStatus,
						On<BCSyncStatus.syncID, Equal<BCSyncDetail.syncID>>>>,
					Where<BCSyncStatus.connectorType, Equal<Required<BCSyncStatus.connectorType>>,
						And<BCSyncStatus.bindingID, Equal<Required<BCSyncStatus.bindingID>>,
						And2<
							Where<BCSyncStatus.entityType, Equal<Required<BCSyncStatus.entityType>>,
								Or<BCSyncStatus.entityType, Equal<Required<BCSyncStatus.entityType>>,
								Or<BCSyncStatus.entityType, Equal<Required<BCSyncStatus.entityType>>>>>,
							And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>,
							And<BCSyncDetail.externID, Equal<Required<BCSyncDetail.externID>>,
							And<InventoryItem.inventoryCD, Equal<Required<InventoryItem.inventoryCD>>>>>>>>>
					.Select(this, _processor.Operation.ConnectorType, _processor.Operation.Binding, BCEntitiesAttribute.StockItem, BCEntitiesAttribute.NonStockItem, BCEntitiesAttribute.ProductWithVariant, searchOption.ExternProductId, searchOption.ExternVariantId, searchOption.ExternSku);

			}
			if (item == null) //Search by SKU
			{
				item = InventoryItem.UK.Find(this, string.IsNullOrEmpty(searchOption.ExternSku) ? searchOption.ExternName : searchOption.ExternSku);
			}

			string[] unacceptableStatuses = { InventoryItemStatus.Inactive, InventoryItemStatus.MarkedForDeletion, InventoryItemStatus.NoSales };

			if (item != null && (item.ItemStatus.IsIn(unacceptableStatuses)))
			{
				throw new PXException(BCMessages.InventoryInvalidStatus, string.IsNullOrEmpty(searchOption.ExternSku) ? searchOption.ExternName : searchOption.ExternSku, Processor.GetBinding().BindingName, item.InventoryCD.Trim());
			}

			if (item == null && (searchOption.ExternSku != null || searchOption.ExternName != null)) //Search by cross references
			{
				List<InventoryItem> matchActiveItems = new List<InventoryItem>();
				List<InventoryItem> matchOtherItems = new List<InventoryItem>();
				PX.Objects.IN.InventoryItem itemCandidate = null;
				PX.Objects.IN.INItemXRef crossrefCandidate = null;

				foreach (PXResult<PX.Objects.IN.INItemXRef, PX.Objects.IN.InventoryItem> result in
					SelectFrom<PX.Objects.IN.INItemXRef>.InnerJoin<PX.Objects.IN.InventoryItem>
					.On<PX.Objects.IN.INItemXRef.inventoryID.IsEqual<PX.Objects.IN.InventoryItem.inventoryID>>
					.Where<Brackets<PX.Objects.IN.INItemXRef.alternateType.IsEqual<INAlternateType.global>
								.Or<PX.Objects.IN.INItemXRef.alternateType.IsEqual<INAlternateType.externalSku>>>
								.And<PX.Objects.IN.INItemXRef.alternateID.IsEqual<@P.AsString>>>
								.View.Select(this, string.IsNullOrEmpty(searchOption.ExternSku) ? searchOption.ExternName : searchOption.ExternSku))
				{
					var currentItem = result.GetItem<PX.Objects.IN.InventoryItem>();

					if (currentItem.ItemStatus.IsIn(unacceptableStatuses))
					{
						matchOtherItems.Add(currentItem);
					}
					else
					{
						matchActiveItems.Add(currentItem);

						if (matchActiveItems.Count == 1)
						{
							crossrefCandidate = result.GetItem<PX.Objects.IN.INItemXRef>();
							itemCandidate = currentItem;
						}
					}
				}

				if (matchActiveItems.Count > 1)
					throw new PXException(BCMessages.MultipleItemsSameCrossRefSP, searchOption.ExternSku, Processor.GetBinding().BindingName,
						string.Join(", ", matchActiveItems.Select(x => x.InventoryCD.Trim())));
				else if (matchActiveItems.Count == 0)
				{
					if (matchOtherItems.Count == 1)
						throw new PXException(BCMessages.SingleItemOtherStatusCrossRefSP, searchOption.ExternSku, Processor.GetBinding().BindingName,
							string.Join(", ", matchOtherItems.Select(x => x.InventoryCD.Trim())));
					else if (matchOtherItems.Count > 1)
						throw new PXException(BCMessages.MultipleOtherItemsSameCrossRefSP, searchOption.ExternSku, Processor.GetBinding().BindingName,
							string.Join(", ", matchOtherItems.Select(x => x.InventoryCD.Trim())));
				}

				item = itemCandidate;
				priorityUOM = crossrefCandidate?.UOM;
				alternateID = crossrefCandidate?.AlternateID;
			}

			if (item == null)
				throw new PXException(BCMessages.InventoryNotFound, string.IsNullOrEmpty(searchOption.ExternSku) ? searchOption.ExternName : searchOption.ExternSku, Processor.GetBinding().BindingName);

			return SearchInventoryItemResult.CreateFrom(item, priorityUOM, alternateID);
		}

		public virtual String GetProductExternIDByProductCD(String inventoryCD, out string uom)
		{
			uom = null;
			string productID = null, variantID = null;
			BCBinding binding = _processor.GetBinding();
			foreach (PXResult status in PXSelectJoin<
				BCSyncStatus,
				InnerJoin<BCSyncDetail,
					On<BCSyncDetail.syncID, Equal<BCSyncStatus.syncID>>,
				InnerJoin<PX.Objects.IN.InventoryItem,
					On<PX.Objects.IN.InventoryItem.noteID, Equal<BCSyncDetail.localID>>>>,
				Where<BCSyncStatus.connectorType, Equal<Required<BCSyncStatus.connectorType>>,
					And<BCSyncStatus.bindingID, Equal<Required<BCSyncStatus.bindingID>>,
					And<BCSyncDetail.entityType, Equal<Required<BCSyncDetail.entityType>>,
					And<PX.Objects.IN.InventoryItem.inventoryCD, Equal<Required<PX.Objects.IN.InventoryItem.inventoryCD>>>>>>>
				.Select(this, binding.ConnectorType, binding.BindingID, BCEntitiesAttribute.Variant, inventoryCD))
			{
				PX.Objects.IN.InventoryItem item = status.GetItem<PX.Objects.IN.InventoryItem>();
				BCSyncDetail variantStatus = status.GetItem<BCSyncDetail>();
				BCSyncStatus parentStatus = status.GetItem<BCSyncStatus>();

				if (variantStatus.ExternID == null) throw new PXException(BCMessages.InvenotryNotSyncronized, inventoryCD);
				if (item?.ItemStatus == PX.Objects.IN.INItemStatus.Inactive) throw new PXException(BCMessages.InvenotryInactive, inventoryCD);

				uom = item?.SalesUnit?.Trim();

				if (variantStatus?.ExternID != null && parentStatus?.ExternID != null)
				{
					variantID = variantStatus.ExternID;
					productID = parentStatus.ExternID;
				}
			}

			if (productID == null)
			{
				var ExternProductVariantData = PXContext.GetSlot<List<ProductVariantData>>(nameof(ProductVariantData));
				var matchedFirstVariant = ExternProductVariantData?.FirstOrDefault(x => string.Equals(x.Sku, inventoryCD, StringComparison.OrdinalIgnoreCase));
				if (matchedFirstVariant != null)
				{
					productID = matchedFirstVariant.ProductId.ToString();
					variantID = matchedFirstVariant.Id.ToString();
				}
			}

			if (productID == null || variantID == null) throw new PXException(BCMessages.InvenotryNotSyncronized, inventoryCD);

			return new object[] { productID, variantID }.KeyCombine();
		}

		/// <summary>
		/// Calculates the remaining unfulfilled quantity for a specific line item across a collection of fulfillment orders.
		/// </summary>
		/// <param name="fulfillmentOrderGQLs">A collection of <see cref="FulfillmentOrderGQL"/> objects representing fulfillment orders.</param>
		/// <param name="lineItemGid">The globally unique identifier (GID) of the line item to check.</param>
		/// <returns>
		/// The total remaining quantity to be fulfilled for the specified line item across all valid fulfillment orders.
		/// Returns 0 if the collection is null or empty, or if no matching line items are found.
		/// </returns>
		public virtual int CalculateRemainingUnfufilledQuantity(IEnumerable<FulfillmentOrderGQL> fulfillmentOrderGQLs, string lineItemGid)
		{
			if (fulfillmentOrderGQLs.IsNullOrEmpty())
				return 0;

			IEnumerable<FulfillmentOrderLineItemGQL> validFulfillmentOrderLineItemsList = fulfillmentOrderGQLs
				.Where(fulfillmentOrder => fulfillmentOrder.Status.IsIn(FulfillmentOrderStatusGQL.Open, FulfillmentOrderStatusGQL.InProgress))?
				.SelectMany(fulfillmentOrder => fulfillmentOrder.FulfillmentOrderLineItemsList) ?? [];

			return validFulfillmentOrderLineItemsList
				.Where(fulfillmentOrderLineItem => fulfillmentOrderLineItem.LineItem.Id == lineItemGid)?
				.Sum(lineItem => lineItem.RemainingQuantity) ?? 0;
		}

		#endregion

		#region Taxes

		/// <summary>
		/// Checks tax ID substitution list and returns the substituted tax name if found.
		/// </summary>
		/// <param name="bindingExt">The binding of the store.</param>
		/// <param name="taxID">The tax ID to substitute.</param>
		/// <param name="taxRate">The tax rate to substitute.</param>
		/// <param name="countryCode">An optional country code to append to the tax name before substituting.</param>
		/// <param name="provinceCode">An optional province code to append to the tax name before substituting</param>
		/// <returns>The substituted tax ID if found or the original tax ID if not.</returns>
		[Obsolete(BCMessages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public virtual string GetSubstituteTaxName(BCBindingExt bindingExt, string taxID, decimal taxRate, string countryCode, string provinceCode)
		{
			string taxNameWithLocation = taxID + countryCode + provinceCode;
			string taxNameWithRate = string.Format("{0} {1}%", taxID, (taxRate * 100).ToString("G29"));
			List<string> possibleTaxNamesByPriority = [taxNameWithLocation, taxNameWithRate, taxID];
			string mappedTaxName = null;

			for (int i = 0; i < possibleTaxNamesByPriority.Count; i++)
			{
				string searchedTax = possibleTaxNamesByPriority[i];
				mappedTaxName = GetSubstituteLocalByExtern(bindingExt.TaxSubstitutionListID, searchedTax, null);

				if (!string.IsNullOrEmpty(mappedTaxName))
				{
					break;
				}
				else if (i == possibleTaxNamesByPriority.Count - 1)
				{
					mappedTaxName = searchedTax;
				}
				else if (i == 0 && TaxCodes.TryGetValue(searchedTax, out string matchedTaxName))
				{
					return matchedTaxName;
				}
			}

			mappedTaxName = TrimAutomaticTaxNameForAvalara(mappedTaxName);
			mappedTaxName = GetSubstituteLocalByExtern(bindingExt.TaxSubstitutionListID, mappedTaxName, mappedTaxName);

			return mappedTaxName;
		}

		/// <summary>
		/// Tries to get the substitute tax name from the tax ID substitution list for the specified list of parameters.
		/// </summary>
		/// <param name="taxNameSubstitutionFilter">The tax name substitution filter.</param>
		/// <param name="substitutedTaxName">The out parameter of found or default tax name.</param>
		/// <returns>True if the substitution was found for the particular conditions; otherwise - false.</returns>
		public virtual bool TryGetSubstituteTaxName(TaxNameSubstitutionFilter taxNameSubstitutionFilter, out string substitutedTaxName)
		{
			string taxNameWithLocation = taxNameSubstitutionFilter.TaxID + taxNameSubstitutionFilter.CountryCode + taxNameSubstitutionFilter.ProvinceCode;
			string taxNameWithRate = string.Format("{0} {1}%", taxNameSubstitutionFilter.TaxID, (taxNameSubstitutionFilter.TaxRate * 100).ToString("G29"));
			List<string> possibleTaxNamesByPriority = [taxNameWithLocation, taxNameWithRate, taxNameSubstitutionFilter.TaxID];
			string mappedTaxName = null;
			bool isFound = false;

			for (int i = 0; i < possibleTaxNamesByPriority.Count; i++)
			{
				string searchedTax = possibleTaxNamesByPriority[i];
				mappedTaxName = GetSubstituteLocalByExtern(taxNameSubstitutionFilter.TaxSubstitutionListID, searchedTax, null);

				if (!string.IsNullOrEmpty(mappedTaxName))
				{
					isFound = true;
					break;
				}
				else if (i == possibleTaxNamesByPriority.Count - 1)
				{
					mappedTaxName = searchedTax;
				}
				else if (i == 0 && TaxCodes.TryGetValue(searchedTax, out string matchedTaxName))
				{
					substitutedTaxName = matchedTaxName;
					return true;
				}
			}

			mappedTaxName = TrimAutomaticTaxNameForAvalara(mappedTaxName);
			string substitutedTaxNameForAvalaraOrPrevious = GetSubstituteLocalByExtern(taxNameSubstitutionFilter.TaxSubstitutionListID, mappedTaxName, mappedTaxName);

			if (!substitutedTaxNameForAvalaraOrPrevious.Equals(mappedTaxName))
				isFound = true;

			mappedTaxName = substitutedTaxNameForAvalaraOrPrevious;
			substitutedTaxName = mappedTaxName;

			return isFound;
		}

		#endregion

		#region Payment 
		public virtual BCPaymentMethods GetPaymentMethodMapping(string gateway, string currency, out string cashAccount, bool throwError = true)
		{
			cashAccount = null;
			BCPaymentMethods result = null;
			if (!PaymentMethods().Any(x =>
				string.Equals(currency, x.StoreCurrency, StringComparison.OrdinalIgnoreCase)
				&& string.Equals(x.StorePaymentMethod, gateway, StringComparison.OrdinalIgnoreCase)))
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
			else if (!PaymentMethods().Any(x =>
				string.Equals(currency, x.StoreCurrency, StringComparison.OrdinalIgnoreCase)
				&& string.Equals(x.StorePaymentMethod, gateway, StringComparison.OrdinalIgnoreCase) && x.Active == true))
			{
				if (throwError)// note this parameter is passed as false for refunds
					throw new PXException(BCMessages.OrderPaymentMethodIsMissing, gateway?.ToUpper(), null, currency);
				return null;
			}
			else
			{
				result = PaymentMethods().FirstOrDefault(x =>
					string.Equals(currency, x.StoreCurrency, StringComparison.OrdinalIgnoreCase)
					&& string.Equals(x.StorePaymentMethod, gateway, StringComparison.OrdinalIgnoreCase) && x.Active == true);

				CashAccount ca = PXSelect<
					CashAccount,
					Where<CashAccount.cashAccountID, Equal<Required<CashAccount.cashAccountID>>>>
					.Select(this, result?.CashAccountID);

				cashAccount = ca?.CashAccountCD;

				if (cashAccount == null || result?.PaymentMethodID == null)
				{
					throw new PXException(BCMessages.OrderPaymentMethodIsMissing, gateway?.ToUpper(), null, currency);
				}
				else if (result.StorePaymentMethod == BCConstants.NoneGateway)
				{
					PX.Objects.CA.PaymentMethod pm = PX.Objects.CA.PaymentMethod.PK.Find(this, result.PaymentMethodID);

					if (pm?.PaymentType != PX.Objects.CA.PaymentMethodType.CashOrCheck)
						throw new PXException(BCMessages.NoneGatewayWithoutCashAccount);
				}
				IsCreditCardPaymentMethodValid(result);
			}
			return result;

		}

		/// <summary>
		/// Parses the transaction number from the given order transaction.
		/// </summary>
		/// <param name="transaction">The order transaction to parse.</param>
		/// <param name="isCreditCardTran">Outputs whether the transaction is a credit card transaction.</param>
		/// <returns>A string representing the parsed transaction number.</returns>
		public virtual string ParseTransactionNumber(OrderTransactionGQL transaction, out bool isCreditCardTran)
		{
			String paymentRef = transaction?.AuthorizationCode;
			isCreditCardTran = transaction?.AuthorizationCode != null;
			if (transaction == null) return paymentRef;

			if (!String.IsNullOrWhiteSpace(paymentRef) && paymentRef.IndexOf("#") >= 0)
				paymentRef = paymentRef.Substring(0, paymentRef.IndexOf("#"));
			if (String.Equals(transaction.Gateway, ShopifyConstants.Bogus, StringComparison.OrdinalIgnoreCase))// only for bogus gateway as transaction id is always same
			{
				paymentRef = $"{transaction.GetNumericId()}#{transaction.AuthorizationCode ?? string.Empty}";
				isCreditCardTran = false;
			}
			if (String.Equals(transaction.Gateway, ShopifyConstants.ShopifyPayments, StringComparison.OrdinalIgnoreCase) ||
				String.Equals(transaction.Gateway, ShopifyConstants.ShopifyInstallments, StringComparison.OrdinalIgnoreCase))
			{
				paymentRef = transaction.GetNumericId();
				isCreditCardTran = true;
			}
			if (String.Equals(transaction.Gateway, ShopifyConstants.ShopCash, StringComparison.OrdinalIgnoreCase))//Shopify Shop_Cash use shopify ID as primary transaction ID, its Authorization code is too long.
			{
				paymentRef = transaction.GetNumericId();
				isCreditCardTran = false;
			}
			if (String.Equals(transaction.Gateway, ShopifyConstants.AuthorizeNet, StringComparison.OrdinalIgnoreCase))
			{
				bool transactionDoesNotHaveAuthorizationCode = string.IsNullOrWhiteSpace(transaction.AuthorizationCode);
				bool paymentMethodNameIsCard = string.Equals(
					transaction?.PaymentDetails?.PaymentMethodName, PaymentMethodName.Card, StringComparison.OrdinalIgnoreCase);
				bool CreditCardCompanyIsNotEmpty = !string.IsNullOrWhiteSpace(transaction.PaymentDetails?.Company);

				isCreditCardTran = transactionDoesNotHaveAuthorizationCode && (paymentMethodNameIsCard || CreditCardCompanyIsNotEmpty);
			}

			if (String.IsNullOrEmpty(paymentRef))
				paymentRef = transaction.GetNumericId();

			return paymentRef;
		}

		public virtual void AddCreditCardProcessingInfo(BCPaymentMethods methodMapping, Payment payment, string transactionType)
		{
			payment.IsNewCard = true.ValueField();
			payment.SaveCard = false.ValueField();
			payment.ProcessingCenterID = methodMapping?.ProcessingCenterID.ValueField();
			CreditCardTransactionDetail detail = new CreditCardTransactionDetail();
			detail.TranNbr = payment.PaymentRef;
			detail.TranDate = payment.ApplicationDate;
			detail.TranType = GetTransactionType(transactionType);

			payment.CreditCardTransactionInfo = new List<CreditCardTransactionDetail>(new[] { detail });
		}

		/// <summary>
		/// Retrieves the transaction type based on the provided transaction type string.
		/// </summary>
		/// <param name="transactionType">The transaction type string.</param>
		/// <returns>A <see cref="StringValue"/> representing the transaction type.</returns>
		public virtual StringValue GetTransactionType(string transactionType)
		{
			switch (transactionType)
			{
				case OrderTransactionTypeGQL.EmvAuthorization:
				case OrderTransactionTypeGQL.Authorization:
					return CCTranTypeCode.Authorize.ValueField();
				case OrderTransactionTypeGQL.Capture:
					return CCTranTypeCode.PriorAuthorizedCapture.ValueField();
				case OrderTransactionTypeGQL.Sale:
					return CCTranTypeCode.AuthorizeAndCapture.ValueField();
				case OrderTransactionTypeGQL.Refund:
					return CCTranTypeCode.Credit.ValueField();
				case OrderTransactionTypeGQL.Void:
					return CCTranTypeCode.VoidTran.ValueField();
				default:
					return CCTranTypeCode.Unknown.ValueField();
			}
		}

		/// <summary>
		/// Given one transaction <paramref name="data"/> in a list of <paramref name="transactions"/>
		/// this method returns the kind (Authorization, Capture, Sale.....) of the last successful transaction related to <paramref name="data"/> transaction.
		/// Using the last transaction in the chain:
		/// Populates the Amount of <paramref name="data"/> with the amount of the last successful transaction
		/// Populates the Action of <paramref name="data"/> with the last successful transaction kind 
		/// </summary>
		/// <param name="transactions">The list of order transactions.</param>
		/// <param name="data">The specific transaction data to evaluate.</param>
		/// <returns>the kind of the last transaction in the list</returns>
		public virtual string PopulateAction(List<OrderTransactionGQL> transactions, OrderTransactionGQL data)
		{
			OrderTransactionGQL lastTransaction = transactions
				.LastOrDefault(x => x.ParentId == data.Id && x.Status == OrderTransactionStatusGQL.Success
					&& x.Kind.IsIn(OrderTransactionTypeGQL.Authorization, OrderTransactionTypeGQL.EmvAuthorization,
						OrderTransactionTypeGQL.Capture, OrderTransactionTypeGQL.Sale));

			var lastKind = data.Action = lastTransaction?.Kind ?? data.Kind;
			data.AmountSet = lastTransaction?.AmountSet ?? data.AmountSet;
			OrderTransactionGQL voidTransaction = transactions.FirstOrDefault(x =>
				x.ParentId == data.Id && x.Status == OrderTransactionStatusGQL.Success && x.Kind == OrderTransactionTypeGQL.Void);

			if (voidTransaction != null && lastKind.IsIn(OrderTransactionTypeGQL.Authorization, OrderTransactionTypeGQL.EmvAuthorization))
			{
				data.Action = voidTransaction.Kind;
			}

			return lastKind;
		}

		/// <summary>
		/// Retrieves the gateway description for the specified payment transaction.
		/// </summary>
		/// <param name="payment">The payment transaction data.</param>
		/// <returns>A string representing the gateway description.</returns>
		public virtual string GetGatewayDescription(OrderTransactionGQL payment)
		{
			string gateWay = payment.Gateway.ReplaceEmptyString(BCConstants.NoneGateway);
			if (String.Equals(payment.Gateway, ShopifyConstants.GiftCard, StringComparison.OrdinalIgnoreCase)
				&& payment.ReceiptJson is JToken receipt)
			{
				string stringValue = GetReceiptValue(ShopifyConstants.GiftCardID, receipt);
				if (!String.IsNullOrEmpty(stringValue))
					gateWay += " #" + stringValue;
				else
				{
					string cardLastCharacters = GetReceiptValue(ShopifyConstants.GiftCardLastCharacters, receipt);
					stringValue = string.IsNullOrEmpty(cardLastCharacters)
						? string.Empty
						: PXMessages.LocalizeFormat(ShopifyMessages.GiftcardGateway, ShopifyConstants.GiftCard, cardLastCharacters);

					return String.IsNullOrEmpty(stringValue) ? gateWay : stringValue;
				}
			}
			return gateWay;
		}

		/// <summary>
		/// Retrieves the receipt action from the provided payment transaction.
		/// </summary>
		/// <param name="payment">The payment transaction data.</param>
		/// <returns>If found returns a string representing the receipt action. Otherwise returns <c>null</c>.</returns>
		public virtual string GetReceiptAction(OrderTransactionGQL payment)
		{
			return payment?.ReceiptJson is null
				? null
				: GetReceiptValue(ShopifyConstants.Action, payment.ReceiptJson);
		}

		/// <summary>
		/// Retrieves the value of a specified field from a JSON receipt.
		/// </summary>
		/// <param name="searchedField">The name of the field to search for in the JSON receipt.</param>
		/// <param name="receipt">The JSON receipt containing the field.</param>
		/// <returns>
		/// The value of the specified field as a string if found; otherwise, <c>null</c>.
		/// </returns>
		public virtual string GetReceiptValue(string searchedField, JToken receipt)
		{
			JObject jObject = JObject.Parse(receipt.ToString());

			if (jObject.TryGetValue(searchedField, out JToken fieldValue))
			{
				return fieldValue.ToString();
			}

			return null;
		}

		/// <summary>
		/// Retrieves the exchange rate for the given transaction.
		/// </summary>
		/// <param name="transaction">The transaction containing amounts in two currencies.</param>
		/// <param name="transactions">The sequence of all transactions to be searched.</param>
		/// <param name="branchCurrency">The currency used in the ERP system.</param>
		/// <returns>Returns the reciprocal rate if possible; otherwise, null.</returns>
		/// <exception cref="ArgumentNullException">Thrown if any required argument is null.</exception>
		public virtual decimal? GetPaymentReciprocalRate(OrderTransactionGQL transaction, IEnumerable<OrderTransactionGQL> transactions, string branchCurrency)
		{
			#region ArgumentsValidation
			if (transaction is null)
				throw new ArgumentNullException(nameof(transaction));
			if (transaction.AmountSet is null)
				throw new ArgumentNullException(nameof(transaction.AmountSet));
			if (transaction.AmountSet.ShopMoney is null)
				throw new ArgumentNullException(nameof(transaction.AmountSet.ShopMoney));
			if (transaction.AmountSet.MoneyToUse is null)
				throw new ArgumentNullException(nameof(transaction.AmountSet.MoneyToUse));
			if (transaction.AmountSet.PresentmentMoney is null)
				throw new ArgumentNullException(nameof(transaction.AmountSet.PresentmentMoney));
			if (transactions is null)
				throw new ArgumentNullException(nameof(transactions));
			if (string.IsNullOrWhiteSpace(branchCurrency))
				throw new ArgumentNullException(nameof(branchCurrency));
			#endregion

			if (!ShouldCalculateReciprocalRate(transaction.AmountSet, branchCurrency))
				return null;

			bool isLastKindCaptureOrSale = transaction.LastKind.IsIn(OrderTransactionTypeGQL.Capture, OrderTransactionTypeGQL.Sale);
			bool requiresManualCalculation = transaction.Gateway != ShopifyConstants.ShopifyPayments
				|| (transaction.Kind == OrderTransactionTypeGQL.Authorization && !isLastKindCaptureOrSale);

			if (requiresManualCalculation) // because the field is unavailable
			{
				decimal? currentTotalAmount = transaction.AmountSet.MoneyToUse.Amount;
				return transaction.AmountSet.ShopMoney.Amount is not null or decimal.Zero
					? currentTotalAmount / transaction.AmountSet.ShopMoney.Amount
					: null;
			}

			decimal? settlementCurrencyRate = null;

			if (isLastKindCaptureOrSale)
			{
				OrderTransactionGQL childTransaction = transactions.FirstOrDefault(orderTransaction =>
					orderTransaction.ParentTransaction?.GetNumericId() == transaction.GetNumericId()
					&& orderTransaction.Kind.IsIn(OrderTransactionTypeGQL.Capture, OrderTransactionTypeGQL.Sale));

				settlementCurrencyRate = childTransaction is null
					? transaction.SettlementCurrencyRate
					: childTransaction.SettlementCurrencyRate;
			}
			else if (transaction.Kind.IsIn(OrderTransactionTypeGQL.Refund, OrderTransactionTypeGQL.Capture, OrderTransactionTypeGQL.Sale))
			{
				settlementCurrencyRate = transaction.SettlementCurrencyRate;
			}

			if (settlementCurrencyRate == decimal.Zero)
				throw new DivideByZeroException($"{nameof(settlementCurrencyRate)} cannot be zero.");

			return decimal.One / settlementCurrencyRate;
		}

		/// <summary>
		/// Determines whether a reciprocal exchange rate should be calculated for a given transaction.
		/// </summary>
		/// <param name="transactionAmountSet">The order transaction amount set containing currency and amount information.</param>
		/// <param name="branchCurrency">The currency code used by the ERP branch.</param>
		/// <returns>
		/// <c>true</c> if the reciprocal rate should be calculated; otherwise, <c>false</c>.
		/// </returns>
		/// <exception cref="ArgumentNullException">Thrown if any required argument is null.</exception>
		public virtual bool ShouldCalculateReciprocalRate(MoneyBag transactionAmountSet, string branchCurrency)
		{
			#region ArgumentsValidation
			if (transactionAmountSet is null)
				throw new ArgumentNullException(nameof(transactionAmountSet));
			if (transactionAmountSet.ShopMoney is null)
				throw new ArgumentNullException(nameof(transactionAmountSet.ShopMoney));
			if (transactionAmountSet.MoneyToUse == null)
				throw new ArgumentNullException(nameof(transactionAmountSet.MoneyToUse));
			if (transactionAmountSet.PresentmentMoney is null)
				throw new ArgumentNullException(nameof(transactionAmountSet.PresentmentMoney));
			if (string.IsNullOrWhiteSpace(branchCurrency))
				throw new ArgumentNullException(nameof(branchCurrency));
			#endregion

			string externalStoreCurrency = transactionAmountSet.ShopMoney.CurrencyCode;
			bool canCalculateRate = externalStoreCurrency == branchCurrency;
			bool shouldCalculateRate = canCalculateRate
			&& transactionAmountSet.ShopMoney.Amount != transactionAmountSet.MoneyToUse.Amount
			&& transactionAmountSet.PresentmentMoney.CurrencyCode != externalStoreCurrency;
			return shouldCalculateRate;
		}

		/// <summary>
		/// Determines whether a reciprocal exchange rate should be calculated for a given transaction.
		/// </summary>
		/// <param name="data">The order data containing currency and amount information.</param>
		/// <param name="branchCurrency">The currency code used by the ERP branch.</param>
		/// <returns>
		/// <c>true</c> if the reciprocal rate should be calculated; otherwise, <c>false</c>.
		/// </returns>
		/// <exception cref="ArgumentNullException">Thrown if any required argument is null.</exception>
		public virtual bool ShouldCalculateReciprocalRate(OrderDataGQL data, string branchCurrency)
		{
			#region ArgumentsValidation
			if (data is null)
				throw new ArgumentNullException(nameof(data));
			if (data.CurrentTotalPriceSet is null)
				throw new ArgumentNullException(nameof(data.CurrentTotalPriceSet));
			if (data.Currency is null)
				throw new ArgumentNullException(nameof(data.Currency));
			if (data.CurrentTotalPriceSet.ShopMoney.Amount is null)
				throw new ArgumentNullException(nameof(data.CurrentTotalPriceSet.ShopMoney.Amount));
			if (data.PresentmentCurrencyCode is null)
				throw new ArgumentNullException(nameof(data.PresentmentCurrencyCode));
			if (string.IsNullOrWhiteSpace(branchCurrency))
				throw new ArgumentNullException(nameof(branchCurrency));
			#endregion

			decimal? currentTotalPrice = data.CurrentTotalPriceSet.MoneyToUse.Amount;
			string externalStoreCurrency = data.Currency;

			bool canCalculateRate = externalStoreCurrency == branchCurrency;
			bool shouldCalculateRate = canCalculateRate
				&& data.CurrentTotalPriceSet.ShopMoney.Amount != currentTotalPrice
				&& data.PresentmentCurrencyCode != externalStoreCurrency;
			return shouldCalculateRate;
		}
		#endregion

		#region Filter
		public virtual void SetFilterMinDate(FilterOrders filter, DateTime? minDateTime, DateTime? syncOrdersFrom, int delaySecs)
		{
			if (minDateTime != null && (syncOrdersFrom == null || minDateTime > syncOrdersFrom))
			{
				filter.UpdatedAtMin = minDateTime.Value.ToLocalTime().AddSeconds(delaySecs);
			}
			else if (syncOrdersFrom != null)
			{
				filter.CreatedAtMin = syncOrdersFrom.Value.ToLocalTime().AddSeconds(delaySecs);
			}
		}

		/// <summary>
		/// Prepares a date GQL query filter.
		/// </summary>
		/// <param name="minDateTime">The minimum date time.</param>
		/// <param name="maxDateTime">The maximum date time.</param>
		/// <param name="syncOrdersFrom">The date time the orders to be synced from.</param>
		/// <param name="withCreatedAt">weather use createdAT filter or not</param>
		/// <param name="delaySecs">The delay.</param>
		/// <returns>The GQL date query filter.</returns>
		public virtual DateQueryFilter PrepareDateFilter(DateTime? minDateTime, DateTime? maxDateTime, DateTime? syncOrdersFrom, int delaySecs = 0, bool withCreatedAt = true)
		{
			DateQueryFilter filter = new();
			FilterArgument<DateTime> updateAtFilterArgument = null;
			if (minDateTime.HasValue && (!syncOrdersFrom.HasValue || minDateTime > syncOrdersFrom))
			{
				updateAtFilterArgument = FilterArgument<DateTime>.New(minDateTime.Value.ToLocalTime().AddSeconds(delaySecs), QueryComparisonOperator.GreaterThanOrEqual);
			}
			else if (syncOrdersFrom.HasValue)
			{
				if (withCreatedAt)
					filter.CreatedAt = FilterArgument<DateTime>.New(syncOrdersFrom.Value.ToLocalTime().AddSeconds(delaySecs), QueryComparisonOperator.GreaterThanOrEqual);
				else
					updateAtFilterArgument = FilterArgument<DateTime>.New(syncOrdersFrom.Value.ToLocalTime().AddSeconds(delaySecs), QueryComparisonOperator.GreaterThanOrEqual);
			}

			if (maxDateTime.HasValue)
			{
				if (updateAtFilterArgument is null)
					updateAtFilterArgument = FilterArgument<DateTime>.New(maxDateTime.Value.ToLocalTime(), QueryComparisonOperator.LessThanOrEqual);
				else
					updateAtFilterArgument.Add(maxDateTime.Value.ToLocalTime(), QueryComparisonOperator.LessThanOrEqual, QueryConnectivityOperator.And);
			}

			if (updateAtFilterArgument is not null)
				filter.UpdatedAt = updateAtFilterArgument;

			return filter;
		}

		#endregion

		#region Utilities
		/// <summary>
		/// Returns the Shopify API default version.
		/// </summary>
		/// <remarks>If you want to use different API version, please overwrite in Web.Config or your detail DataProvider.</remarks>
		/// <returns>Shopify API Version.</returns>
		static public string GetAPIDefaultVersion()
		{
			return WebConfig.GetString(ShopifyConstants.ShopifyAPIVersion, ShopifyConstants.ApiVersion_202510);
		}

		/// <summary>
		/// Gets the currency to be used.
		/// </summary>
		/// <param name="externOrder">The external order.</param>
		/// <param name="existingOrder">The local existent order.</param>
		/// <param name="useExternalCurrencyForOrderImport">The user's option to use or not external currency.</param>
		/// <returns>A string representing the currency to be used.</returns>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="externOrder"/> is null.</exception>
		public virtual string GetCurrencyCodeToBeUsed(OrderDataGQL externOrder, SalesOrder existingOrder, bool useExternalCurrencyForOrderImport)
		{
			if (externOrder is null)
				throw new ArgumentNullException(nameof(externOrder));

			if (existingOrder?.CurrencyID?.Value is not null)
			{
				return existingOrder.CurrencyID.Value;
			}

			return useExternalCurrencyForOrderImport
					? externOrder.Currency
					: externOrder.PresentmentCurrencyCode;
		}

		/// <summary>
		/// Gets the currency to be used.
		/// </summary>
		/// <param name="externOrderTransaction">The external order.</param>
		/// <param name="existingOrder">The local existent order.</param>
		/// <param name="useExternalCurrencyForOrderImport">The user's option to use or not external currency.</param>
		/// <returns>A string representing the currency to be used.</returns>
		/// <exception cref="ArgumentNullException">Thrown if <paramref name="externOrderTransaction"/> is null.</exception>
		public virtual string GetCurrencyCodeToBeUsed(OrderTransactionGQL externOrderTransaction, SalesOrder existingOrder, bool useExternalCurrencyForOrderImport)
		{
			if (externOrderTransaction is null)
				throw new ArgumentNullException(nameof(externOrderTransaction));

			if (existingOrder?.CurrencyID?.Value is not null)
			{
				return existingOrder.CurrencyID.Value;
			}

			return useExternalCurrencyForOrderImport
					? externOrderTransaction.AmountSet?.ShopMoney?.CurrencyCode ?? string.Empty
					: externOrderTransaction.AmountSet?.PresentmentMoney?.CurrencyCode ?? string.Empty;
		}

		/// <summary>
		/// Gets the currency to be used.
		/// </summary>
		/// <param name="currency">The external order currency.</param>
		/// <param name="presentmentCurrencyCode">The external order presentment currency code.</param>
		/// <param name="existingOrder">The local existent order.</param>
		/// <param name="useExternalCurrencyForOrderImport">The user's option to use or not external currency.</param>
		/// <returns>A string representing the currency to be used.</returns>
		public virtual string GetCurrencyCodeToBeUsed(string currency, string presentmentCurrencyCode, SalesOrder existingOrder, bool useExternalCurrencyForOrderImport)
		{
			if (existingOrder?.CurrencyID?.Value is not null)
			{
				return existingOrder.CurrencyID.Value;
			}

			return useExternalCurrencyForOrderImport
					? currency
					: presentmentCurrencyCode;
		}

		/// <summary>
		/// Sets all 'MoneyToUse' fields from <paramref name="externalOrder"/> based on <paramref name="operationCurrency"/>.
		/// </summary>
		/// <param name="externalOrder">The external order to be modified,</param>
		/// <param name="operationCurrency">The currency to be used.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="externalOrder"/> or <paramref name="operationCurrency"/> are null or empty.</exception>
		[Obsolete]
		public virtual void SetMoneyToUsePropertiesByCurrency(OrderData externalOrder, string operationCurrency)
		{
			if (externalOrder is null)
				throw new ArgumentNullException(nameof(externalOrder));
			if (string.IsNullOrWhiteSpace(operationCurrency))
				throw new ArgumentNullException(nameof(operationCurrency));

			IEnumerable<PriceSet> priceSetsToUpdate = GetPriceSetsToUpdate(externalOrder);

			foreach (PriceSet priceSet in priceSetsToUpdate)
			{
				if (priceSet is not null)
					priceSet.OperationalCurrency = operationCurrency;
			}
		}

		/// <summary>
		/// Sets all 'MoneyToUse' fields from <paramref name="orderTransactionGQL"/> based on <paramref name="operationCurrency"/>.
		/// </summary>
		/// <param name="orderTransactionGQL">The external order transaction to be modified,</param>
		/// <param name="operationCurrency">The currency to be used.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="orderTransactionGQL"/> or <paramref name="operationCurrency"/> are null or empty.</exception>
		public virtual void SetMoneyToUsePropertiesByCurrency(OrderTransactionGQL orderTransactionGQL, string operationCurrency)
		{
			if (orderTransactionGQL is null)
				throw new ArgumentNullException(nameof(orderTransactionGQL));
			if (string.IsNullOrWhiteSpace(operationCurrency))
				throw new ArgumentNullException(nameof(operationCurrency));

			IEnumerable<MoneyBag> moneyBagsToUpdate = GetMoneyBagsToUpdate(orderTransactionGQL);

			foreach (MoneyBag moneybag in moneyBagsToUpdate)
			{
				if (moneybag is not null)
					moneybag.OperationalCurrency = operationCurrency;
			}

			if (orderTransactionGQL.SettlementCurrencyRate is decimal rate)
			{
				foreach (OrderTransactionFeeGQL fee in orderTransactionGQL.Fees ?? [])
				{
					if (fee.Amount.CurrencyCode != operationCurrency)
					fee.RateToApply = rate;
				}
			}
		}

		/// <summary>
		/// Sets all 'MoneyToUse' fields from <paramref name="externalOrder"/> based on <paramref name="operationCurrency"/>.
		/// </summary>
		/// <param name="externalOrder">The external order to be modified,</param>
		/// <param name="operationCurrency">The currency to be used.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="externalOrder"/> or <paramref name="operationCurrency"/> are null or empty.</exception>
		public virtual void SetMoneyToUsePropertiesByCurrency(OrderDataGQL externalOrder, string operationCurrency)
		{
			if (externalOrder is null)
				throw new ArgumentNullException(nameof(externalOrder));
			if (string.IsNullOrWhiteSpace(operationCurrency))
				throw new ArgumentNullException(nameof(operationCurrency));

			IEnumerable<MoneyBag> moneyBagsToUpdate = GetMoneyBagsToUpdate(externalOrder);

			foreach (MoneyBag moneybag in moneyBagsToUpdate)
			{
				if (moneybag is not null)
					moneybag.OperationalCurrency = operationCurrency;
			}
		}

		/// <summary>
		/// Gets all <see cref="MoneyBag"/> from <see cref="OrderTransactionGQL"/> that should have its <see cref="MoneyBag.Money"/> updated.
		/// </summary>
		/// <param name="orderTransactionGQL">The external order to be searched.</param>
		/// <returns>All <see cref="MoneyBag"/> from <see cref="OrderTransactionGQL"/> that should be updated.</returns>
		protected virtual IEnumerable<MoneyBag> GetMoneyBagsToUpdate(OrderTransactionGQL orderTransactionGQL)
		{
			yield return orderTransactionGQL.AmountSet;
			yield return orderTransactionGQL.TotalUnsettledSet;

			if (orderTransactionGQL.ParentTransaction is not null)
				foreach (MoneyBag parentTransactionMoneyBag in GetMoneyBagsToUpdate(orderTransactionGQL.ParentTransaction))
				{
					yield return parentTransactionMoneyBag;
				}
		}

		/// <summary>
		/// Gets all <see cref="MoneyBag"/> from <see cref="OrderDataGQL"/> that should have its <see cref="MoneyBag.Money"/> updated.
		/// </summary>
		/// <param name="externOrder">The external order to be searched.</param>
		/// <returns>All <see cref="MoneyBag"/> from <see cref="OrderTransactionGQL"/> that should be updated.</returns>
		protected virtual IEnumerable<MoneyBag> GetMoneyBagsToUpdate(OrderDataGQL externOrder)
		{
			yield return externOrder.CurrentCartDiscountAmountSet;
			yield return externOrder.CurrentShippingPriceSet;
			yield return externOrder.CurrentSubtotalPriceSet;
			yield return externOrder.CurrentTotalDiscountsSet;
			yield return externOrder.CurrentTotalDutiesSet;
			yield return externOrder.CurrentTotalPriceSet;
			yield return externOrder.CurrentTotalTaxSet;
			yield return externOrder.CurrentTotalAdditionalFeesSet;
			yield return externOrder.CartDiscountAmountSet;
			yield return externOrder.NetPaymentSet;
			yield return externOrder.OriginalTotalAdditionalFeesSet;
			yield return externOrder.OriginalTotalDutiesSet;
			yield return externOrder.OriginalTotalPriceSet;
			yield return externOrder.RefundDiscrepancySet;
			yield return externOrder.SubtotalPriceSet;
			yield return externOrder.TotalCapturableSet;
			yield return externOrder.TotalDiscountsSet;
			yield return externOrder.TotalPriceSet;
			yield return externOrder.TotalReceivedSet;
			yield return externOrder.TotalRefundedSet;
			yield return externOrder.TotalRefundedShippingSet;
			yield return externOrder.TotalShippingPriceSet;
			yield return externOrder.TotalTaxSet;
			yield return externOrder.TotalTipReceivedSet;
			yield return externOrder.ShippingLine?.DiscountedPriceSet;
			yield return externOrder.ShippingLine?.OriginalPriceSet;

			foreach (OrderTaxLineGQL taxLineGQL in externOrder.CurrentTaxLines ?? [])
			{
				yield return taxLineGQL.PriceSet;
			}

			foreach (OrderTaxLineGQL taxLineGQL in externOrder.ShippingLine?.TaxLines ?? [])
			{
				yield return taxLineGQL.PriceSet;
			}

			foreach (OrderTransactionGQL transaction in externOrder.Transactions ?? [])
			{
				foreach (MoneyBag moneybag in GetMoneyBagsToUpdate(transaction) ?? [])
				{
					yield return moneybag;
				}
			}

			foreach (OrderShippingLineGQL shippingLineGQL in externOrder.ShippingLinesList ?? [])
			{
				yield return shippingLineGQL.DiscountedPriceSet;
				yield return shippingLineGQL.OriginalPriceSet;

				foreach (DiscountAllocationGQL shippingDiscountAllocation in shippingLineGQL.DiscountAllocations ?? [])
				{
					yield return shippingDiscountAllocation.AllocatedAmountSet;
				}
			}

			foreach (OrderTaxLineGQL orderTaxLineGQL in externOrder.TaxLines ?? [])
			{
				yield return orderTaxLineGQL.PriceSet;
			}

			foreach (var item in externOrder.AdditionalFees ?? [])
			{
				yield return item.Price;
			}

			foreach (var item in externOrder.LineItemsList ?? [])
			{
				yield return item.DiscountedTotalSet;
				yield return item.DiscountedUnitPriceAfterAllDiscountsSet;
				yield return item.DiscountedUnitPriceSet;
				yield return item.TotalDiscountSet;
				yield return item.OriginalTotalSet;
				yield return item.OriginalUnitPriceSet;
				yield return item.UnfulfilledOriginalTotalSet;
				foreach (var subItem in item.TaxLines ?? [])
				{
					yield return subItem.PriceSet;
				}

				foreach (DiscountAllocationGQL discountAllocation in item.DiscountAllocations ?? [])
				{
					yield return discountAllocation.AllocatedAmountSet;
				}
			}

			foreach (var item in externOrder.ExchangeV2sList ?? [])
			{
				yield return item.TotalAmountProcessedSet;
				yield return item.TotalPriceSet;
				yield return item.Additions?.SubtotalPriceSet;
				yield return item.Additions?.TotalPriceSet;
				yield return item.Additions?.TotalPriceSet;
				yield return item.Returns?.OrderDiscountAmountSet;
				yield return item.Returns?.ShippingRefundAmountSet;
				yield return item.Returns?.SubtotalPriceSet;
				yield return item.Returns?.TipRefundAmountSet;
				yield return item.Returns?.TotalPriceSet;

				foreach (var subItem in item.Additions?.LineItems ?? [])
				{
					yield return subItem.DiscountedTotalSet;
					yield return subItem.DiscountedUnitPriceSet;
					yield return subItem.OriginalTotalSet;
					yield return subItem.OriginalUnitPriceSet;
					foreach (var subLine in subItem.TaxLines ?? [])
					{
						yield return subLine.PriceSet;
					}
				}

				foreach (var subItem in item.Additions?.TaxLines ?? [])
				{
					yield return subItem.PriceSet;
				}

				foreach (var subItem in item.Returns?.LineItems ?? [])
				{
					yield return subItem.DiscountedTotalSet;
					yield return subItem.DiscountedUnitPriceSet;
					yield return subItem.OriginalTotalSet;
					yield return subItem.OriginalUnitPriceSet;
					foreach (var subLine in subItem.TaxLines ?? [])
					{
						yield return subLine.PriceSet;
					}
				}

				foreach (var subItem in item.Returns?.TaxLines ?? [])
				{
					yield return subItem.PriceSet;
				}

				foreach (var subItem in item.Refunds ?? [])
				{
					foreach (MoneyBag moneybag in GetMoneyBagsToUpdate(subItem) ?? [])
					{
						yield return moneybag;
					}
				}

				foreach (var subItem in item.Transactions ?? [])
				{
					foreach (MoneyBag moneybag in GetMoneyBagsToUpdate(subItem) ?? [])
					{
						yield return moneybag;
					}
				}
			}

			foreach (var item in externOrder.Refunds ?? [])
			{
				foreach (MoneyBag moneybag in GetMoneyBagsToUpdate(item) ?? [])
				{
					yield return moneybag;
				}
			}
		}

		/// <summary>
		/// Gets all <see cref="PriceSet"/> from <see cref="OrderRefundGQL"/> that should have its <see cref="PriceSet.Money"/> updated.
		/// </summary>
		/// <param name="data">The external order refund data to be searched.</param>
		/// <returns>All <see cref="PriceSet"/> from <see cref="OrderRefundGQL"/> that should be updated.</returns>
		protected virtual IEnumerable<MoneyBag> GetMoneyBagsToUpdate(OrderRefundGQL data)
		{
			yield return data.TotalRefundedSet;
			foreach (var subItem in data.OrderAdjustmentsList ?? [])
			{
				yield return subItem.AmountSet;
				yield return subItem.TaxAmountSet;
			}

			foreach (var subItem in data.RefundLineItemsList ?? [])
			{
				yield return subItem.PriceSet;
				yield return subItem.SubtotalSet;
				yield return subItem.TotalTaxSet;
			}

			foreach (var subItem in data.RefundShippingLinesList ?? [])
			{
				yield return subItem.SubtotalAmountSet;
				yield return subItem.TaxAmountSet;
			}

			foreach (var subItem in data.TransactionsList ?? [])
			{
				foreach (MoneyBag moneybag in GetMoneyBagsToUpdate(subItem) ?? [])
				{
					yield return moneybag;
				}
			}
		}

		/// <summary>
		/// Gets all <see cref="PriceSet"/> from <see cref="OrderData"/> that should have its <see cref="PriceSet.Money"/> updated.
		/// </summary>
		/// <param name="orderData">The external order to be searched.</param>
		/// <returns>All <see cref="PriceSet"/> from <see cref="OrderData"/> that should be updated.</returns>
		protected virtual IEnumerable<PriceSet> GetPriceSetsToUpdate(OrderData orderData)
		{
			yield return orderData.CurrentSubTotalPriceSet;
			yield return orderData.CurrentTotalAdditionalFeesSet;
			yield return orderData.CurrentTotalDiscountsSet;
			yield return orderData.CurrentTotalDutiesSet;
			yield return orderData.CurrentTotalPriceSet;
			yield return orderData.CurrentTotalTaxSet;
			yield return orderData.ItemsTotalSet;
			yield return orderData.OrderTotalSet;
			yield return orderData.OriginalTotalAdditionalFeesSet;
			yield return orderData.OriginalTotalDutiesSet;
			yield return orderData.SubTotalSet;
			yield return orderData.TotalDiscountSet;
			yield return orderData.TotalShippingPriceSet;
			yield return orderData.TotalTaxSet;

			foreach (PriceSet priceSet in orderData.TaxLines?.Select(x => x?.TaxPriceSet) ?? [])
				yield return priceSet;

			foreach (OrderLineItem orderlineItem in orderData.LineItems ?? [])
			{
				yield return orderlineItem.PriceSet;
				yield return orderlineItem.TotalDiscountSet;

				foreach (OrderTaxLine dutyTaxLine in orderlineItem.Duties?.SelectMany(x => x.TaxLines) ?? [])
				{
					yield return dutyTaxLine.TaxPriceSet;
				}
				foreach (OrderDiscountAllocation discountAllocation in orderlineItem.DiscountAllocations ?? [])
				{
					yield return discountAllocation.DiscountPriceSet;
				}
				foreach (PriceSet priceSet in orderlineItem.TaxLines?.Select(x => x?.TaxPriceSet) ?? [])
					yield return priceSet;
			}

			foreach (OrderRefund refund in orderData.Refunds ?? [])
			{
				foreach (RefundLineItem refundLineItem in refund.RefundLineItems ?? [])
				{
					yield return refundLineItem.SubTotalSet;
					yield return refundLineItem.TotalTaxSet;
					if (refundLineItem.OrderLineItem is OrderLineItem refundOrderLineItem)
					{
						yield return refundOrderLineItem.PriceSet;
						yield return refundOrderLineItem.TotalDiscountSet;
						foreach (OrderTaxLine dutyTaxLine in refundOrderLineItem.Duties?.SelectMany(x => x.TaxLines) ?? [])
						{
							yield return dutyTaxLine.TaxPriceSet;
						}
						foreach (OrderDiscountAllocation discountAllocation in refundOrderLineItem.DiscountAllocations ?? [])
						{
							yield return discountAllocation.DiscountPriceSet;
						}
					}
				}
				foreach (OrderAdjustment orderAdjustment in refund.OrderAdjustments ?? [])
				{
					yield return orderAdjustment.AmountSet;
					yield return orderAdjustment.TaxAmountSet;
				}
			}

			foreach (OrderShippingLine shippingLines in orderData.ShippingLines ?? [])
			{
				yield return shippingLines.DiscountedPriceSet;
				yield return shippingLines.PriceSet;

				foreach (OrderDiscountAllocation orderDiscountAllocation in shippingLines.DiscountAllocations ?? [])
				{
					yield return orderDiscountAllocation.DiscountPriceSet;
				}

				foreach (PriceSet priceSet in shippingLines.TaxLines?.Select(x => x?.TaxPriceSet) ?? [])
					yield return priceSet;
			}
		}

		/// <summary>
		/// Determines whether the customer GraphQL query should include company fields.
		/// </summary>
		/// <param name="company">The <see cref="BCEntity"/> representing the company entity configuration.</param>
		/// <returns>
		/// <c>true</c> if the company entity feature is enabled and active; otherwise, <c>false</c>.
		/// </returns>
		public virtual bool ShouldGetCustomerWithCompanyFields(BCEntity company)
		{
			return company?.IsFeatureEnabled == true && company?.IsActive == true;
		}

		/// <summary>
		/// Determines whether the specified <see cref="OrderLineItemGQL"/> is a Shopify's "Tip" item.
		/// </summary>
		/// <param name="lineItem">The order line item to evaluate.</param>
		/// <returns>
		/// <c>true</c> if the item is identified as a tip; otherwise, <c>false</c>.
		/// </returns>
		public virtual bool IsTipItem(OrderLineItemGQL lineItem)
		{
			return lineItem is not null
				&& string.Equals(ShopifyConstants.TipItemTitle, lineItem.Title) == true
				&& string.IsNullOrEmpty(lineItem.VariantId)
				&& string.IsNullOrEmpty(lineItem.Sku)
				&& !lineItem.IsGiftCard;
		}
		#endregion
	}
}
