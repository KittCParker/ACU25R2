using PX.Data.WorkflowAPI;
using PX.Objects.AR;
using static PX.Objects.PM.ProjectActivities;

namespace PX.Objects.PM.Project.Overview
{
	public static class SidePanel
	{
		public static void Configure(WorkflowContext<ProjectOverview, PMProject> context)
		{
			context.AddScreenConfigurationFor(screen =>
				screen
					.WithActions(actions =>
					{
						actions.AddNew("ProjectCustomers",
							config => config.IsSidePanelScreen(
								sidePanelAction =>
									sidePanelAction.NavigateToScreen<CustomerMaint>()
										.WithIcon("work")
										.WithAssignments(containerFiller =>
										{
											containerFiller.Add<Customer.acctCD>(c => c.SetFromField<PMProject.customerID>());
										}
										))
							.DisplayName("Customers"));

						actions.AddNew("ShowProjects", a => a
								.DisplayName("Project Contacts")
								.IsSidePanelScreen(sp => sp
									.NavigateToScreen("PM3011SP")
									.WithIcon("person")
									.WithAssignments(ass =>
									{
										ass.Add("PMProjectContact_projectID", e => e.SetFromField<PMProject.contractCD>());
									})));

						actions.AddNew("Activities",
							config => config.IsSidePanelScreen(
								sidePanelAction =>
									sidePanelAction.NavigateToScreen<ProjectActivities>()
										.WithIcon("update")
										.WithAssignments(containerFiller =>
										{
											containerFiller.Add<ActivitiesFilter.projectID>(c => c.SetFromField<PMProject.contractID>());
										}
										))
							.DisplayName("Activities"));
					}));
		}
	}
}
