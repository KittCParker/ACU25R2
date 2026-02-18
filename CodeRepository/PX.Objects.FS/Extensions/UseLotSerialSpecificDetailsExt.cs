using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.FS
{
	public class UseLotSerialSpecificDetailsExt : PXGraphExtension<INLotSerClassMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		protected virtual void _(Events.FieldVerifying<INLotSerClass, INLotSerClass.useLotSerSpecificDetails> e)
		{
			if (e.NewValue == e.OldValue
				|| e.Row == null
				|| e.Cache.GetStatus(e.Row) == PXEntryStatus.Inserted)
			{
				return;
			}

			ISet<string> openServiceOrders = GetOpenServiceOrdersNbrs(e.Row.LotSerClassID);
			if (openServiceOrders.Any())
			{
				PXTrace.WriteError(
					TX.Error.LotSerClassSpecifyPriceChangeErrorDetails,
					string.Join(", ", openServiceOrders));

				throw new PXSetPropertyException<INLotSerClass.useLotSerSpecificDetails>(
					TX.Error.LotSerClassSpecifyPriceChangeError);
			}
		}

		private ISet<string> GetOpenServiceOrdersNbrs(string lotSerClassID) =>
			SelectFrom<FSServiceOrder>
			.InnerJoin<INItemPlan>.On<INItemPlan.refNoteID.IsEqual<FSServiceOrder.noteID>
				.And<INItemPlan.refEntityType.IsEqual<Common.Constants.DACName<FSServiceOrder>>>
				.And<FSServiceOrder.canceled.IsNotEqual<True>>
				.And<FSServiceOrder.closed.IsNotEqual<True>>>
			.InnerJoin<InventoryItem>.On<INItemPlan.FK.InventoryItem>
			.Where<InventoryItem.lotSerClassID.IsEqual<@P.AsString>>
			.OrderBy<FSServiceOrder.createdDateTime.Desc, FSServiceOrder.refNbr.Asc>
			.View
			.SelectWindowed(Base, 0, 20, lotSerClassID)
			.Select(r => r.Record.RefNbr)
			.ToHashSet();
	}
}
