using PX.Objects.CN.ProjectAccounting.PM.Services;
using PX.Objects.PJ.DrawingLogs.PJ.DAC;
using PX.Objects.PJ.ProjectsIssue.PJ.DAC;
using PX.Objects.PJ.RequestsForInformation.PJ.DAC;

namespace PX.Objects.PJ.ProjectAccounting.PM.Services
{
	public class ProjectTaskTypeUsageInProjectManagementValidationService : ProjectTaskTypeUsageValidationServiceBase
	{
		protected override bool IsTaskUsedInCostDocument(int? projectID, int? taskId)
		{
			return IsTaskUsed<RequestForInformation, RequestForInformation.projectId, RequestForInformation.projectTaskId>(projectID, taskId)
				|| IsTaskUsed<ProjectIssue, ProjectIssue.projectId, ProjectIssue.projectTaskId>(projectID, taskId)
				|| IsTaskUsed<DrawingLog, DrawingLog.projectId, DrawingLog.projectTaskId>(projectID, taskId);
		}
	}
}
