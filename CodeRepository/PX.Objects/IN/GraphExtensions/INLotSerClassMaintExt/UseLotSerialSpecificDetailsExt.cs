using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.SO;

namespace PX.Objects.IN.GraphExtensions.INLotSerClassMaintExt
{
	public class UseLotSerialSpecificDetailsExt : PXGraphExtension<INLotSerClassMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		protected virtual void _(Events.FieldVerifying<INLotSerClass, INLotSerClass.useLotSerSpecificDetails> e)
		{
			if (e.Cache.GetStatus(e.Row) == PXEntryStatus.Inserted)
			{
				return;
			}

			INLotSerClass row = e.Row;
			if (row != null && e.NewValue != e.OldValue)
			{
				var orders = SelectFrom<SOOrder>.
					InnerJoin<INItemPlan>.On<INItemPlan.refNoteID.IsEqual<SOOrder.noteID>.
						And<INItemPlan.refEntityType.IsEqual<Common.Constants.DACName<SOOrder>>>.
						And<SOOrder.cancelled.IsNotEqual<True>>.
						And<SOOrder.completed.IsNotEqual<True>>>.
					InnerJoin<InventoryItem>.On<INItemPlan.FK.InventoryItem>.
					Where<InventoryItem.lotSerClassID.IsEqual<@P.AsString>>.
					OrderBy<SOOrder.createdDateTime.Desc, SOOrder.orderNbr.Asc>.View.SelectWindowed(Base, 0, 20, row.LotSerClassID);

				if (orders.Any())
				{
					PXTrace.WriteError(Messages.LotSerClassSpecifyPriceChangeErrorDetails, string.Join(", ", orders.Select(o => o.Record.OrderNbr).ToHashSet()));

					throw new PXSetPropertyException<INLotSerClass.useLotSerSpecificDetails>(Messages.LotSerClassSpecifyPriceChangeError);
				}
			}
		}
	}
}
