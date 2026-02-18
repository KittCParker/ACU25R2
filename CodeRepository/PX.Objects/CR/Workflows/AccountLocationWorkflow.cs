using PX.Data;
using PX.Data.WorkflowAPI;

namespace PX.Objects.CR.Workflows
{
	public class AccountLocationWorkflow : PXGraphExtension<AccountLocationMaint>
	{
		public static bool IsActive() => false;
		
		public sealed override void Configure(PXScreenConfiguration configuration) =>
			Configure(configuration.GetScreenConfigurationContext<LocationMaint, Location>());

		protected static void Configure(WorkflowContext<LocationMaint, Location> context)
		{
			LocationWorkflow.Configure(context);

			var otherCategory = context.Categories.Get(LocationWorkflow.ActionCategoryNames.CustomOther);

			context
				.UpdateScreenConfigurationFor(screen =>
				{
					return screen
					.WithActions(actions =>
					{
							actions.Add(g => (g as AccountLocationMaint).ViewCustomerLocation, a => a.InFolder(otherCategory));
							actions.Add(g => (g as AccountLocationMaint).ViewVendorLocation, a => a.InFolder(otherCategory));
						});
				});
		}
	}

}
