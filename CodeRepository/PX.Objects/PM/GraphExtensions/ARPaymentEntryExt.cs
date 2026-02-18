using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CS;
using System.Linq;

namespace PX.Objects.PM.GraphExtensions
{
	public class ARPaymentEntryExt : PXGraphExtension<ARPaymentEntry>
	{
		public static bool IsActive() =>
			PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// Overrides <seealso cref="ARPaymentEntry.CheckDocumentBeforeVoiding(PXGraph, ARPayment)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void CheckDocumentBeforeVoiding(PXGraph graph, ARPayment payment)
		{
			var closedProjectApplication = SelectFrom<ARAdjust>
				.InnerJoin<ARPayment>.On<ARAdjust.adjgDocType.IsEqual<ARPayment.docType>
					.And<ARAdjust.adjgRefNbr.IsEqual<ARPayment.refNbr>>>
				.InnerJoin<ARTran>.On<ARAdjust.adjdRefNbr.IsEqual<ARTran.refNbr>
					.And<ARAdjust.adjdDocType.IsEqual<ARTran.tranType>>>
				.InnerJoin<PMProject>.On<ARTran.projectID.IsEqual<PMProject.contractID>>
				.Where<ARPayment.docType.IsEqual<P.AsString>
					.And<ARPayment.refNbr.IsEqual<P.AsString>>
					.And<ARAdjust.released.IsEqual<True>
						.And<ARAdjust.voided.IsEqual<False>>>
					.And<PMProject.status.IsEqual<ProjectStatus.closed>>>
				.View.ReadOnly
				.SelectWindowed(graph, 0, 1, payment?.DocType, payment?.RefNbr)
				.FirstOrDefault();

			if (closedProjectApplication != null)
			{
				var projectCD = closedProjectApplication.GetItem<PMProject>().ContractCD.Trim();
				throw new PXException(PXMessages.LocalizeFormat(Messages.ClosedProject, projectCD));
			}
		}

		/// Overrides <seealso cref="ARPaymentEntry.CheckDocumentBeforeReversing(PXGraph, ARAdjust)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void CheckDocumentBeforeReversing(PXGraph graph, ARAdjust application)
		{
			var closedProjectApplication = SelectFrom<ARTran>
				.InnerJoin<PMProject>.On<ARTran.projectID.IsEqual<PMProject.contractID>>
				.Where<ARTran.refNbr.IsEqual<P.AsString>
					.And<ARTran.tranType.IsEqual<P.AsString>>
					.And<ARTran.released.IsEqual<True>>
					.And<PMProject.status.IsEqual<ProjectStatus.closed>>>
				.View.ReadOnly
				.SelectWindowed(graph, 0, 1, application?.AdjdRefNbr, application?.AdjdDocType)
				.FirstOrDefault();

			if (closedProjectApplication != null)
			{
				var projectCD = closedProjectApplication.GetItem<PMProject>().ContractCD.Trim();
				throw new PXException(PXMessages.LocalizeFormat(Messages.ClosedProject, projectCD));
			}
		}
	}
}
