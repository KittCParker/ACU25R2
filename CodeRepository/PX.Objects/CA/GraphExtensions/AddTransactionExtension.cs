using System.Collections;
using PX.Data;

namespace PX.Objects.CA
{
	public abstract class AddTransactionExtensionBase<Graph, PrimaryEntity> : PXGraphExtension<Graph>
		where Graph : PXGraph
		where PrimaryEntity : class, IBqlTable, new()
	{
		public PXFilter<AddTrxFilter> AddFilter;

		#region Button ReleaseTransaction
		public PXAction<PrimaryEntity> ReleaseTransaction;
		[PXUIField(DisplayName = "Release", MapEnableRights = PXCacheRights.Insert, MapViewRights = PXCacheRights.Insert)]
		[PXButton]
		public virtual IEnumerable releaseTransaction(PXAdapter adapter)
		{
			return adapter.Get();
		}
		#endregion

		#region AddTrxFilter Events
		public virtual void AddTrxFilter_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			AddTrxFilter row = (AddTrxFilter)e.Row;
			if (row == null) return;

			ReleaseTransaction.SetEnabled(row.Hold != true && row.ExcludeFromApproval == true);
		}

		public virtual void AddTrxFilter_RowUpdated(PXCache cache, PXRowUpdatedEventArgs e)
		{
			AddTrxFilter row = e.Row as AddTrxFilter;
			AddTrxFilter oldRow = e.OldRow as AddTrxFilter;
			if (row.OrigModule == GL.BatchModule.CA && oldRow.Hold == true && row.Hold != true)
			{
				var copy = (AddTrxFilter)cache.CreateCopy(row);
				copy.ExcludeFromApproval = !IsApprovalRequired();
				cache.Update(copy);
			}
		}
		#endregion

		protected virtual bool IsApprovalRequired() => AddTrxFilterApprovalsHelper.IsApprovalRequired(Base);
	}
}
