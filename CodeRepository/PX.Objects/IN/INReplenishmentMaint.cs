using PX.Data;
using PX.Objects.PO;

namespace PX.Objects.IN
{
	[PXHidden]
	public class INReplenishmentMaint : PXGraph<INReplenishmentMaint,INReplenishmentOrder>
	{
		public PXSelect<INReplenishmentOrder> Document;
		public PXSelect<POLine> planRelease;
		public PXSetup<INSetup> setup;

		public class POLinePlan : PO.GraphExtensions.POOrderEntryExt.POLinePlan<INReplenishmentMaint>
		{
			protected virtual void _(Events.RowInserted<INReplenishmentOrder> e)
			{
				PXNoteAttribute.GetNoteID<INReplenishmentOrder.noteID>(e.Cache, e.Row);
			}

			public override void _(Events.RowPersisting<INItemPlan> e)
			{
				if (e.Operation.Command() != PXDBOperation.Delete)
				{
					e.Row.RefNoteID = PXNoteAttribute.GetNoteID<INReplenishmentOrder.noteID>(Base.Document.Cache, Base.Document.Current);
					e.Row.RefEntityType = typeof(INReplenishmentOrder).FullName;
				}
				base._(e);
			}
		}
	}
}
