using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM.GraphExtensions
{
	public class ProjectEntryDistributionExt : PXGraphExtension<ProjectEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();

		/// Overrides <seealso cref="ProjectEntry.ValidateProjectClosure(int?)"/>
		[PXOverride]
		public List<string> ValidateProjectClosure(int? projectID,
			Func<int?, List<string>> base_ValidateProjectClosure)
		{
			var errors = base_ValidateProjectClosure(projectID);

			var unreleasedInventoryTransactions = SelectFrom<INTran>
				.Where<INTran.projectID.IsEqual<P.AsInt>
					.And<INTran.released.IsEqual<False>>>
				.AggregateTo<GroupBy<INTran.docType>, GroupBy<INTran.refNbr>>
				.View.ReadOnly.Select(Base, projectID).FirstTableItems;
			errors.AddRange(unreleasedInventoryTransactions.Select(x =>
				PXMessages.LocalizeFormatNoPrefix(Messages.CannotCloseProjectUnreleasedInventoryTransaction, x.RefNbr)));

			var unprocessedSalesOrders = SelectFrom<SO.SOOrder>
				.Where<SO.SOOrder.projectID.IsEqual<P.AsInt>
					.And<SO.SOOrder.status.IsNotIn<SO.SOOrderStatus.completed, SO.SOOrderStatus.cancelled>>>
				.View.ReadOnly.Select(Base, projectID).FirstTableItems;
			errors.AddRange(unprocessedSalesOrders.Select(x =>
				PXMessages.LocalizeFormatNoPrefix(Messages.CannotCloseProjectUnprocessedSalesOrder, x.OrderNbr)));

			var unprocessedPurchaseOrders = SelectFrom<POOrder>
				.LeftJoin<POLine>.On<POLine.FK.Order>
				.Where<POOrder.status.IsNotIn<POOrderStatus.closed, POOrderStatus.completed, POOrderStatus.cancelled>
					.And<POOrder.projectID.IsEqual<P.AsInt>
						.Or<POLine.projectID.IsEqual<P.AsInt>>>>
				.AggregateTo<GroupBy<POOrder.orderNbr>, GroupBy<POOrder.orderType>>
				.View.ReadOnly.Select(Base, projectID, projectID).FirstTableItems;
			errors.AddRange(unprocessedPurchaseOrders.Select(x =>
			{
				var messsage = x.OrderType == POOrderType.RegularSubcontract
					? Messages.CannotCloseProjectUnprocessedSubcontract
					: Messages.CannotCloseProjectUnprocessedPurchaseOrder;
				return PXMessages.LocalizeFormatNoPrefix(messsage, x.OrderNbr);
			}));

			return errors;
		}
	}
}
