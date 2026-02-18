using PX.Data.WorkflowAPI;

namespace PX.Objects.IN
{
	public class INTransferEntry_Workflow : INRegisterEntryBase_Workflow<INTransferEntry, INDocType.transfer>
	{
		public sealed override void Configure(PXScreenConfiguration config) =>
			ConfigureCommon(config.GetScreenConfigurationContext<INTransferEntry, INRegister>());
	}
}
