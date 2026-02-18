using PX.Data;

namespace PX.Objects.PM
{
	public static class PMProjectHelper
	{
		public static void TryToGetProjectAndTask(PXGraph graph, int? projectID, int? taskID, out PMProject project, out PMTask task)
		{
			project = null;
			task = null;

			if (projectID == null || projectID == PX.Objects.PM.ProjectDefaultAttribute.NonProject())
			{
				return;
			}

			project = PMProject.PK.Find(graph, projectID);

			if (taskID != null)
			{
				task = PMTask.PK.Find(graph, projectID, taskID);
			}
		}
	}
}
