using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.PO;
using System;

namespace PX.Objects.PM
{
	public class POOrderEntryDatasourceExt : ProjectAPHistoryBase<POOrderEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectDataCollection>();
		}

		bool commitmentSyncRequired;

		protected virtual void _(Events.RowPersisting<POOrder> e, PXRowPersisting baseMethod)
		{
			var oldRow = e.Cache.GetOriginal(e.Row) as POOrder;

			if (!commitmentSyncRequired)
			{
				commitmentSyncRequired = IsCommitmentSyncRequired(e.Cache, e.Row, oldRow);
			}

			baseMethod(e.Cache, e.Args);
		}
				
		[PXOverride]
		public void PerformPersist(PXGraph.IPersistPerformer persister, Action<PXGraph.IPersistPerformer> base_PerformPersist)
		{
			if (Base.Caches[typeof(POOrder)].Deleted.Any_())
			{
				foreach (POOrder order in Base.Caches[typeof(POOrder)].Deleted)
				{
					ProcessPOOrderDelete(order.NoteID);
				}
			}

			base_PerformPersist(persister);

			if (commitmentSyncRequired)
			{
				POOrder row = Base.CurrentDocument.Current;

				if (false.Equals(row.Hold) && false.Equals(row.Cancelled) && true.Equals(row.Approved))
					ProcessPOOrder(row);
				else
					ProcessPOOrderHold(row);

				persister.Insert(ProjectAPHistory.Cache);
				commitmentSyncRequired = false;
			}
		}

		protected virtual bool IsCommitmentSyncRequired(PXCache sender, POOrder row, POOrder oldRow)
		{
			if (oldRow == null)
				return true;

			return row.Hold != oldRow.Hold || row.Cancelled != oldRow.Cancelled || row.Approved != oldRow.Approved;
		}

	}
}
