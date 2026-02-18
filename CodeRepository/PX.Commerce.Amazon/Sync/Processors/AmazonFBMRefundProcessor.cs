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
	/// Represents a restrictor for Amazon FBM refund synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class AmazonFBMRefundRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict<MappedSellerRefund>(mapped, delegate (MappedSellerRefund obj)
			{
				if (obj.Extern?.OrderReturnList == null)
				{
					return new FilterResult(FilterStatus.Filtered, PXMessages.Localize(AmazonMessages.SkipSyncForRecordCannotFindInReport));
				}

				if (obj.Extern?.FinancialEventList?.Any() != true)
				{
					return new FilterResult(FilterStatus.Filtered,
							PXMessages.Localize(AmazonMessages.SkipSyncForRecordCannotFindInFinancialEvent));
				}

				if (processor is AmazonFBMRefundProcessor amazonRefundsProcessor)
				{
					BCSyncStatus orderStatus = amazonRefundsProcessor.GetOriginalOrderStatus(obj.ExternID);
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
	/// Processes FBM refund in the Amazon connector.
	///</summary>
	[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.SellerFulfilledOrderRefunds, BCCaptions.SellerFulfilledRefund, 243,
	  IsInternal = false,
	  Direction = SyncDirection.Import,
	  PrimaryDirection = SyncDirection.Import,
	  PrimarySystem = PrimarySystem.Extern,
	  PrimaryGraph = typeof(PX.Objects.SO.SOOrderEntry),
	  ExternTypes = new Type[] { },
	  LocalTypes = new Type[] { },
	  AcumaticaPrimaryType = typeof(PX.Objects.SO.SOOrder),
	  URL = "orders-v3/order/{0}",
	  Requires = new string[] { BCEntitiesAttribute.Order },
	  RequiresOneOf = new string[] { }
	)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderLine, EntityName = BCCaptions.OrderLine, AcumaticaType = typeof(PX.Objects.SO.SOLine))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderAddress, EntityName = BCCaptions.OrderAddress, AcumaticaType = typeof(PX.Objects.SO.SOOrder))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.CustomerRefundOrder, EntityName = BCCaptions.CustomerRefundOrder, AcumaticaType = typeof(PX.Objects.SO.SOOrder))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.Payment, EntityName = BCCaptions.Payment, AcumaticaType = typeof(PX.Objects.AR.ARPayment))]
	public class AmazonFBMRefundProcessor : AmazonRefundBaseProcessor<AmazonRefundBucketBase<MappedSellerRefund, SellerOrderReturnData>, MappedSellerRefund, SellerOrderReturnData>, IProcessor
	{
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
		}

		#region Import

		/// <inheritdoc/>
		protected override async Task<IEnumerable<IGrouping<string, SellerOrderReturnData>>> GetApprovedReturnDataFromReport(CreateReportSpecification reportFilter, CancellationToken cancellationToken = default)
		{
			reportFilter.reportType = ReportTypes.ReturnsDataByReturnDate;
			var reportResult = (await _reportRunner.GetRecordsFromReport(reportFilter, AmazonConstants.MaxReturnReportDays, false,cancellationToken));

			return	reportResult?.Where(x => string.Equals(x.Status, ReturnStatus.Approved, StringComparison.OrdinalIgnoreCase)).GroupBy(returnData => returnData.OrderId);
		}

		/// <summary>
		/// For the FBM return data, we will use the AmazonRmaId as the identified key to split return data
		/// All items with the same AmazonRmaId will go to the same return order
		/// </summary>
		protected override List<(SalesOrder, List<SellerOrderReturnData>, List<ShipmentEvent>)> SplitRefundData(AmazonRefundBucketBase<MappedSellerRefund, SellerOrderReturnData> bucket, List<SalesOrder> presentCROrders)
		{
			var data = bucket.Refunds.Extern;
			List<(SalesOrder, List<SellerOrderReturnData>, List<ShipmentEvent>)> refundOrderList = new();
			var refundEventList = data.FinancialEventList.SelectMany(x => x.RefundEventList).ToList();

			//FBM return is split by the AmazonRmaId
			foreach (var aRmaReturn in data.OrderReturnList.GroupBy(x => x.AmazonRmaId))
			{
				List<SellerOrderReturnData> sellerOrderReturnData = aRmaReturn.ToList();
				SalesOrder existedCROrder = null;

				if (presentCROrders.Any() == true)
				{
					string externalRef = new[] { bucket.Refunds.ExternID, aRmaReturn.Key }.KeyCombine();
					existedCROrder = presentCROrders.FirstOrDefault(cr => cr.ExternalRef?.Value == externalRef);
				}

				refundOrderList.Add((existedCROrder, sellerOrderReturnData, refundEventList));
			}

			return refundOrderList;
		}

		/// <inheritdoc/>
		protected override string GetWarehouseFromStore()
		{
			return null;
		}

		/// <inheritdoc/>
		protected override string GetWarehouseLocationFromStore()
		{
			return null;
		}

		/// <inheritdoc/>
		protected override string GetExternalRefundOrderRef(List<SellerOrderReturnData> refundReportDataList, List<ShipmentEvent> refundFinancialEvents)
		{
			return refundReportDataList.First().With(refundReport => new[] { refundReport.OrderId, refundReport.AmazonRmaId }.KeyCombine());
		}

		/// <inheritdoc/>
		protected override string GetMappedOrderDescription(List<SellerOrderReturnData> refundReportDataList)
		{
			return PXMessages.LocalizeFormat(AmazonMessages.FBMReturnDescription,
				refundReportDataList.First().AmazonRmaId, refundReportDataList.First().OrderId, GetBinding().BindingName);
		}

		/// <inheritdoc/>
		protected override string GetRefundPaymentDescription(string orderId, string returnId, string storeName)
		{
			return PXMessages.LocalizeFormat(AmazonMessages.FBMRefundPaymentDescription, returnId, storeName);
		}

		/// <inheritdoc/>
		protected override string GetMappedOrderNote(List<SellerOrderReturnData> refundReportDataList)
		{
			StringBuilder note = new();
			foreach (var reportData in refundReportDataList)
			{
				note.AppendLine($"{reportData.SKU} | {reportData.ReturnType} | {reportData.ReturnReason}");
			}

			return note.ToString();
		}

		/// <inheritdoc/>
		protected override string GetExternalReturnItemRef(SellerOrderReturnData orderReturnData)
		{
			return new object[] { orderReturnData.AmazonRmaId, orderReturnData?.ASIN }.KeyCombine();
		}

		#endregion
	}
}
