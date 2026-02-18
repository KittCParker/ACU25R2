using PX.Data.WorkflowAPI;

namespace PX.Objects.IN
{
	using State = INDocStatus;

	public class INReceiptEntry_Workflow : INRegisterEntryBase_Workflow<INReceiptEntry, INDocType.receipt>
	{
		public sealed override void Configure(PXScreenConfiguration configuration) =>
			Configure(configuration.GetScreenConfigurationContext<INReceiptEntry, INRegister>());
		protected static void Configure(WorkflowContext<INReceiptEntry, INRegister> context)
		{
			ConfigureCommon(context);
			context.UpdateScreenConfigurationFor(screen =>
				screen
				.WithActions(actions =>
					actions.Add(g => g.iNItemLabels, a => a.WithCategory(PredefinedCategory.Reports)))
				.UpdateDefaultFlow(flow =>
					flow.WithFlowStates(flowStates =>
						flowStates.Update<State.released>(flowState =>
							flowState.WithActions(actions =>
								actions.Add(g => g.iNItemLabels))))));
		}
	}
}
