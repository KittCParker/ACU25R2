using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.Extensions.PayLink;
using PX.Objects.SO;
using System;

namespace PX.Objects.CC.GraphExtensions
{
	public class SOCreateShipmentPayLink : PXGraphExtension<SOCreateShipment>
	{
		public const string CreateLinkAction = "SO301000$" + nameof(PayLinkDocumentGraph<SOOrderEntry, SOOrder>.createLink);

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.acumaticaPayments>();
		}

		/// Overrides <seealso cref="SOCreateShipment.GetSelectCommand(SOOrderFilter)"/>
		[PXOverride]
		public PXSelectBase<SOOrder> GetSelectCommand(SOOrderFilter filter,
			Func<SOOrderFilter, PXSelectBase<SOOrder>> base_GetSelectCommand)
		{
			if (filter.Action == CreateLinkAction)
			{
				return BuildCommandCreateLink();
			}
			return base_GetSelectCommand(filter);
		}

		protected virtual PXSelectBase<SOOrder> BuildCommandCreateLink()
		{
			return new SelectFrom<SOOrder>
				.InnerJoin<SOOrderType>.On<SOOrder.FK.OrderType>
				.LeftJoin<Carrier>.On<SOOrder.FK.Carrier>
				.LeftJoin<Customer>.On<SOOrder.FK.Customer>.SingleTableOnly
				.LeftJoin<CustomerClass>.On<Customer.FK.CustomerClass>
				.LeftJoin<CCPayLink>.On<CCPayLink.payLinkID.IsEqual<SOOrderPayLink.payLinkID>>
				.Where<SOOrderType.canHavePayments.IsEqual<True>
				.And<SOOrderPayLink.processingCenterID.IsNotNull>
				.And<SOOrder.cancelled.IsEqual<False>>
				.And<SOOrder.completed.IsEqual<False>>
				.And<SOOrder.isExpired.IsEqual<False>>
				.And<SOOrder.curyUnpaidBalance.IsGreater<decimal0>>
				.And<Where<SOOrder.behavior.IsNotIn<SOBehavior.iN, SOBehavior.mO>.Or<SOOrder.billedCntr.IsEqual<Zero>>>>
				.And<Where<SOOrder.approved.IsEqual<True>.Or<SOOrder.hold.IsEqual<True>>>>
				.And<Where<SOOrderPayLink.payLinkID.IsNull.Or<CCPayLink.linkStatus.IsIn<PayLinkStatus.none, PayLinkStatus.closed>>>>>
				.View(Base);
		}
	}
}
