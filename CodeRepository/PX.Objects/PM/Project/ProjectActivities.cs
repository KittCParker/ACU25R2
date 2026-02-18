using PX.Data;
using PX.Objects.CR.Extensions;
using System;

namespace PX.Objects.PM
{
	public class ProjectActivities: PXGraph<ProjectActivities>
	{
		public PXFilter<ActivitiesFilter> Filter;
		public PXSetup<PMProject>.Where<PMProject.contractID.IsEqual<ActivitiesFilter.projectID.FromCurrent>> Project;

		public class ProjectActivitiesExt_Actions : ActivityDetailsExt_Inversed_Actions<ProjectActivitiesExt, ProjectActivities, PMProject>
		{
			public static bool IsActive()
			{
				return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
			}
		}

		public class ProjectActivitiesExt : ActivityDetailsExt_Inversed<ProjectActivities, PMProject>
		{
			public static bool IsActive()
			{
				return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
			}

			public override Type GetLinkConditionClause() => ProjectEntry.ProjectEntry_ActivityDetailsExt.LinkConditionClause;
			public override Type GetBAccountIDCommand() => ProjectEntry.ProjectEntry_ActivityDetailsExt.BAccountIDCommand;

			public override string GetCustomMailTo()
			{
				return ProjectEntry.ProjectEntry_ActivityDetailsExt.GetProjectMailTo(Base, Base.Project.Current);
			}

			public override void CreateTimeActivity(PXGraph targetGraph, int classID, string activityType)
			{
				base.CreateTimeActivity(targetGraph, classID, activityType);
				ProjectEntry.ProjectEntry_ActivityDetailsExt.CreateProjectTimeActivity(Base, targetGraph, classID);
			}
		}

		[PXHidden]
		[Serializable]
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public class ActivitiesFilter : PXBqlTable, IBqlTable
		{
			public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
			[Project(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.nonProject, Equal<False>>>), WarnIfCompleted = false)]
			public virtual int? ProjectID
			{
				get;
				set;
			}
		}
	}
}
