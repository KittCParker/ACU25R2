using PX.Data.WorkflowAPI;

namespace PX.Objects.IN
{
	public class INIssueEntry_Workflow : INRegisterEntryBase_Workflow<INIssueEntry, INDocType.issue>
	{
		public sealed override void Configure(PXScreenConfiguration config) =>
			ConfigureCommon(config.GetScreenConfigurationContext<INIssueEntry, INRegister>());
	}
}
