using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.InventoryRelease;
using PMProjectL = PX.Objects.PM.Lite.PMProject;
using PMTaskL = PX.Objects.PM.Lite.PMTask;

namespace PX.Objects.PM.GraphExtensions
{
	public class INReleaseProcessProjectsExt : PXGraphExtension<INReleaseProcess>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		public delegate PXSelectBase<INTran> GetMainSelectDelegate(INRegister doc);

		/// Overrides <seealso cref="INReleaseProcess.GetMainSelect(INRegister)"/>
		[PXOverride]
		public PXSelectBase<INTran> GetMainSelect(INRegister doc,
			GetMainSelectDelegate base_GetMainSelect) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			var mainSelect = base_GetMainSelect(doc);

			mainSelect.Join<LeftJoin<PMProjectL, On<INTran.FK.ProjectL>,
				LeftJoin<PMTaskL, On<INTran.FK.TaskL>>>>();

			return mainSelect;
		}

		public delegate void TryToGetProjectAndTaskDelegate(PXResult item, out PMProjectL project, out PMTaskL task);

		/// Overrides <seealso cref="INReleaseProcess.TryToGetProjectAndTask(PXResult, out PMProjectL, out PMTaskL)"/>
		[PXOverride]
		public void TryToGetProjectAndTask(PXResult item, out PMProjectL project, out PMTaskL task,
			TryToGetProjectAndTaskDelegate base_TryToGetProjectAndTask)
		{
			base_TryToGetProjectAndTask(item, out project, out task);

			var intran = item.GetItem<INTran>();
			if (intran.ProjectID == null || intran.ProjectID == ProjectDefaultAttribute.NonProject())
			{
				return;
			}

			project = item.GetItem<PMProjectL>();

			if (intran.TaskID == null)
			{
				return;
			}

			task = item.GetItem<PMTaskL>(); ;
		}
	}
}
