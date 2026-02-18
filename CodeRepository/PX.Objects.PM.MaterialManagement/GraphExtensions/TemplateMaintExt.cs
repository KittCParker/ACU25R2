using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.PM.MaterialManagement
{
	public class TemplateMaintExt : PXGraphExtension<TemplateMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.materialManagement>();
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			var isFreeStockEnabled = e.Row.AccountingMode != ProjectAccountingModes.Linked || e.Row.AllowIssueFromFreeStock == true;
			PXUIFieldAttribute.SetEnabled<PMProject.allowIssueFromFreeStock>(e.Cache, null, isFreeStockEnabled);
		}

		protected virtual void _(Events.RowPersisting<PMProject> e)
		{
			if (e.Row == null) return;

			if (e.Row.AccountingMode == ProjectAccountingModes.Linked && e.Row.AllowIssueFromFreeStock == true)
			{
				var ex = new PXSetPropertyException(e.Row, PM.Messages.AllowIssueFromFreeStockCannotBeSelectedTemplate);
				e.Cache.RaiseExceptionHandling<PMProject.allowIssueFromFreeStock>(e.Row, e.Row.AllowIssueFromFreeStock, ex);
			}
		}
	}
}
