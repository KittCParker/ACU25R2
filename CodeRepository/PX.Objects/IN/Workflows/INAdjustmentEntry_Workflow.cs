using PX.Data.WorkflowAPI;

namespace PX.Objects.IN
{
	public class INAdjustmentEntry_Workflow : INRegisterEntryBase_Workflow<INAdjustmentEntry, INDocType.adjustment>
	{
		public sealed override void Configure(PXScreenConfiguration config) =>
			ConfigureCommon(config.GetScreenConfigurationContext<INAdjustmentEntry, INRegister>());
	}
}
