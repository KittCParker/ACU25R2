using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.AR;
using PX.Objects.Common;

namespace PX.Objects.SO
{
	public class SOInvoiceEntry_ApprovalWorkflow : InvoiceEntry_ApprovalWorkflow<
		SOInvoiceEntry,
		SOInvoiceEntry_Workflow,
		SOInvoiceEntry_ApprovalWorkflow.SOConditions>
	{
		public class SOConditions : Conditions
		{
			public override BoundedTo<SOInvoiceEntry, ARInvoice>.Condition IsApprovalDisabled => GetOrCreate(b => b.FromBql<
				Not<SOSetupInvoiceApproval.EPSettings.IsDocumentApprovable<ARInvoice.docType, ARInvoice.status>>
			>());

			public override BoundedTo<SOInvoiceEntry, ARInvoice>.Condition NonEditable => GetOrCreate(b => b.FromBql<
				SOSetupInvoiceApproval.EPSettings.IsDocumentLockedByApproval<ARInvoice.docType, ARInvoice.status>
			>());
		}

		[PXWorkflowDependsOnType(typeof(SOSetupInvoiceApproval))]
		public sealed override void Configure(PXScreenConfiguration config) =>
			ConfigureBase(config, ctx => CommonActionCategories.Get(ctx).Approval);
	}
}
