using PX.Data;
using PX.Objects.CS;
using PX.Objects.PO;
using PX.Objects.SO.Models;
using PMProjectL = PX.Objects.PM.Lite.PMProject;
using PMTaskL = PX.Objects.PM.Lite.PMTask;

namespace PX.Objects.PM.GraphExtensions
{
	public class POReceiptEntryProjectsExt : PXGraphExtension<POReceiptEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		public delegate BqlCommand GetDropshipReceiptsSelectCommandDelegate(PostReceiptArgs args);

		/// Overrides <seealso cref="POReceiptEntry.GetDropshipReceiptsSelectCommand(PostReceiptArgs)"/>
		[PXOverride]
		public BqlCommand GetDropshipReceiptsSelectCommand(PostReceiptArgs args,
			GetDropshipReceiptsSelectCommandDelegate base_GetDropshipReceiptsSelectCommand) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			var bqlCommand = base_GetDropshipReceiptsSelectCommand(args);

			bqlCommand = BqlCommand.AppendJoin<
					LeftJoin<PMProjectL,
						On<PMProjectL.contractID, Equal<POReceiptLine.projectID>>,
					LeftJoin<PMTaskL,
						On<PMTaskL.projectID, Equal<POReceiptLine.projectID>,
						And<PMTaskL.taskID, Equal<POReceiptLine.taskID>>>>>>(bqlCommand);

			return bqlCommand;
		}

		public delegate void TryToGetProjectAndTaskDelegate(PXResult<POReceiptLine> res, POReceiptLine line, out PMProjectL project, out PMTaskL task);

		/// Overrides <seealso cref="POReceiptEntry.TryToGetProjectAndTask(PXResult{POReceiptLine}, POReceiptLine, out PMProjectL, out PMTaskL)"/>
		[PXOverride]
		public void TryToGetProjectAndTask(PXResult<POReceiptLine> res, POReceiptLine line, out PMProjectL project, out PMTaskL task,
			TryToGetProjectAndTaskDelegate base_TryToGetProjectAndTask)
		{
			project = null;
			task = null;

			base_TryToGetProjectAndTask(res, line, out project, out task);

			if (line.ProjectID != null && line.ProjectID != ProjectDefaultAttribute.NonProject())
			{
				project = res.GetItem<PMProjectL>();

				if (line.TaskID != null)
				{
					task = res.GetItem<PMTaskL>();
				}
			}
		}
	}
}
