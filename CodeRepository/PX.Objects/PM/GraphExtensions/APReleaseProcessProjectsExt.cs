using PX.Data;
using PX.Objects.CS;
using PX.Objects.TX;
using PX.Objects.AP;
using PMProjectL = PX.Objects.PM.Lite.PMProject;
using PMTaskL = PX.Objects.PM.Lite.PMTask;

namespace PX.Objects.PM.GraphExtensions
{
	public class APReleaseProcessProjectsExt : PXGraphExtension<APReleaseProcess>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		public delegate PXResultset<APTax> GetDeductibleLinesDelegate(Tax salestax, APTaxTran x);

		/// Overrides of <see cref="APReleaseProcess.GetDeductibleLines(Tax, APTaxTran)"/>
		[PXOverride]
		public PXResultset<APTax> GetDeductibleLines(Tax salestax, APTaxTran x,
			GetDeductibleLinesDelegate base_GetDeductibleLines)
		{
			return PXSelectJoin<APTax,
				InnerJoin<APTran, On<APTax.tranType, Equal<APTran.tranType>,
					And<APTax.refNbr, Equal<APTran.refNbr>,
					And<APTax.lineNbr, Equal<APTran.lineNbr>>>>,
				LeftJoin<PMProjectL, On<APTran.projectID, Equal<PMProjectL.contractID>>,
				LeftJoin<PMTaskL, On<APTran.projectID, Equal<PMTaskL.projectID>,
					And<APTran.taskID, Equal<PMTaskL.taskID>>>>>>,
				Where<APTax.taxID, Equal<Required<APTax.taxID>>,
					And<APTran.tranType, Equal<Required<APTran.tranType>>,
					And<APTran.refNbr, Equal<Required<APTran.refNbr>>>>>,
				OrderBy<Desc<APTax.curyTaxAmt>>>
				.Select(Base, salestax.TaxID, x.TranType, x.RefNbr);
		}

		public delegate void TryToGetProjectAndTaskDelegate(PXResult item, out PMProjectL project, out PMTaskL task);

		/// Overrides <seealso cref="APReleaseProcess.TryToGetProjectAndTask(PXResult, out PMProjectL, out PMTaskL)"/>
		[PXOverride]
		public void TryToGetProjectAndTask(PXResult item, out PMProjectL project, out PMTaskL task,
			TryToGetProjectAndTaskDelegate base_TryToGetProjectAndTask)
		{
			base_TryToGetProjectAndTask(item, out project, out task);

			var aptran = item.GetItem<APTran>();
			if (aptran.ProjectID == null || aptran.ProjectID == ProjectDefaultAttribute.NonProject())
			{
				return;
			}

			project = item.GetItem<PMProjectL>();

			if (aptran.TaskID == null)
			{
				return;
			}

			task = item.GetItem<PMTaskL>(); ;
		}
	}
}
