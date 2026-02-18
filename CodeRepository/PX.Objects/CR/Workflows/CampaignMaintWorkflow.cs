using PX.Data;
using PX.Data.WorkflowAPI;

namespace PX.Objects.CR.Workflows
{
	public class CampaignMaintWorkflow : PXGraphExtension<CampaignMaint>
	{
		public static bool IsActive() => false;

		public static class States
		{
			public const string Canceled = "A";
			public const string Completed = "O";
			public const string Planning = "P";
			public const string Execution = "X";
		}

		public static class StateNames
		{
			public const string Canceled = "Canceled";
			public const string Completed = "Completed";
			public const string Planning = "Planning";
			public const string Execution = "Execution";
		}

		public sealed override void Configure(PXScreenConfiguration configuration) =>
			Configure(configuration.GetScreenConfigurationContext<CampaignMaint, CRCampaign>());

		protected static void Configure(WorkflowContext<CampaignMaint, CRCampaign> context)
		{
			context.AddScreenConfigurationFor(screen =>
			{
				return screen.WithFieldStates(fields =>
					fields.Add<CRCampaign.status>(field => field
						.SetComboValues(
							(States.Canceled, StateNames.Canceled),
							(States.Completed, StateNames.Completed),
							(States.Planning, StateNames.Planning),
							(States.Execution, StateNames.Execution))
						.WithDefaultValue(States.Planning)));
			});
		}
	}
}
