using PX.Data;
using PX.Objects.CN.Compliance.Descriptor;

namespace PX.Objects.CN.Compliance.CL.Descriptor.Attributes.LienWaiver
{
	public class LienWaiverGroupBySource
	{
		public const string CommitmentProjectTask = "CPT";
		public const string CommitmentProject = "CP";
		public const string ProjectTask = "PT";
		public const string Project = "P";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base
			(
				new string[]
				{
					CommitmentProjectTask,
					CommitmentProject,
					ProjectTask,
					Project
				},
				new string[]
				{
					ComplianceLabels.LienWaiverSetup.CommitmentProjectTask,
					ComplianceLabels.LienWaiverSetup.CommitmentProject,
					ComplianceLabels.LienWaiverSetup.ProjectTask,
					ComplianceLabels.LienWaiverSetup.Project
				}
			)
			{
			}
		}
	}
}
