using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.CS;
using PX.Objects.PJ.DrawingLogs.PJ.DAC;
using PX.Objects.PJ.DrawingLogs.PJ.Graphs;
using PX.Objects.PM;

namespace PX.Objects.PJ.Common.GraphExtensions
{
	public class ProjectEntrySidePanelsExtension : PXGraphExtension<ProjectEntry_Workflow, ProjectEntry>
	{
		public static bool IsActive()
		{
			return true;
		}

		public override void Configure(PXScreenConfiguration configuration)
		{
			if (PXAccess.FeatureInstalled<FeaturesSet.constructionProjectManagement>() == true)
			{
				WorkflowContext<ProjectEntry, PMProject> context =
				configuration.GetScreenConfigurationContext<ProjectEntry, PMProject>();

				context.UpdateScreenConfigurationFor(screen =>
				{
					return screen
						.WithActions(actions =>
						{
							actions.AddNew("DrawingLogs",
								config => config.IsSidePanelScreen(
									sidePanelAction =>
										sidePanelAction.NavigateToScreen<DrawingLogsMaint>()
											.WithIcon("description")
											.WithAssignments(containerFiller =>
											{
												containerFiller.Add<DrawingLogFilter.projectId>(c => c.SetFromField<PMProject.contractID>());
												containerFiller.Add<DrawingLogFilter.isCurrentOnly>(c => c.SetFromValue(false));
											}
											))
								.DisplayName("Drawing Logs"));
							actions.AddNew("ProjectIssues",
								config => config.IsSidePanelScreen(
									sidePanelAction =>
										sidePanelAction.NavigateToScreen("PJ3020PL")
											.WithIcon("details")
											.WithAssignments(containerFiller =>
											{
												containerFiller.Add("ProjectIssue_projectId", c => c.SetFromField<PMProject.contractID>());
											}
											))
								.DisplayName("Project Issues"));
							actions.AddNew("RequestsForInformation",
								config => config.IsSidePanelScreen(
									sidePanelAction =>
										sidePanelAction.NavigateToScreen("PJ3010PL")
											.WithIcon("import_contacts")
											.WithAssignments(containerFiller =>
											{
												containerFiller.Add("RFI_projectId", c => c.SetFromField<PMProject.contractID>());
											}
											))
								.DisplayName("Requests For Information"));
						});
				});
			}
		}
	}
}
