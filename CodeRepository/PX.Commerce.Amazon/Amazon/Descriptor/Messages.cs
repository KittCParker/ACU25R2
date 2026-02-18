using PX.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon
{
	[PXLocalizable()]
	public static class AmazonMessages
	{
		public const string TROrderCancelled = "The {0} marketplace transfer order cannot be modified because it has the Canceled status. If that status has been assigned incorrectly, reopen the order, and process the record again.";
		public const string TransferReceiptNotReleased = "The {0} marketplace transfer receipt has not been synchronized because the related {1} purchase receipt of the Transfer Receipt type has not been released yet. Release the receipt on the Purchase Receipts (PO302000) form and then process the record again.";
		public const string LogInventoryReplenishmentBeforeEarliestDate = "The {0} marketplace transfer receipt has not been synchronized because the related {1} marketplace transfer order was created before the date specified in the Earliest Shipment Date box on the Inventory tab of the Amazon Stores (BC201020) form.";
		public const string ItemNotFound2StepTransfer = "The received quantity of the following items of the {0} marketplace transfer order from your Amazon seller account cannot be imported because these items are not on the corresponding two-step transfer: {1}. To increase the received quantity of the items in the ERP system, manually create a purchase receipt of the Transfer Receipt type on the Purchase Receipts (PO302000) form. To reduce the received quantity of the items, create an inventory adjustment on the Adjustments (IN303000) form.";
		public const string InvalidReceivedQty = "The received quantity of the following items of the {0} marketplace transfer order from your Amazon seller account cannot be imported because it is either less than the received quantity in the ERP system or greater than the initially shipped quantity: {1}. To increase the received quantity of the items in the ERP system, manually create a purchase receipt of the Transfer Receipt type on the Purchase Receipts (PO302000) form. To reduce the received quantity of the items, create an inventory adjustment on the Adjustments (IN303000) form.";
		public const string NonStockKitReceivedQty = "The received quantity of the following items of the {0} marketplace transfer order from your Amazon seller account cannot be imported because they are configured as non-stock kits in the ERP system: {1}. To increase the received quantity of the items in the ERP system, manually create a purchase receipt of the Transfer Receipt type on the Purchase Receipts (PO302000) form. To reduce the received quantity of the items, create an inventory adjustment on the Adjustments (IN303000) form.";
		public const string MultipleWarehouseFeatureNeededSyncMessage = "The marketplace transfer order cannot be processed because the Multiple Warehouses feature is disabled on the Enable/Disable Features (CS100000) form. Enable the feature and process the marketplace transfer order again.";
		public const string MultipleWarehouseFeatureNeeded = "The Marketplace Transfer Order entity cannot be activated because the Multiple Warehouses feature is disabled on the Enable/Disable Features (CS100000) form. Enable the feature first and then activate the entity.";
		public const string InCorrectTROrderStatus = "The {0} marketplace transfer order cannot be modified because it has the {1} status. If a shipment has not been processed for the order yet, delete the shipment, and then process the record again.";
		public const string LogShipmentBeforeEarliestDate = "The {0} marketplace transfer order has not been synchronized because it was created before the date specified in the Earliest Shipment Date box on the Inventory tab of the Amazon Stores (BC201020) form.";
		public const string SameSourceWarehouse = "The source warehouse must differ from the {0} marketplace warehouse specified on the Orders tab.";
		public const string SameDestinationWarehouse = "The marketplace warehouse must differ from the {0} source warehouse specified on the Inventory tab.";
		public const string TROrderItemNotFound = "The following pairs of the seller SKU and fulfillment network SKU in your Amazon seller account do not match any inventory ID or alternate ID of inventory items in the ERP system: {0}. For each pair, create an item in the ERP system with the inventory ID or alternate ID equal to the seller SKU or fulfillment network SKU. Then process the records again.";
		public const string TROrderDescription = "Marketplace transfer order {0} from {1} store";
		public const string LogReplenishmentShipmentStatus = "The {0} marketplace transfer order has not been synchronized because its status in the external system ({1}) does not allow synchronization.";
		public const string TRShipmentStatusInvalid = "The {0} marketplace transfer receipt has not been synchronized because the status of the related {1} marketplace transfer order in the external system ({2}) does not allow synchronization.";
		public const string TwoStepDocNotPresentOrReleased = "The marketplace transfer receipt for the {0} marketplace transfer order cannot be synchronized because no released two-step transfer has been found for the shipment. Create and release a two-step transfer for the shipment on the Transfers (IN304000) form, and then synchronize the record again.";
		public const string TROrderNotSynced = "The {0} marketplace transfer receipt cannot be synchronized because the {1} marketplace transfer order has not been synchronized yet. Synchronize the marketplace transfer order, and process the record again.";
		public const string StockKitsWithDifferentTrackingNumber = "The {0} shipment could not be exported because the components of the {1} kit item were split into different packages with different tracking numbers.";
		public const string ShippingAccountOrSubMissing = "No account or subaccount (or neither) has been specified to record shipping charges. Make sure that either the shipping account (and the shipping subaccount, if applicable) is specified on the Order Settings tab of the Amazon Stores (BC201020) form or the freight account (and the freight subaccount, if applicable) is specified for the default customer location of the Amazon generic customer on the GL Accounts tab of the Customer Locations (AR303020) form. Then sync the order again.";
		public const string TestConnectionFailed = "The test connection could not be established. Make sure the information specified on the General tab is correct and try again. For details, see the trace log: Click Tools > Trace on the form title bar.";
		public const string ItemNotFoundInvoice = "No active item with Seller SKU {0} and ASIN {1} has been found. Create the item in Acumatica ERP and process the invoice again.";
		public const string ItemNotFound = "No active item with Seller SKU {0} and ASIN {1} has been found. Create the item in Acumatica ERP and process the order again.";
		public const string ItemsWithoutBoxes = "The {0} shipment could not be exported because the {1} item is not linked to a box. Please add the item to a box and try again.";
		public const string BoxesWithoutItems = "The {0} shipment could not be exported because the {1} box has no items. Please delete this box or assign an item to it.";
		public const string PIIDisabled = "The Protect Personal Data check box is not selected for the {0} order type on the General tab of the Order Types (SO201000) form. Select the check box, and process the order again.";
		public const string NoDefaultTaxID = "The default tax has not been specified on the Amazon Stores (BC201020) form. Specify the default tax, and process the invoice again.";
		public const string NoGiftWrapItem = "The gift wrapping item could not be found. Make sure that the correct item is specified in the Gift Wrapping Item box on the Orders tab of the Amazon Stores (BC201020) form. Then process the record again.";
		public const string InvoiceStatusDoesNotAllowModification = "The status of the {0} invoice does not allow modifications.";
		public const string AuthorizationRequired = "The connection could not be established because the access token is missing or invalid. Sign in to the Amazon seller account on the Amazon Stores (BC201020) form.";
		public const string RegionRequired = "The connection could not be established because the region is not specified. Specify the region and try again.";
		public const string MarketplaceRequired = "The connection could not be established because the marketplace is not specified. Specify the marketplace and try again.";
		public const string RegionMarketplaceRequired = "The connection could not be established because the region and marketplace are not specified. Specify the region and marketplace and try again.";
		public const string CustomerNotActive = "The {0} customer is not active.";
		public const string OrderDescription = "Amazon order {0} from {1} store";
		public const string ReplacementOrderDescription = "Replacement order for Amazon order {0} from {1} store";
		public const string InvoiceDecription = "Invoice for order {0} from {1} store";
		public const string FBMReturnDescription = "Return order {0} for seller-fulfilled order {1} from {2} store";
		public const string FBAReturnDescription = "Return order for marketplace-fulfilled order {0} from {1} store";
		public const string FBMRefundPaymentDescription = "Payment for return order {0} from {1} store";
		public const string FBARefundPaymentDescription = "Payment for return order for marketplace-fulfilled order {0} from {1} store";
		public const string NoGenericCustomer = "The customer account to be used for synchronization cannot be found. Make sure that the customer exists and the Guest Customer box is filled in on the Amazon Stores (BC201020) form.";
		public const string OrderIsSkippedBecauseItIsNotShipped = "The {0} order has been skipped because it has not been shipped in the external system.";
		public const string ShippingDiscount = "Shipping Discount";
		public const string PromotionalDiscount = "Promotional Discount";
		public const string NoBranch = "The branch for imported orders has not been specified on the Amazon Stores (BC201020) form. Specify the branch and process the order again.";
		public const string PaymentDescription = "{0} | Order: {1} Gateway: {2}";
		public const string LogPaymentSkippedNotConfigured = "The payment has been skipped because the {0} store order payment method is not mapped on the Amazon Stores (BC201020) form.";
		public const string PaymentForReplacementOrderIsInvalid = "No payment has been created in Acumatica ERP because the {0} replacement order total is $0.";
		public const string ShipmentWithoutBoxes = "The {0} shipment could not be processed because it does not contain any boxes. Add at least one box with items and process the shipment again.";
		public const string ShipmentWithoutDate = "The {0} shipment could not be processed because it does not have a shipment date.";
		public const string ShipmentIsEmpty = "The {0} shipment could not be processed because it does not contain any items. Add at least one item and process the shipment again.";
		public const string InventoryIsEmpty = "No product availability information has been exported for the {0} item.";
		public const string FeedProcessingUnexpectedStatus = "An unexpected error occurred while processing feed documents in Amazon. Feed processing status: {0}";
		public const string ShipmentExternError = "The {0} shipment could not be exported because of the following error: {1}";
		public const string ProductAvailabilityExternError = "The product availability information could not be exported for the {0} item because of the following error: {1}";
		public const string FeedDocumentIllformed = "The shipment document was malformed and could not be processed in Amazon. Process the shipment again.";
		public const string NotSupportedDropshipShipment = "The {0} shipment could not be processed because drop shipments are not supported for seller-fulfilled orders. Update the shipment information in your Amazon seller account manually.";
		public const string NotSupportedInvoiceShipment = "The {0} shipment could not be exported because the order has been invoiced. Update the shipment information in your Amazon seller account manually.";
		public const string ExportedShipmentCannotModify = "The {0} shipment for the Amazon order cannot be corrected because it has already been exported to Amazon.";
		public const string SellingPartnerIdNotProvidedPrepare = "Shipments could not be prepared. Re-authorize the store on the Amazon Stores (BC201020) form, and prepare the Shipment entity again.";
		public const string SellingPartnerIdNotProvidedProcess = "The shipment could not be processed. Reauthorize the store on the Amazon Stores (BC201020) form, and process the record again.";
		public const string ProductAvailabilityCannotBeProcessedBecauseOfSellingPartnerId = "The product availability information could not be exported for the {0} item because the Seller Partner ID is not specified on the Connection Settings tab of the Amazon Stores (BC201020) form. Add the Seller Partner ID and process the product availability record again.";
		public const string OrderShippingMappingIsMissing = "The order could not be imported because the {0} store shipping method is not mapped to a Ship Via code or the mapping is inactive on the Amazon Stores (BC201020) form.";
		public const string LogPaymentSkippedOrderNotShipped = "The {0} payment could not be processed because the order has not yet been shipped in the Amazon seller account. Ship the order and process the payment again.";
		public const string PaymentNotReadyToBeProcessed = "The payment is not ready to be imported from Amazon. Import the payment after the order is fully shipped in the Amazon seller account.";
		public const string PaymentIsDeferredAndCannotBeImported = "The payment is a deferred payment and cannot be imported until it is released in the Amazon seller account.";
		public const string CannotActivateBecauseofAdvancedSOInvoices = "The Sales Invoice entity cannot be activated because the Advanced SO Invoices feature is disabled on the Enable/Disable Features (CS100000) form. Enable the feature and then activate the entity.";
		public const string SellerPartnerIDmustBeSpecified = "The Seller Partner ID must be specified when the Shipment entity is activated.";
		public const string SellerFulfilledOrderTypeMustBeSpecified = "The Seller-Fulfilled Order Type box must be filled in when the Seller-Fulfilled Order entity is activated.";
		public const string ReturnChargeItemMustBeSpecifiedForSellerFulfilledRefund = "The Charge Item box must be filled in when the Seller-Fulfilled Refund entity is activated.";
		public const string ReturnChargeItemMustBeSpecifiedForMarketplaceFulfilledRefund = "The Charge Item box must be filled in when the Marketplace-Fulfilled Refund entity is activated.";
		public const string CannotProcessBecauseofAdvancedSOInvoices = "The {0} invoice could not be processed because the Advanced SO Invoices feature is disabled on the Enable/Disable Features (CS100000) form. Enable the feature and process the invoice again.";
		public const string CannotProcessBecauseofSellerFulfilledOrderTypeIsEmpty = "The order could not be processed because the Seller-Fulfilled Order Type box is not filled in on the Amazon Stores (BC201020) form. Fill in the box and process the order again.";
		public const string CannotImportPaymentInvoiceNotSynced = "The sales invoice for the Amazon order {0} has not been imported. Import the sales invoice and process the payment again.";
		public const string MultipleItemsSameCrossRefAmazon = "The seller SKU {0} in your Amazon seller account matches the alternate ID of the following items: {1}. Make sure the seller SKU is used as an alternate ID for only one active item in the ERP system, and process the record again.";
		public const string FeesNotLinkedToEntryType = "The record cannot be processed because the following Amazon fees have not been mapped for the {0} store payment method: {1}. Map the fees in the Amazon Fees table on the Payments tab of the Amazon Stores (BC201020) form, and process the record again.";
		public const string FeeTypeEmptyEntryType = "An entry type should be mapped to the Amazon fee. Either specify an entry type for the Amazon fee or deactivate the fee.";
		public const string OrderNotSynced = "The {0} order is not yet synchronized. Synchronize the order and try again.";

		public const string ConnectionEstablished = "The test connection has been successfully established.";
		public const string ServerTimeRetrieved = "Server Time has been successfully retrieved.";

		public const string ActivateFeatureForDiagnostic = "To activate the service, enable the Amazon Connector feature first.";
		public const string DescriptionForDiagnostic = "Amazon Cloud Authorization Service";
		public const string SellerSKUAndASINHaveNoMatch = "The seller SKU {0} and ASIN {1} in your Amazon seller account do not match any item's inventory ID or alternate ID in the ERP system. Make sure an item with this inventory ID or alternate ID exists in the ERP system, and process the record again.";
		public const string SellerSKUOrASINMatchIsInactive = "The seller SKU {0} and ASIN {1} in your Amazon seller account match the inventory ID or alternate ID of the following items: {2}. However, all of these items have the Inactive, Marked for Deletion, or No Sales status. Make sure the seller SKU is used as an inventory ID or alternate ID for one active item in the ERP system, and process the record again.";
		public const string SellerSKUOrASINDuplicateMatches = "The seller SKU {0} and ASIN {1} in your Amazon seller account matches the inventory ID or alternate ID of the following items: {2}. Make sure the seller SKU is used as an inventory ID or alternate ID for one active item in the ERP system, and process the record again.";
		public const string TheExternalPaymentIDIsNotCorrect = "The external payment ID must contain the Amazon order ID, followed by a semicolon and the payment number. Example: 123-4567891-2345678;1. The payment number must be an integer between 1 and the number of payments created for the current order.";
		public const string TheExternalPaymentIDIsNotCorrectWithNumberOfShipmentEvents = "The external payment ID must contain the Amazon order ID, followed by a semicolon and the payment number. Example: 123-4567891-2345678;1. The payment number for the {0} order must be an integer between 1 and {1}.";
		public const string InvoiceOrApplicationsAreNotReleased = "The payment could not be imported. Make sure that the {0} invoice and all payments applied to it have been released, and process the payment again.";
		public const string NoShipViaCodeHasBeen = "No Ship Via code has been specified for the {0} shipment. Fill in the Ship Via box for the shipment on the Shipments (SO302000) form, and process the record again.";
		public const string NoCarrierIsMapped = "No carrier is mapped with the following Ship Via code: {0}. Map the Ship Via code with a carrier in the {1} substitution list on the Substitution Lists (SM206026) form, and process the record again.";
		public const string NoShippingServiceIsMapped = "No shipping service is mapped with the following Ship Via code: {0}. Map the Ship Via code with a shipping service in the {1} substitution list on the Substitution Lists (SM206026) form, and process the record again.";
		public const string LogPaymentSkippedCreatedBeforeSyncOrdersFrom = "The payment for the {0} order has been filtered because the order was created before the earliest order date ({1}).";
		public const string WrongBindingState = "Wrong binding state: {0}";
		public const string WrongBindingCompany = "Wrong company state: {0}";
		public const string ThePaymentMethodMustBeCashCheck = "Specify a payment method that has the Cash/Check means of payment.";

		public const string FBAOrderNotShipped = "The {0} order has been skipped because its status in the external system ({1}) is not supported.";
		public const string CannotProcessBecauseAmazonFulfilledOrderTypeIsEmpty = "The order could not be processed because the Marketplace-Fulfilled Order Type box is not filled in on the Amazon Stores (BC201020) form. Fill in the box and process the order again.";
		public const string ShippingPriceItemDoesNotExist = "The shipping price item does not exist. Make sure that the correct item is specified in the Shipping Price Item box on the Orders tab of the Amazon Stores (BC201020) form, and process the record again.";
		public const string TheShippingItemIsNotSpecified = "No shipping price item has been specified. Fill in the Shipping Price Item box on the Orders tab of the Amazon Stores (BC201020) form, and process the record again.";
		public const string ShippingPriceItem = "Shipping Price Item";
		public const string GiftWrappingItemDoesNotExist = "The gift wrapping item does not exist. Make sure that the correct item is specified in the Gift Wrapping Item box on the Orders tab of the Amazon Stores (BC201020) form, and process the record again.";
		public const string GiftWrappingItemIsNotSpecified = "No gift wrapping item has been specified. Fill in the Gift Wrapping Item box on the Orders tab of the Amazon Stores (BC201020) form, and process the record again.";
		public const string FBAHasAlreadyBeenImportedAsSOInvoice = "The {0} order has already been imported from Amazon as a sales invoice.";
		public const string FetchIsNotSupportedForEntity = "The {0} entity has been deprecated. Use the {1} entity to prepare Amazon-fulfilled orders.";
		public const string FetchIsNotSupportedForAmazonPayments = "The {0} entity has been deprecated. Use the {1} entity to import payments for Amazon orders.";

		public const string ClosedFinancialGroupWithoutDate = "The {0} financial group does not have a start date or an end date. Try again later.";
		public const string FinancialGroupIsOpened = "The non-order fees have been skipped because the {0} financial group has the Open status. Make sure the settlement report is generated for the settlement period, and process the record again.";
		public const string FinancialGroupOtherCurrency = "The {0} financial group has been skipped because its currency ({1}) is different from the store currency ({2}).";
		public const string FinancialGroupStartDateMissing = "The {0} financial group has been skipped because it does not have a start date.";
		public const string FinancialGroupEndDateMissing = "The {0} financial group has been skipped because it does not have an end date.";
		public const string FinancialGroupStetementPeriodIsMissing = "No financial group exists for the settlement period specified in the external description. Make sure that there is a settlement report for the specified settlement period and import the non-order fees again.";
		public const string NonOrderFeeDescriptionIsIncorrect = "The external description does not have a valid start date or a valid end date. Delete this record and import the non-order fees again.";
		public const string FinancialGroupStartDateCantBeParsed = "The external description does not have a valid start date. Delete this record and import the non-order fees again.";
		public const string FinancialGroupEndDateCantBeParsed = "The settlement report or non-order fees have not been imported because the settlement period specified in the external description has no valid start or end date. Delete the sync record, and import the settlement report or non-order fees again.";
		public const string FeeMappingIsAbsent = "The {0} fee has been unmapped on the Payments tab of the Amazon Stores (BC201020) form. Map the fee, and process the record again.";
		public const string OrderPaymentMethodIsMissing = "No payment has been imported from Amazon or the store payment method mapping is inactive on the Amazon Stores (BC201020) form. Import any payment and then process the non-order fees.";
		public const string FinancialGroupFilterDateRangeExceedsTreshold = "The date range for importing settlement reports or non-order fees exceeds 180 days.";
		public const string FinancialGroupSyncFromDateLaterTheSepcifiedRange = "The date range of {0}–{1} used for importing settlement reports or non-order fees ends before the earliest report date ({2}) specified on the Orders tab of the Amazon Stores (BC201020) form.";
		public const string FinancialGroupFilterIsIncorrect = "The date range for importing settlement reports or non-order fees is incorrect.";
		public const string InactiveAllFeeTypes = "All non-order fees have been skipped because there is no active mapping of Amazon fees and entry types on the Payments tab of the Amazon Stores (BC201020) form. Map the fee types, and process the record again.";
		public const string GroupedFinancialEventDescription = "Transaction for Entry Type {0}";
		public const string FeeIsSkippedDueToZeroAmount = "The fee has a zero amount and will be skipped. Entry Type: {0}, Fee Description: {1}, Fee Date: {2}.";
		public const string NoValidToken = "Authorization in the Amazon service has failed because no valid token has been received.";
		public const string AuthorizationError = "The connection to the Amazon service cannot be established. Try running the operation again or restarting the application. Please contact your Acumatica support provider if the issue is not resolved after several connection attempts.";
		public const string ItemIsSplittedWithinDifferentPackages = "The {0} shipment could not be processed because the {1} item has been added to multiple packages. Add the item to a single package, and process the shipment again.";

		public const string NotAllPaymentReady = "The payment is not ready to be imported. Try again later.";
		public const string FullPaymentIsExpected = "The payment with the {0} external ID cannot be imported using the {1} entity. Use the {2} entity instead.";
		public const string OrderAlreadyHasFullPayment = "A partial payment cannot be imported for the {0} order because the order already has the full payment imported to the system.";
		public const string OrderHasPartialPayments = "The {0} full payment cannot be imported for the {1} order because the order already has partial payments imported to the system. On the Sync History (BC301000) form, delete the sync record with the {0} external ID and add a new one with the {2} external ID instead.";
		public const string PaymentCannotBeProcessedUsingEntity = "The payment with the {0} external ID has already been imported using the {1} entity, which was deprecated after that.";
		public const string PaymentAlreadyImportedAs = "The payment for the {0} order has already been imported using the {1} entity. The payment ID is {2}.";
		public const string PaymentCannotBeProcessedBecauseOfInvoice = "The payment cannot be imported. Make sure that the {0} invoice and all payments applied to it have been released, and process the record again.";
		public const string PaymentCannotBeProcessedBecauseOfApplications = "The payment with the {0} external ID cannot be imported because the corresponding {1} order has the following imported payments that have not been released yet: {2}. Release the payments first, and then process the record again. To avoid such cases further, we recommend enabling the automatic release of payments.";

		public const string NoOrderTypeForFBAReturn = "The return cannot be imported because no order type is specified in the Marketplace-Fulfilled Return Type box on the Orders tab of the Amazon Stores (BC201020) form.";
		public const string NoOrderTypeForFBMReturn = "The return cannot be imported because no order type is specified in the Seller-Fulfilled Return Type box on the Orders tab of the Amazon Stores (BC201020) form.";
		public const string SkipSyncForRecordCannotFindInReport = "The return cannot be imported because it is not in the Amazon return report.";
		public const string SkipSyncForRecordCannotFindInFinancialEvent = "The return cannot be imported because it is not in the Amazon financial event.";
		public const string ReportGenerationError = "The return report cannot be generated. The error code is {0}. Try again later.";
		public const string OriginalPaymentNotImported = "The return for the {0} Amazon order cannot be imported because no order payment has been imported. Import the payment first and try again.";
		public const string FinancialEventNotFound = "The non-order fees have not been imported because no financial events have been found for the settlement period specified in the external description. Make sure that financial events are posted for the settlement period, and process the record again.";

		public const string RegionNotFound = "The {0} region was not found.";
		public const string MarketplaceNotFound = "The {0} marketplace was not found.";

		public const string	SalesOrderExternalRefDoesNotMatch = "The external reference of the sales order in ERP does not match the order ID from the Amazon store. Either remove the value from the External Reference box or replace it with the Amazon order ID for the sales order on the Sales Orders (SO301000) form, and sync the record again.";
		public const string FinancialGroupNotFound = "No settlement report exists for the specified external ID. Delete the sync record, and import the settlement report again.";
		public const string SettlementReportPaymentMethodMissedOrInactive = "The settlement report has not been imported because there is no active mapping for the store payment method and the store currency with an ERP payment method on the Payments tab of the Amazon Stores (BC201020) form. Configure the mapping, and process the record again.";
		public const string SettlementInvalidPeriod = "The settlement report has not been imported because the settlement period specified in the external description has no valid start or end date. Delete the sync record, and import the settlement report again.";
		public const string SettlemenReportWithoutEvents = "The settlement report has not been imported because no transactions have been found for the settlement period specified in the external description. Make sure that transactions are posted to the {0} settlement period, and process the record again.";
		public const string PaymentMethodNotFound = "At least one active payment method must be configured.";
		public const string ValueTruncated = "The {0} value generated for the {1} field was truncated because its length exceeded the limit of {2} set in the system.";
		public const string TotalTransactionCount = "Total transaction count: {0}.";
		public const string SettlementReportEarliestDateLaterThenFromDate = "The settlement report has not been imported because it was created before the date specified in the Earliest Report Date box on the Orders tab of the Amazon Stores (BC201020) form.";

		public const string TaxZoneMappingRequired = "The Tax Zone and Tax ID columns must be filled in.";
		public const string TaxZoneAlreadyExist = "The tax zone is already used in another mapping.";
		public const string DefaultTaxZoneAlreadyExist = "Only one combination of a tax zone and tax can be marked as the default combination.";
		public const string TaxZoneNotActive = "One combination of a tax zone and tax must be marked as the default one in the Taxes section on the Orders tab, and the tax zone and tax must be active.";
		public const string TaxZoneNotFound = "The order cannot be imported because the {0} postal code, {1} state, or {2} country of the ship-to address of the order does not match any active tax zone specified for the store in the Taxes section on the Orders tab of the Amazon Stores (BC201020) form. For the store, add an active tax zone that the order ship-to address matches, and process the record again.";
		public const string TaxNotValid = "The {0} tax does not belong to the {1} tax zone. In the Taxes section on the Orders tab of the Amazon Stores (BC201020) form, add an active tax zone that the order ship-to address matches, and process the record again.";
		public const string CurrentBankStatementWillBeUnlockedForManualMatchingConfirmation = "The current bank statement will be unlocked for manual matching. Do you want to proceed?";
	}

	[PXLocalizable()]
	public static class AmazonCaptions
	{
		public const string FBAEntity = "Marketplace-Fulfilled Order";
		public const string FBMOrderType = "Seller-Fulfilled Order Type";
		public const string FBAOrderType = "Marketplace-Fulfilled Order Type";

		public const string SalesInvoicesDiscountDetails = "Sales Invoice Discount Details";
		public const string Payment = "Payment";
		public const string ChargeItem = "Charge Item";

		//Amazon Marketplaces
		public const string Canada = "Canada";
		public const string US = "United States of America";
		public const string Mexico = "Mexico";
		public const string Brazil = "Brazil";

		public const string Singapore = "Singapore";
		public const string Australia = "Australia";
		public const string Japan = "Japan";

		public const string Spain = "Spain";
		public const string UnitedKingdom = "United Kingdom";
		public const string France = "France";
		public const string Netherlands = "Netherlands";
		public const string Germany = "Germany";
		public const string Italy = "Italy";
		public const string Sweden = "Sweden";
		public const string Poland = "Poland";
		public const string Egypt = "Egypt";
		public const string Turkey = "Turkey";
		public const string SaudiArabia = "Saudi Arabia";
		public const string UnitedArabEmirates = "United Arab Emirates";
		public const string India = "India";

		//Amazon Seller Region
		public const string NorthAmerica = "North America";
		public const string Europe = "Europe";
		public const string FarEast = "Far East";

		//Store Configuration
		public const string CloudAuth = "Cloud Authorization";
		public const string SelfAuth = "Self-Authorization";
		//Amazon API Object Descriptions
		public const string AmazonOrderId = "Amazon Order Id";
		public const string PurchaseDate = "Purchase Date";
		public const string OrderStatus = "Order Status";
		public const string LatestShipDate = "Latest Shipment Date";
		public const string FulfillmentChannel = "Fulfillment Channel";
		public const string OrderItems = "Order Items";
		public const string BuyerInfo = "Buyer Info";

		public const string Order = "Order";
		public const string ShippingAddress = "Shipping Address";
		public const string BuyerEmail = "Buyer Email";
		public const string BuyerName = "Buyer Name";
		public const string Name = "Name";
		public const string PurchaseOrderNumber = "Purchase Order Number";
		public const string AddressLine1 = "Address Line 1";
		public const string AddressLine2 = "Address Line 2";
		public const string AddressLine3 = "Address Line 3";
		public const string City = "City";
		public const string County = "County";
		public const string District = "District";
		public const string StateOrRegion = "State Or Region";
		public const string PostalCode = "Postal Code";
		public const string Phone = "Phone";
		public const string SellerSKU = "Seller SKU";
		public const string Title = "Title";
		public const string QuantityOrdered = "Quantity Ordered";
		public const string ItemPrice = "Item Price";
		public const string ShippingPrice = "Shipping Price";
		public const string ItemTax = "Item Tax";
		public const string ShippingDiscount = "Shipping Discount";
		public const string PromotionDiscount = "Promotion Discount";
		public const string CODFeeDiscount = "COD Fee Discount";
		public const string IsGift = "Is Gift";
		public const string ScheduledDeliveryStartDate = "Scheduled Delivery Start Date";
		public const string CurrencyCode = "Currency Code";
		public const string Amount = "Amount";
		public const string CurrencyAmount = "Currency Amount";
		public const string PaymentExecutionDetail = "Payment Execution Detail";
		public const string PaymentMethod = "Payment Method";
		public const string SerialNumberRequired = "Serial Number Required";
		public const string ScheduledDeliveryEndDate = "Scheduled Delivery End Date";
		public const string ConditionNote = "Condition Note";
		public const string CODFee = "COD Fee";
		public const string PromotionDiscountTax = "Promotion Discount Tax";
		public const string ShippingTax = "Shipping Tax";
		public const string ASIN = "ASIN";
		public const string BuyerTaxInfo = "Buyer Tax Info";
		public const string BuyerCounty = "Buyer County";
		public const string AddressType = "Address Type";
		public const string FulfillmentInstruction = "Fulfillment Instruction";
		public const string EarliestDeliveryDate = "Earliest Delivery Date";
		public const string EarliestShipDate = "Earliest Ship Date";
		public const string ShipmentServiceLevelCategory = "Shipment Service Level Category";
		public const string MarketplaceId = "Marketplace Id";
		public const string OrderTotal = "Order Total";
		public const string ShipServiceLevel = "Shipment Service Level";
		public const string OrderType = "Order Type";
		public const string OrderChannel = "Order Channel";
		public const string SalesChannel = "Sales Channel";
		public const string SellerOrderId = "Seller Order Id";
		public const string FeeType = "Fee Type";
		public const string FeeAmount = "Fee Amount";
		public const string ChargeType = "Charge Type";
		public const string ChargeAmount = "Charge Amount";
		public const string OrderItemId = "Order Item Id";
		public const string SubAccount = "Subaccount";
		public const string ReplacedOrderId = "Replaced Order ID";
		public const string IsReplacementOrder = "Is Replacement Order";
		public const string LatestDeliveryDate = "Latest Delivery Date";

		// Listings
		public const string SKU = "SKU";
		public const string Summaries = "Summaries";
		public const string Attributes = "Attributes";
		public const string Issues = "Issues";
		public const string Offers = "Offers";
		public const string FulfillmentAvailability = "Fulfillment Availability";
		public const string Procurement = "Procurement";
		public const string ProductType = "Product Type";
		public const string ConditionType = "Condition Type";
		public const string Status = "Status";
		public const string FnSku = "FnSku";
		public const string ItemName = "Item Name";
		public const string CreatedDate = "Created Date";
		public const string LastUpdatedDate = "Last Updated Date";
		public const string MainImage = "Main Image";
		public const string FulfillmentChannelCode = "Fulfillment Channel Code";
		public const string Quantity = "Quantity";
		public const string Code = "Code";
		public const string Message = "Message";
		public const string Severity = "Severity";
		public const string AttributeNames = "Attribute Names";
		public const string OfferType = "Offer Type";
		public const string Price = "Price";
		public const string Points = "Points";
		public const string CostPrice = "Cost/Price";

		// Features
		public const string AdvancedSOInvoicesFeature = "Advanced SO Invoices";

		// Amazon Details
		public const string SalesInvoiceLineEntityType = "IL";
		public const string SalesInvoiceLineEntity = "Sales Invoice Line";

		// Non order fee
		public const string NonOrderFee = "Non-Order Fees";
		public const string OrderFeeType = "Order Fee";
		public const string NonOrderFeeType = "Non-Order Fee";
		public const string RefundFeeType = "Refund Fee";
		public const string CashTransaction = "Cash Transaction";

		public const string Shipment = "Shipment";
		public const string ShipmentID = "Shipment Id";
		public const string ShipmentConfirmationID = "Shipment Confirmation ID";
		public const string AmazonReferenceID = "Amazon Reference ID";
		public const string ShipFromAddress = "Ship-From Address";
		public const string Destination = "Destination";
		public const string Source = "Source";
		public const string SourceType = "Source Type";
		public const string DestinationType = "Destination Type";
		public const string Items = "Items";
		public const string LabelOwner = "Label Owner";
		public const string TransportationOption = "Transportation Option";
		public const string Carrier = "Carrier";
		public const string AlphaCode = "Alpha Code";
		public const string ShippingMode = "Shipping Mode";
		public const string ShippingSolution = "Shipping Solution";
		public const string InboundPlan = "Inbound Plan";

		// Settlement report
		public const string SettlementReport = "Settlement Report";
		public const string SettlementReportId = "Event Group ID";
		public const string ProcessingStatus = "Processing Status";
		public const string FundTansferStatus = "Fund Transfer Status";
		public const string OriginalTotal = "Original Total";
		public const string FundTransferDate = "Fund Transfer Date";
		public const string TraceId = "Trace ID";
		public const string AccountTail = "Account Tail";
		public const string BeginningBalance = "Beginning Balance";
		public const string FinancialEventGroupStart = "Financial Event Group Start Date";
		public const string FinancialEventGroupEnd = "Financial Event Group End Date";
		public const string SettlementTransaction = "Settlement Transaction";
		public const string SettlementTransactions = "Settlement Transactions";
		public const string MarketplaceName = "Marketplace Name";
		public const string PostedDate = "Posted Date and Time";
		public const string BankTransferID = "Bank Transfer ID";
		public const string Currency = "Currency";
		public const string TotalCharges = "Total charges";
		public const string TotalFees = "Total Fees";
		public const string PromotionCharges = "Promotion Charges";
		public const string TotalChargesAdjustments = "Total Charge Adjustments";
		public const string TotalFeeAdjustments = "Total Fee Adjustments";
		public const string PromotionChargeAdjustments = "Promotion Charge Adjustments";
		public const string CountOfTransactions = "Count of Transactions";
		public const string LatestTransactionDate = "Latest Transaction Date";
		public const string OrderId = "Amazon Order ID";
		public const string DisableManualMatching = "Disable Manual Matching";
		public const string AllowManualMatching = "Allow Manual Matching";
		#region CABankTranHeader -> Status values
		public const string Locked = "Locked";
		public const string Unlocked = "Unlocked";
		#endregion
	}
}
