using PX.Data;
using PX.Objects.AP;
using PX.Objects.AP.InvoiceRecognition;
using PX.Objects.AP.InvoiceRecognition.DAC;
using PX.Objects.CS;
using PX.Objects.PO;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public class APInvoiceRecognitionEntryExt : PXGraphExtension<APInvoiceRecognitionEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectRelatedDocumentsRecognition>();

		public delegate HashSet<string> GetAlwaysDefaultDetailFieldsDelegate();
		/// Overrides <seealso cref="APInvoiceRecognitionEntry.GetAlwaysDefaultDetailFields"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public HashSet<string> GetAlwaysDefaultDetailFields() => new()
		{
			nameof(APTran.ProjectID),
			nameof(APTran.TaskID),
			nameof(APTran.CostCodeID),
		};

		public delegate void EnsureTransactionsDelegate();
		/// Overrides <seealso cref="APInvoiceRecognitionEntry.EnsureTransactions"/>
		[PXOverride]
		public void EnsureTransactions(
			EnsureTransactionsDelegate base_EnsureTransactions) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			var cache = Base.Transactions.Cache;

			var detailsNotEmpty = cache.Cached.Cast<object>().Any();
			if (detailsNotEmpty)
			{
				foreach (APRecognizedTran tran in cache.Cached)
				{
					ValidateDetailLine(tran);
				}
			}

			base_EnsureTransactions();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project", Visibility = PXUIVisibility.Visible)]
		[PXSelector(typeof(PMProject.contractID), SubstituteKey = typeof(PMProject.contractCD))]
		protected virtual void _(Events.CacheAttached<POReceiptLineS.projectID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project Task", Visibility = PXUIVisibility.Visible)]
		[PXSelector(typeof(PMTask.taskID), SubstituteKey = typeof(PMTask.taskCD))]
		protected virtual void _(Events.CacheAttached<POReceiptLineS.taskID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Cost Code", FieldClass = CostCodeAttribute.COSTCODE)]
		[PXDimensionSelector(CostCodeAttribute.COSTCODE, typeof(Search<PMCostCode.costCodeID>), typeof(PMCostCode.costCodeCD))]
		protected virtual void _(Events.CacheAttached<POReceiptLineS.costCodeID> e) { }

		protected virtual void _(Events.RowSelected<APRecognizedTran> e)
		{
			if (e.Row == null) return;

			var isPONbrEmpty = e.Row.PONbr == null;
			PXUIFieldAttribute.SetEnabled<APTran.projectID>(e.Cache, e.Row, isPONbrEmpty);
			PXUIFieldAttribute.SetEnabled<APTran.taskID>(e.Cache, e.Row, isPONbrEmpty);
			PXUIFieldAttribute.SetEnabled<APTran.costCodeID>(e.Cache, e.Row, isPONbrEmpty);
		}

		protected virtual void ValidateDetailLine(APTran tran)
		{
			var cache = Base.Transactions.Cache;

			if (tran.ProjectID == null)
			{
				var ex = new PXSetPropertyException<APTran.projectID>(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<APTran.projectID>(cache));
				cache.RaiseExceptionHandling<APTran.projectID>(tran, tran.TaskID, ex);
				throw ex;
			}

			var isNonProject = ProjectDefaultAttribute.IsNonProject(tran.ProjectID);
			if (!isNonProject && tran.TaskID == null)
			{
				var ex = new PXSetPropertyException<APTran.taskID>(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<APTran.taskID>(cache));
				cache.RaiseExceptionHandling<APTran.taskID>(tran, tran.TaskID, ex);
				throw ex;
			}

			var isCostCodesEnabled = PXAccess.FeatureInstalled<FeaturesSet.costCodes>();
			if (!isNonProject && isCostCodesEnabled && tran.CostCodeID == null)
			{
				var ex = new PXSetPropertyException<APTran.costCodeID>(ErrorMessages.FieldIsEmpty, PXUIFieldAttribute.GetDisplayName<APTran.costCodeID>(cache));
				cache.RaiseExceptionHandling<APTran.costCodeID>(tran, tran.CostCodeID, ex);
				throw ex;
			}
		}
	}
}
