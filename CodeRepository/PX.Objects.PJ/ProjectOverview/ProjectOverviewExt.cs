using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.PJ.DailyFieldReports.PJ.DAC;
using PX.Objects.PJ.DailyFieldReports.PJ.Graphs;
using PX.Objects.PJ.DrawingLogs.PJ.DAC;
using PX.Objects.PJ.DrawingLogs.PJ.Graphs;
using PX.Objects.PJ.PhotoLogs.PJ.DAC;
using PX.Objects.PJ.PhotoLogs.PJ.Graphs;
using PX.Objects.PJ.ProjectManagement.PJ.DAC;
using PX.Objects.PJ.ProjectsIssue.PJ.DAC;
using PX.Objects.PJ.ProjectsIssue.PJ.Graphs;
using PX.Objects.PJ.RequestsForInformation.PJ.DAC;
using PX.Objects.PJ.RequestsForInformation.PJ.Graphs;
using PX.Objects.PJ.Submittals.PJ.DAC;
using PX.Objects.PJ.Submittals.PJ.Graphs;
using PX.Objects.PM;
using PX.Objects.PM.Project.Overview;
using System.Collections;
using System.Collections.Generic;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.PJ
{
	/// <summary>
	/// The 'Project Management' section on the PM301500 screen (doesn't include 'Overview' PJ scorecards).
	/// </summary>
	public class ProjectOverviewExt: ProjectOverviewExtension
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.constructionProjectManagement>();
		}

		public override void Initialize()
		{
			base.Initialize();

			createDailyFieldReport.SetVisible(!Base.IsUserNumberingOn(ProjectManagementSetup.Current?.DailyFieldReportNumberingId));
			createRequestForInformation.SetVisible(!Base.IsUserNumberingOn(ProjectManagementSetup.Current?.RequestForInformationNumberingId));
			createProjectIssue.SetVisible(!Base.IsUserNumberingOn(ProjectManagementSetup.Current?.ProjectIssueNumberingId));
			createDrawingLog.SetVisible(!Base.IsUserNumberingOn(DrawingLogSetup.Current?.DrawingLogNumberingSequenceId));
			createPhotoLog.SetVisible(!Base.IsUserNumberingOn(PhotoLogSetup.Current?.PhotoLogNumberingId));
			createSubmittal.SetVisible(!Base.IsUserNumberingOn(ProjectManagementSetup.Current?.SubmittalNumberingId));
		}

		public PXSetup<ProjectManagementSetup> ProjectManagementSetup;
		public PXSetup<DrawingLogSetup> DrawingLogSetup;
		public PXSetup<PhotoLogSetup> PhotoLogSetup;

		[PXFilterable]
		public SelectFrom<DailyFieldReport>
			.Where<DailyFieldReport.projectId.IsEqual<PMProject.contractID.FromCurrent>>
			.OrderBy<DailyFieldReport.dailyFieldReportCd.Desc>.View DailyFieldReports;

		[PXFilterable]
		public SelectFrom<RequestForInformation>
			.Where<RequestForInformation.projectId.IsEqual<PMProject.contractID.FromCurrent>>
			.OrderBy<RequestForInformation.requestForInformationCd.Desc>.View RequestsForInformation;

		[PXFilterable]
		public SelectFrom<ProjectIssue>
			.Where<ProjectIssue.projectId.IsEqual<PMProject.contractID.FromCurrent>>
			.OrderBy<ProjectIssue.projectIssueCd.Desc>.View ProjectIssues;

		[PXFilterable]
		public SelectFrom<DrawingLog>
			.Where<DrawingLog.projectId.IsEqual<PMProject.contractID.FromCurrent>>
			.OrderBy<DrawingLog.drawingLogCd.Desc>.View DrawingLogs;

		[PXFilterable]
		public SelectFrom<PhotoLog>
			.Where<PhotoLog.projectId.IsEqual<PMProject.contractID.FromCurrent>>
			.OrderBy<PhotoLog.photoLogCd.Desc>.View PhotoLogs;

		[PXFilterable]
		public SelectFrom<Photo>
			.Where<Photo.photoLogId.IsEqual<PhotoLog.photoLogId.FromCurrent>.And<Photo.isMainPhoto.IsEqual<True>>>.View CurrentPhoto;

		[PXFilterable]
		public SelectFrom<PJSubmittal>
			.Where<PJSubmittal.projectId.IsEqual<PMProject.contractID.FromCurrent>>
			.OrderBy<PJSubmittal.submittalID.Desc>.View Submittals;

		public override IEnumerable<Restriction> GetExtraRestrictions()
		{
			yield return RestrictionHelper.CreateByScreenAccessRights<CS.FeaturesSet.constructionProjectManagement>(GenericInquiryScreens.RequestsForInformation);
			yield return RestrictionHelper.CreateByScreenAccessRights<CS.FeaturesSet.constructionProjectManagement>(GenericInquiryScreens.DailyFieldReports);
			yield return RestrictionHelper.CreateByScreenAccessRights<CS.FeaturesSet.constructionProjectManagement>(GenericInquiryScreens.ProjectIssues);
			yield return RestrictionHelper.CreateByScreenAccessRights<CS.FeaturesSet.constructionProjectManagement>(GenericInquiryScreens.Submittals);
			yield return RestrictionHelper.CreateByScreenAccessRights<CS.FeaturesSet.constructionProjectManagement>(OtherScreens.DrawingLogs);
			yield return RestrictionHelper.CreateByScreenAccessRights<CS.FeaturesSet.constructionProjectManagement>(OtherScreens.PhotoLogs);
		}

		public PXAction<PMProject> openDailyFieldReports;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenDailyFieldReports(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.DailyFieldReports,
				DataViewFilter.Create<GenericInquiryAliases.DFR, GenericInquiryAliases.DFR.ProjectId>(PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> createDailyFieldReport;
		[PXUIField(DisplayName = "Create Daily Field Report", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public IEnumerable CreateDailyFieldReport(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<DailyFieldReportEntry>();
			graph.DailyFieldReport.Insert();
			graph.DailyFieldReport.SetValueExt<DailyFieldReport.projectId>(graph.DailyFieldReport.Current, Base.Project.Current?.ProjectID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<PMProject> openRequestsForInformation;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenRequestsForInformation(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.RequestsForInformation,
				DataViewFilter.Create<GenericInquiryAliases.RFI, GenericInquiryAliases.RFI.ProjectId>(PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> createRequestForInformation;
		[PXUIField(DisplayName = "Create Request for Information", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public IEnumerable CreateRequestForInformation(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<RequestForInformationMaint>();
			graph.RequestForInformation.Insert();
			graph.RequestForInformation.SetValueExt<RequestForInformation.projectId>(graph.RequestForInformation.Current, Base.Project.Current?.ProjectID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<PMProject> openProjectIssues;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenProjectIssues(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProjectIssues,
				DataViewFilter.Create<GenericInquiryAliases.ProjectIssue, GenericInquiryAliases.ProjectIssue.ProjectId>(PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> createProjectIssue;
		[PXUIField(DisplayName = "Create Project Issue", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public IEnumerable CreateProjectIssue(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<ProjectIssueMaint>();
			graph.ProjectIssue.Insert();
			graph.ProjectIssue.SetValueExt<ProjectIssue.projectId>(graph.ProjectIssue.Current, Base.Project.Current?.ProjectID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<PMProject> openSubmittals;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenSubmittals(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.Submittals,
				DataViewFilter.Create<GenericInquiryAliases.Submittal, GenericInquiryAliases.Submittal.ProjectId>(PXCondition.EQ, Base.Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> createSubmittal;
		[PXUIField(DisplayName = "Create Submittal", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public IEnumerable CreateSubmittal(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<SubmittalEntry>();
			graph.Submittals.Insert();
			graph.Submittals.SetValueExt<PJSubmittal.projectId>(graph.Submittals.Current, Base.Project.Current?.ProjectID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<PMProject> openDrawingLogs;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable OpenDrawingLogs(PXAdapter adapter)
		{
			DrawingLogsMaint graph = PXGraph.CreateInstance<DrawingLogsMaint>();
			graph.Filter.Current.ProjectId = Base.Project.Current.ProjectID;

			ProjectAccountingService.NavigateToScreen(graph);
			return adapter.Get();
		}

		public PXAction<PMProject> createDrawingLog;
		[PXUIField(DisplayName = "Create Drawing Log", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public IEnumerable CreateDrawingLog(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<DrawingLogEntry>();
			graph.DrawingLog.Insert();
			graph.DrawingLog.SetValueExt<DrawingLog.projectId>(graph.DrawingLog.Current, Base.Project.Current?.ProjectID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<PMProject> openPhotoLogs;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable OpenPhotoLogs(PXAdapter adapter)
		{
			PhotoLogMaint graph = PXGraph.CreateInstance<PhotoLogMaint>();
			graph.Filter.Current.ProjectId = Base.Project.Current.ProjectID;

			ProjectAccountingService.NavigateToScreen(graph);
			return adapter.Get();
		}

		public PXAction<PMProject> createPhotoLog;
		[PXUIField(DisplayName = "Create Photo Log", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public IEnumerable CreatePhotoLog(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<PhotoLogEntry>();
			graph.PhotoLog.Insert();
			graph.PhotoLog.SetValueExt<PhotoLog.projectId>(graph.PhotoLog.Current, Base.Project.Current?.ProjectID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		protected virtual void _(Events.RowSelected<DailyFieldReport> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<RequestForInformation> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<ProjectIssue> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<DrawingLog> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PhotoLog> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PJSubmittal> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			var createActionsEnabled = !Base.IsNewProject();

			createDailyFieldReport.SetEnabled(createActionsEnabled && Base.ProjectHasOneOfTheStatuses(ProjectStatus.Active));
			createRequestForInformation.SetEnabled(createActionsEnabled);
			createProjectIssue.SetEnabled(createActionsEnabled);
			createDrawingLog.SetEnabled(createActionsEnabled && Base.ProjectHasOneOfTheStatuses(ProjectStatus.Active));
			createPhotoLog.SetEnabled(createActionsEnabled && Base.ProjectHasOneOfTheStatuses(ProjectStatus.Active));
			createSubmittal.SetEnabled(createActionsEnabled && !Base.ProjectHasOneOfTheStatuses(ProjectStatus.Completed, ProjectStatus.Cancelled));
		}

		protected virtual void _(Events.RowSelecting<Photo> args)
		{
			var photo = args.Row;
			if (photo != null)
			{
				photo.ImageUrl = photo.ImageUrl ?? string.Concat(PJ.PhotoLogs.Descriptor.Constants.FileUrl, photo.FileId);
			}
		}
	}
}
