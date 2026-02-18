#nullable enable
using PX.Api.ContractBased.Models;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CA;
using PX.Objects.Common.Extensions;
using PX.Objects.IN;
using PX.Objects.SO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon
{
	/// <summary>
	/// Represents a restrictor for Amazon FBA refund synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class AmazonFBARefundRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict<MappedAmazonRefund>(mapped, delegate (MappedAmazonRefund obj)
			{
				if (obj.Extern?.OrderReturnList?.Any() != true)
				{
					return new FilterResult(FilterStatus.Filtered, PXMessages.Localize(AmazonMessages.SkipSyncForRecordCannotFindInReport));
				}

				if (obj.Extern?.FinancialEventList?.Any() != true)
				{
					return new FilterResult(FilterStatus.Filtered,
							PXMessages.Localize(AmazonMessages.SkipSyncForRecordCannotFindInFinancialEvent));
				}

				if (processor is AmazonFBARefundProcessor amazonRefundsProcessor)
				{
					var orderStatus = amazonRefundsProcessor.GetOriginalOrderStatus(obj.ExternID);
					//If the Sales order sync record is not in Synchronized, Pending status, then the Refund Entity should not be processed as it depends on the Sales Order entity.
					bool shouldSkipIfOrderNotSync = orderStatus == null || orderStatus.LocalID == null;
					if (shouldSkipIfOrderNotSync)
					{
						return new FilterResult(FilterStatus.Filtered,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogRefundSkippedOrderNotSynced, obj.ExternID));
					}

					BCSyncStatus? paymentStatus = amazonRefundsProcessor.SelectStatusChildren([orderStatus.SyncID], [BCEntitiesAttribute.Payment, BCEntitiesAttribute.PaymentObsolete])?
											.FirstOrDefault(x => x.LocalID != null);
					if (paymentStatus == null)
					{
						return new FilterResult(FilterStatus.Filtered,
							PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.OriginalPaymentNotImported, obj.ExternID));
					}
				}

				return null;
			});
		}
	}

	/// <summary>
	/// Processes FBA refund in the Amazon connector.
	///</summary>
	[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.OrderOfTypeInvoiceRefund, BCCaptions.MarketplaceFulfilledRefund, 244,
	  IsInternal = false,
	  Direction = SyncDirection.Import,
	  PrimaryDirection = SyncDirection.Import,
	  PrimarySystem = PrimarySystem.Extern,
	  PrimaryGraph = typeof(PX.Objects.SO.SOOrderEntry),
	  ExternTypes = new Type[] { },
	  LocalTypes = new Type[] { },
	  AcumaticaPrimaryType = typeof(PX.Objects.SO.SOOrder),
	  URL = "orders-v3/order/{0}",
	  Requires = new string[] { BCEntitiesAttribute.OrderOfTypeInvoice },
	  RequiresOneOf = new string[] {}
	)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderLine, EntityName = BCCaptions.OrderLine, AcumaticaType = typeof(PX.Objects.SO.SOLine))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderAddress, EntityName = BCCaptions.OrderAddress, AcumaticaType = typeof(PX.Objects.SO.SOOrder))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.CustomerRefundOrder, EntityName = BCCaptions.CustomerRefundOrder, AcumaticaType = typeof(PX.Objects.SO.SOOrder))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.Payment, EntityName = BCCaptions.Payment, AcumaticaType = typeof(PX.Objects.AR.ARPayment))]
	public class AmazonFBARefundProcessor : AmazonRefundBaseProcessor<AmazonRefundBucketBase<MappedAmazonRefund, AmazonOrderReturnData>, MappedAmazonRefund, AmazonOrderReturnData>, IProcessor
	{
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
		}

		#region Import
		/// <inheritdoc/>
		protected override async Task<IEnumerable<IGrouping<string, AmazonOrderReturnData>>> GetApprovedReturnDataFromReport(CreateReportSpecification reportFilter, CancellationToken cancellationToken = default)
		{
			reportFilter.reportType = ReportTypes.GetFbaFulfillmentCustomerReturnsData;

			var reportResult = (await _reportRunner.GetRecordsFromReport(reportFilter, null, true, cancellationToken));

			return reportResult?.Where(x => string.Equals(x.Status, ReturnStatus.ReturnedToInventory, StringComparison.OrdinalIgnoreCase)).GroupBy(returnData => returnData.OrderId);
		}

		/// <summary>
		/// For FBA return report data, it doesn't have any identified info to split refund data.
		/// So we can only use the max post date info as the identified key to split the refund data.
		/// If it's a return and without any existed refund order, we put all items in one refund order
		/// If there're more items add to the FinancialEvent and their post date are greater than the post date in the existed refund order, all of them will go to a new refund order
		/// </summary>
		protected override List<(SalesOrder, List<AmazonOrderReturnData>, List<ShipmentEvent>)> SplitRefundData(AmazonRefundBucketBase<MappedAmazonRefund, AmazonOrderReturnData> bucket, List<SalesOrder> presentRefundOrders)
		{
			var data = bucket.Refunds.Extern;
			List<(SalesOrder, List<AmazonOrderReturnData>, List<ShipmentEvent>)> refundOrderList = new();
			var refundEventList = data.FinancialEventList.SelectMany(x => x.RefundEventList).ToList();
			DateTime? maxPostDate = refundEventList.Max(x => x.PostedDate);

			if (presentRefundOrders.Any() == true)
			{
				//check the presentCROrders with the order items by the post date info, if the post date doesn't match,
				//that means there are new items added to the FinancialEvent, we should create new refund order
				//ExternalRef field format: "{externOrderId};{maxOrderItemPostDate}"
				var refundOrderExternalRefs = presentRefundOrders.OrderBy(refundOrder => refundOrder.CreatedDate?.Value).Select(refundOrder => refundOrder.ExternalRef?.Value);

				DateTime? lastMaxPostDate = DateTime.MinValue;

				foreach (var externalRef in refundOrderExternalRefs)
				{
					string postDateString = externalRef.KeySplit(1, string.Empty);
					var maxPostDateItem = refundEventList.FirstOrDefault(returnItem => returnItem.PostedDate.ToString().StartsWith(postDateString));

					if (maxPostDateItem == null)
						continue;

					lastMaxPostDate = maxPostDateItem.PostedDate > lastMaxPostDate ? maxPostDateItem.PostedDate : lastMaxPostDate;
					var associatedRefundEventsWithCurrentCR = refundEventList.Where(refundEvent => refundEvent.PostedDate <= maxPostDateItem.PostedDate).ToList();
					refundEventList = refundEventList.Where(refundEvent => refundEvent.PostedDate > maxPostDateItem.PostedDate).ToList();

					refundOrderList.Add((presentRefundOrders.First(cr => cr.ExternalRef?.Value == externalRef), data.OrderReturnList, associatedRefundEventsWithCurrentCR));
				}
			}

			//The rest refund events will be imported as one refund order
			if (refundEventList.Any())
			{
				refundOrderList.Add((null, data.OrderReturnList, refundEventList));
			}

			return refundOrderList;
		}

		/// <inheritdoc/>
		protected override string GetWarehouseFromStore()
		{
			if (GetBindingExt<BCBindingAmazon>().Warehouse.HasValue)
			{
				INSite defaultFbaWarehouse = INSite.PK.Find(this, GetBindingExt<BCBindingAmazon>().Warehouse);

				if (defaultFbaWarehouse != null)
					return defaultFbaWarehouse.SiteCD.Trim();
			}

			return null;
		}

		/// <inheritdoc/>
		protected override string GetWarehouseLocationFromStore()
		{
			if (GetBindingExt<BCBindingAmazon>().LocationID.HasValue)
			{
				INLocation fbaLocation = INLocation.PK.Find(this, GetBindingExt<BCBindingAmazon>().LocationID);

				if (fbaLocation != null)
					return fbaLocation.LocationCD.Trim();
			}

			return null;
		}

		/// <inheritdoc/>
		protected override string GetExternalRefundOrderRef(List<AmazonOrderReturnData> refundReportDataList, List<ShipmentEvent> refundFinancialEvents)
		{
			return new[] { refundReportDataList.First().OrderId, refundFinancialEvents.Max(x => x.PostedDate).ToString() }.KeyCombine();
		}

		/// <inheritdoc/>
		protected override string GetMappedOrderDescription(List<AmazonOrderReturnData> refundReportDataList)
		{
			return PXMessages.LocalizeFormat(AmazonMessages.FBAReturnDescription, refundReportDataList.First().OrderId, GetBinding().BindingName);
		}

		/// <inheritdoc/>
		protected override string GetRefundPaymentDescription(string orderId, string returnId, string storeName)
		{
			return PXMessages.LocalizeFormat(AmazonMessages.FBARefundPaymentDescription, orderId, storeName);
		}

		/// <inheritdoc/>
		protected override string GetMappedOrderNote(List<AmazonOrderReturnData> refundReportDataList)
		{
			StringBuilder note = new();
			foreach(var reportData in refundReportDataList)
			{
				note.AppendLine($"{reportData.SKU} | {reportData.ReturnReason}");
			}

			return note.ToString();
		}

		/// <inheritdoc/>
		protected override string GetExternalReturnItemRef(AmazonOrderReturnData orderReturnData)
		{
			return new[] { orderReturnData.OrderId, orderReturnData.ASIN }.KeyCombine();
		}

		#endregion

	}
}
