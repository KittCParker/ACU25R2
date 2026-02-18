using PX.Commerce.Amazon.API;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon
{
	#region BCMappedEntity
	public abstract class BCMappedEntity<ExternType, LocalType> : MappedEntity<ExternType, LocalType>
		where ExternType : BCAPIEntity, IExternEntity
		where LocalType : CBAPIEntity, ILocalEntity
	{
		public BCMappedEntity(String entType)
			: base(AmazonConnector.TYPE, entType)
		{ }
		public BCMappedEntity(BCSyncStatus status)
			: base(status)
		{
		}
		public BCMappedEntity(String entType, LocalType entity, Guid? id, DateTime? timestamp)
			: base(AmazonConnector.TYPE, entType, entity, id, timestamp)
		{
		}
		public BCMappedEntity(String entType, ExternType entity, String id, String description, DateTime? timestamp)
			: base(AmazonConnector.TYPE, entType, entity, id, description, timestamp)
		{
		}
		public BCMappedEntity(String entType, ExternType entity, String id, String description, DateTime? timestamp, DateTime? externalCreatedTS)
			: base(AmazonConnector.TYPE, entType, entity, id, description, timestamp, externalCreatedTS)
		{
		}
		public BCMappedEntity(String entType, ExternType entity, String id, String description, String hash)
			: base(AmazonConnector.TYPE, entType, entity, id, description, hash)
		{
		}
	}
	#endregion

	#region SalesOrders

	public abstract class BCMappedOrderEntity : BCMappedEntity<Order, SalesOrder>
	{
		public BCMappedOrderEntity(String entType)
			: base(entType)
		{ }
		public BCMappedOrderEntity(BCSyncStatus status)
			: base(status)
		{ }
		public BCMappedOrderEntity(String entType, SalesOrder entity, Guid? id, DateTime? timestamp)
			: base(entType, entity, id, timestamp)
		{ }
		public BCMappedOrderEntity(String entType, Order entity, String id, String description, DateTime? timestamp, DateTime? externalCreatedTS)
			: base(entType, entity, id, description, timestamp, externalCreatedTS)
		{ }
		public BCMappedOrderEntity(String entType, Order entity, String id, String description, String hash)
			: base(entType, entity, id, description, hash)
		{ }
	}

	public class MappedFBMOrder : BCMappedOrderEntity
	{
		public const String TYPE = BCEntitiesAttribute.Order;

		public MappedFBMOrder()
			: base(TYPE)
		{ }
		public MappedFBMOrder(SalesOrder entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp)
		{ }
		public MappedFBMOrder(Order entity, String id, String description, DateTime? timestamp, DateTime? externalCreatedTS)
			: base(TYPE, entity, id, description, timestamp, externalCreatedTS)
		{ }
	}

	public class MappedFBAOrder : BCMappedOrderEntity
	{
		public const String TYPE = BCEntitiesAttribute.OrderOfTypeInvoice;
		public MappedFBAOrder()
			: base(TYPE)
		{ }
		public MappedFBAOrder(SalesOrder entity, Guid? id, DateTime? timestamp)
		: base(TYPE, entity, id, timestamp)
		{ }
		public MappedFBAOrder(Order entity, String id, String description, DateTime? timestamp, DateTime? externCreatedTimeStamp)
			: base(TYPE, entity, id, description, timestamp, externCreatedTimeStamp)
		{ }
	}
	#endregion

	#region MappedInvoice
	public class MappedInvoice : BCMappedEntity<Order, SalesInvoice>
	{
		public const String TYPE = BCEntitiesAttribute.SOInvoice;

		public MappedInvoice()
			: base(TYPE)
		{ }
		public MappedInvoice(SalesInvoice entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedInvoice(Order entity, String id, String description, DateTime? timestamp, DateTime? externalCreatedTS)
			: base(TYPE, entity, id, description, timestamp, externalCreatedTS) { }
	}
	#endregion

	#region MappedPayment
	public class MappedPayment : BCMappedEntity<ExternalPaymentData, Payment>
	{
		public const String TYPE = BCEntitiesAttribute.PaymentObsolete;

		public MappedPayment()
			: base(TYPE)
		{ }
		public MappedPayment(Payment entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedPayment(ExternalPaymentData entity, String id, String description, DateTime? timestamp, DateTime? externalCreatedTS)
			: base(TYPE, entity, id, description, timestamp, externalCreatedTS) { }
	}

	/// <summary>
	/// Represents a mapped Amazon payment group entity for synchronization between Acumatica ERP and Amazon.
	/// </summary>
	/// <remarks>
	/// This class is used to map payment group data between the external Amazon system (<see cref="Order"/>) and the local Acumatica system (<see cref="SalesOrder"/>).
	/// </remarks>
	public class MappedAmazonPaymentGroup : BCMappedEntity<Order, SalesOrder>
	{
		/// <summary>
		/// The entity type identifier for Amazon payment groups.
		/// </summary>
		public const String TYPE = BCEntitiesAttribute.Payment;

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedAmazonPaymentGroup"/> class.
		/// </summary>
		public MappedAmazonPaymentGroup()
		: base(TYPE)
		{ }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedAmazonPaymentGroup"/> class with local sales order data.
		/// </summary>
		/// <param name="localSalesOrder">The local sales order entity.</param>
		/// <param name="id">The local identifier.</param>
		/// <param name="timestamp">The timestamp of the latest update of the local entity.</param>
		public MappedAmazonPaymentGroup(SalesOrder localSalesOrder, Guid? id, DateTime? timestamp)
		: base(TYPE, localSalesOrder, id, timestamp) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedAmazonPaymentGroup"/> class with external order data.
		/// </summary>
		/// <param name="externalOrder">The external order entity from Amazon.</param>
		/// <param name="id">The external identifier.</param>
		/// <param name="description">The description of the external entity.</param>
		/// <param name="timestamp">The timestamp of the latest update of the external entity.</param>
		/// <param name="externalCreatedTS">The timestamp of the creation of the external entity.</param>
		public MappedAmazonPaymentGroup(Order externalOrder, String id, String description, DateTime? timestamp, DateTime? externalCreatedTS)
		: base(TYPE, externalOrder, id, description, timestamp, externalCreatedTS) { }
	}
	#endregion

	#region MappedShipment
	public class MappedShipment : BCMappedEntity<AmazonFulfillmentData, BCShipments>
	{
		public const String TYPE = BCEntitiesAttribute.Shipment;

		public MappedShipment()
			: base(TYPE)
		{ }
		public MappedShipment(BCShipments entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedShipment(AmazonFulfillmentData entity, String id, String description, DateTime? timestamp, String hashcode, DateTime? externalCreatedTS)
			: base(TYPE, entity, id, description, timestamp, externalCreatedTS) { ExternHash = hashcode; }
	}
	#endregion

	#region MappedStockItem
	public class MappedProductLinkingItem : BCMappedEntity<MerchantListingData, StockItem>
	{
		public const String TYPE = BCEntitiesAttribute.ProductLinkingOnly;

		public MappedProductLinkingItem()
			: base(TYPE)
		{ }
		public MappedProductLinkingItem(StockItem entity, Guid? id, DateTime? timestamp)
			: base(TYPE, entity, id, timestamp) { }
		public MappedProductLinkingItem(MerchantListingData entity, String id, String description, DateTime? timestamp, DateTime? externalCreatedTS)
			: base(TYPE, entity, id, description, timestamp, externalCreatedTS) { }
	}
	#endregion

	#region MappedReplenishmentShipment
	public class MappedTransferOrder : BCMappedEntity<InventoryShipment, SalesOrder>
	{
		public MappedTransferOrder()
			: base(BCEntitiesAttribute.MarketplaceTransferOrder)
		{ }
		public MappedTransferOrder(SalesOrder entity, Guid? id, DateTime? timestamp)
			: base(BCEntitiesAttribute.MarketplaceTransferOrder, entity, id, timestamp) { }
		public MappedTransferOrder(InventoryShipment entity, String id, String description, DateTime? timestamp, DateTime? externalCreatedTS)
			: base(BCEntitiesAttribute.MarketplaceTransferOrder, entity, id, description, timestamp, externalCreatedTS) { }
	}

	public class MappedTransferReceipt : BCMappedEntity<LedgerReport, TransferOrder>
	{
		public MappedTransferReceipt()
			: base(BCEntitiesAttribute.MarketplaceTransferReceipt)
		{ }
		public MappedTransferReceipt(TransferOrder entity, Guid? id, DateTime? timestamp)
			: base(BCEntitiesAttribute.MarketplaceTransferReceipt, entity, id, timestamp) { }
		public MappedTransferReceipt(LedgerReport entity, string id, string description, DateTime? timestamp, DateTime? externalCreatedTS)
			: base(BCEntitiesAttribute.MarketplaceTransferReceipt, entity, id, description, timestamp, externalCreatedTS) { }
	}
	#endregion

    #region MappedAvailability
    public class MappedAvailability : BCMappedEntity<InventoryMessageData, StorageDetailsResult>
    {
        public const String TYPE = BCEntitiesAttribute.ProductAvailability;

        public MappedAvailability()
            : base(TYPE)
        { }
        public MappedAvailability(StorageDetailsResult entity, Guid? id, DateTime? timestamp, Int32? parent)
            : base(TYPE, entity, id, timestamp)
        {
            UpdateParentExternTS = true;
        }
        public MappedAvailability(InventoryMessageData entity, String id, String description, DateTime? timestamp, Int32? parent, DateTime? externalCreatedTS)
            : base(TYPE, entity, id, description, timestamp, externalCreatedTS)
        {
            UpdateParentExternTS = true;
        }
    }

	#endregion

	#region MappedNonOrderFee
	public class MappedNonOrderFee : BCMappedEntity<NonOrderFeeGroup, CashTransactionGroup>
	{
		public MappedNonOrderFee()
			: base(BCEntitiesAttribute.NonOrderFee) { }

		public MappedNonOrderFee(NonOrderFeeGroup entity, String id, String description, DateTime? timestamp)
			: base(BCEntitiesAttribute.NonOrderFee, entity, id, description, timestamp) { }
	}
	#endregion

	#region MappedRefund
	public class MappedRefundBase<TOrderReturnData> : BCMappedEntity<OrderRetuns<TOrderReturnData>, SalesOrder>
		where TOrderReturnData : OrderReturnData, new()
	{
		public MappedRefundBase(string entityType)
		  : base(entityType) { }

		public MappedRefundBase(string entityType, SalesOrder entity, Guid? id, DateTime? timestamp)
		  : base(entityType, entity, id, timestamp) { }

		public MappedRefundBase(string entityType, OrderRetuns<TOrderReturnData> entity, string id, string description, DateTime? timestamp)
		  : base(entityType, entity, id, description, timestamp) { }
	}

	public class MappedAmazonRefund : MappedRefundBase<AmazonOrderReturnData>
	{
		public const string TYPE = BCEntitiesAttribute.OrderOfTypeInvoiceRefund;

		public MappedAmazonRefund()
		  : base(TYPE) { }

		public MappedAmazonRefund(SalesOrder entity, Guid? id, DateTime? timestamp)
		  : base(TYPE, entity, id, timestamp) { }

		public MappedAmazonRefund(OrderRetuns<AmazonOrderReturnData> entity, string id, string description, DateTime? timestamp)
		  : base(TYPE, entity, id, description, timestamp) { }
	}

	public class MappedSellerRefund : MappedRefundBase<SellerOrderReturnData>
	{
		public const string TYPE = BCEntitiesAttribute.SellerFulfilledOrderRefunds;

		public MappedSellerRefund()
		  : base(TYPE) { }

		public MappedSellerRefund(SalesOrder entity, Guid? id, DateTime? timestamp)
		  : base(TYPE, entity, id, timestamp) { }

		public MappedSellerRefund(OrderRetuns<SellerOrderReturnData> entity, string id, string description, DateTime? timestamp)
		  : base(TYPE, entity, id, description, timestamp) { }
	}
	#endregion

	#region MappedSettlementReport
	/// <summary>
	/// Defines the mapped settlement report entity.
	/// </summary>
	public class MappedSettlementReport : BCMappedEntity<SettlementReport, BankStatement>
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="MappedSettlementReport"/> class.
		/// </summary>
		public MappedSettlementReport()
			: base(BCEntitiesAttribute.SettlementReport) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedSettlementReport"/> class.
		/// </summary>
		/// <param name="entity">The external settlement report data.</param>
		/// <param name="id">The external id of the settlement report.</param>
		/// <param name="description">The external description the settlement report refers to.</param>
		/// <param name="hash">The hash of the current state of the external settlement report.</param>
		public MappedSettlementReport(SettlementReport entity, string id, string description, string hash)
			: base(BCEntitiesAttribute.SettlementReport, entity, id, description, hash) { }

		/// <summary>
		/// Initializes a new instance of the <see cref="MappedSettlementReport"/> class.
		/// </summary>
		/// <param name="entity">The local bank statement data.</param>
		/// <param name="id">The local id of the bank statement.</param>
		/// <param name="timestamp">The timestamp of the latest update of the local entity.</param>
		public MappedSettlementReport(BankStatement entity, Guid? id, DateTime? timestamp)
			: base(BCEntitiesAttribute.SettlementReport, entity, id, timestamp) { }
	}
	#endregion
}
