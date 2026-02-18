using PX.Api.ContractBased.Models;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Objects.SO;
using System;

namespace PX.Commerce.Amazon
{
	/// <summary>
	/// Represents a restrictor for Amazon FBM sales order synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class AmazonSalesOrderRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict<MappedFBMOrder>(mapped, delegate (MappedFBMOrder obj)
			{
				BCBindingExt bindingExt = processor.GetBindingExt<BCBindingExt>();

				if (obj.Extern != null
					&& (obj.Extern.OrderStatus == OrderStatus.Pending
						|| obj.Extern.OrderStatus == OrderStatus.PendingAvailability
						|| obj.Extern.OrderStatus == OrderStatus.Unfulfillable))
				{
					return new FilterResult(FilterStatus.Filtered,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogOrderSkippedExternStatusNotSupported, obj.Extern.AmazonOrderId,
							PXMessages.LocalizeFormatNoPrefixNLA(obj.Extern.OrderStatus.ToString())));
				}

				return null;
			});
		}
	}

	/// <summary>
	/// Processes FBM sales order in the Amazon connector.
	/// </summary>
	[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.Order, BCCaptions.Order, 210,
		IsInternal = false,
		Direction = SyncDirection.Import,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(SOOrderEntry),
		ExternTypes = [typeof(Order)],
		LocalTypes = [typeof(SalesOrder)],
		AcumaticaPrimaryType = typeof(SOOrder),
		AcumaticaPrimarySelect = typeof(Search2<
			SOOrder.orderNbr,
			InnerJoin<BCBindingAmazon,
				On<BCBindingAmazon.sellerFulfilledOrderType, Equal<SOOrder.orderType>>,
			InnerJoin<BCBinding,
				On<BCBindingAmazon.bindingID, Equal<BCBinding.bindingID>>>>,
			Where<BCBinding.connectorType, Equal<Current<BCSyncStatusEdit.connectorType>>,
				And<BCBinding.bindingID, Equal<Current<BCSyncStatusEdit.bindingID>>>>>),
		URL = "orders-v3/order/{0}"
		)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderLine, EntityName = BCCaptions.OrderLine, AcumaticaType = typeof(SOLine))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderAddress, EntityName = BCCaptions.OrderAddress, AcumaticaType = typeof(SOOrder))]
	public class AmazonFBMSalesOrderProcessor : AmazonOrderBaseProcessor<MappedFBMOrder>, IProcessor
	{
		/// <inheritdoc/>
		protected override FilterOrders CreateFilter(DateTime? minDateTime, DateTime? maxDateTime)
		{
			FilterOrders filter = base.CreateFilter(minDateTime, maxDateTime);

			filter.FulfillmentChannels = FulfillmentChannel.MFN;
			filter.OrderStatuses = new()
			{
				OrderStatus.Unshipped,
				OrderStatus.Shipped,
				OrderStatus.PartiallyShipped,
				OrderStatus.Canceled
			};

			return filter;
		}

		/// <inheritdoc/>
		protected override void MapFreight(SalesOrder impl, decimal? freight, BCBindingAmazon bCBindingAmazon) =>
			impl.Totals = new()
			{
				OverrideFreightAmount = new() { Value = true },
				Freight = freight.ValueField(),
			};

		/// <inheritdoc/>
		protected override DateTime? GetOrderDate(Order orderData) => orderData.PurchaseDate.
			ToDate(timeZone: PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<Objects.BCBindingExt>().OrderTimeZone));

		/// <inheritdoc/>
		protected override BCMappedOrderEntity CreateMappedOrder(Order externalOrder) =>
			new MappedFBMOrder(externalOrder, externalOrder.AmazonOrderId?.ToString(), externalOrder.AmazonOrderId?.ToString(), externalOrder.LastUpdateDate.ToDate(), externalOrder.PurchaseDate?.ToDate());

		/// <inheritdoc/>
		protected override BCMappedOrderEntity CreateMappedOrder(SalesOrder localOrder) =>
			new MappedFBMOrder(localOrder, localOrder.SyncID, localOrder.SyncTime);

		/// <inheritdoc/>
		protected override StringValue GetOrderType(BCBindingAmazon bCBindingAmazon) =>
			bCBindingAmazon.SellerFulfilledOrderType.ValueField();

		protected override (string WarehouseCD, string LocationCD) MarketplaceWarehouseLocation => (string.Empty, string.Empty);
	}
}
