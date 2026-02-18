using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Api.Models;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.Wiki.Tags;
using PX.Objects.CN.Common.Descriptor;
using PX.Objects.CN.Common.Services.DataProviders;
using PX.Objects.Common.Attributes;
using PX.Objects.Common.Extensions;
using PX.Objects.CR;
using PX.Objects.PJ.DrawingLogs.PJ.DAC;
using PX.Objects.PJ.DrawingLogs.PJ.Services;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Objects.PM;
using PX.SM;

using Constants = PX.Objects.PJ.DrawingLogs.PJ.Descriptor.Constants;

namespace PX.Objects.PJ.DrawingLogs.PJ.Graphs
{
	public class DrawingLogEntry : ProjectManagementBaseMaint<DrawingLogEntry, DrawingLog>
	{
		[PXHidden]
		public PXSelect<DrawingLog,
			Where<DrawingLog.drawingLogId,
				Equal<Current<DrawingLog.drawingLogId>>>> CurrentDrawingLog;

		[PXHidden]
		[PXCheckCurrent]
		public PXSetup<DrawingLogSetup> Setup;

		[PXCopyPasteHiddenView]
		public SelectFrom<UploadFileRevisionWithTags>
			.InnerJoin<UploadFile>.On<UploadFile.fileID.IsEqual<UploadFileRevisionWithTags.fileID>>
			.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<UploadFile.fileID>>
			.View Drawings;

		public SelectFrom<DrawingLog>
			.LeftJoin<PMProject>
				.On<PMProject.contractID.IsEqual<DrawingLog.projectId>>
			.Where<
				PMProject.contractID.IsNull
				.Or<MatchUserFor<PMProject>>>
			.View DrawingLog;

		public PXAction<DrawingLog> CreateIssue;
		public PXAction<DrawingLog> CreateNewRequestForInformation;
		public PXAction<DrawingLog> CreateNewProjectIssue;
		public PXAction<DrawingLog> DownloadZip;
		public PXAction<DrawingLog> EmailDrawingLog;
		public PXAction<DrawingLog> ViewAttachment;

		private readonly DrawingLogZipService drawingLogZipService;

		public DrawingLogEntry()
		{
			InitalizeCreateMenu();
			drawingLogZipService = new DrawingLogZipService(DrawingLog.Cache, DrawingLog.Current?.IsCurrent);
		}

		[InjectDependency]
		public IProjectDataProvider ProjectDataProvider
		{
			get;
			set;
		}

		public IEnumerable drawings()
		{
			return SelectFrom<UploadFileRevisionWithTags>
				.InnerJoin<UploadFile>.On<UploadFileRevisionWithTags.fileID.IsEqual<UploadFile.fileID>>
				.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<UploadFile.fileID>>
				.Where<NoteDoc.noteID.IsEqual<DrawingLog.noteID.FromCurrent>>.View.Select(this)
				.Distinct(result => result.GetItem<UploadFileRevisionWithTags>().FileID);
		}

		[PXUIField(DisplayName = "Email",
			MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(CommitChanges = true, Category = PX.Objects.PM.Messages.PrintingAndEmailing, DisplayOnMainToolbar = true)]
		public virtual void emailDrawingLog()
		{
			Persist();
			var emailActivityService = new DrawingLogEmailActivityService(this);
			var graph = emailActivityService.GetEmailActivityGraph();
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.New);
		}

		[PXUIField(DisplayName = "Export Drawings",
			MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(CommitChanges = true, Category = PX.Objects.PM.Messages.Processing, DisplayOnMainToolbar = true)]
		public virtual void downloadZip()
		{
			Persist();
			drawingLogZipService.DownloadZipFile(DrawingLog.Current);
		}

		[PXUIField(DisplayName = "Create")]
		[PXButton]
		public virtual void createIssue()
		{
		}

		[PXUIField(DisplayName = "Create RFI",
			MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(CommitChanges = true, Category = PX.Objects.PM.Messages.Processing)]
		public virtual void createNewRequestForInformation()
		{
			var service = new RequestForInformationRedirectionService();
			CreateNewEntity(service);
		}

		[PXUIField(DisplayName = "Create Project Issue",
			MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(CommitChanges = true, Category = PX.Objects.PM.Messages.Processing)]
		public virtual void createNewProjectIssue()
		{
			var service = new ProjectIssueRedirectionService();
			CreateNewEntity(service);
		}

		[PXButton(CommitChanges = true)]
		[PXUIField]
		public virtual void viewAttachment()
		{
			if (Drawings.Current != null)
			{
				var graph = CreateInstance<UploadFileMaintenance>();
				var fileInfo = graph.GetFile(Drawings.Current.FileID.GetValueOrDefault());
				throw new PXRedirectToFileException(fileInfo.UID, true);
			}
		}

		public virtual void InitalizeCreateMenu()
		{
			CreateIssue.MenuAutoOpen = true;
			CreateIssue.AddMenuAction(CreateNewRequestForInformation);
			CreateIssue.AddMenuAction(CreateNewProjectIssue);
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXNoteAttribute))]
		[BorrowedNote(typeof(DrawingLog), typeof(DrawingLogEntry),
			ShowInReferenceSelector = true, Selector = typeof(SelectFrom<DrawingLog>
				.InnerJoin<PMProject>.On<PMProject.contractID.IsEqual<DrawingLog.projectId>>
				.Where<MatchUserFor<PMProject>>
				.SearchFor<DrawingLog.drawingLogCd>), DescriptionField = typeof(DrawingLog.description))]
		protected virtual void _(Events.CacheAttached<DrawingLog.noteID> e) { }

		protected virtual void _(Events.RowSelected<DrawingLog> args)
		{
			var drawingLog = args.Row;
			if (drawingLog != null)
			{
				SetFieldsEnabled(args.Cache, drawingLog);
				SetActionsEnabled(drawingLog);
			}
		}

		protected virtual void _(Events.RowSelected<CRPMTimeActivity> args)
		{
			PXUIFieldAttribute.SetEnabled(args.Cache, null, false);
		}

		public WebDialogResult ShowConfirmationDialog(string message)
		{
			return DrawingLog.Ask(SharedMessages.Warning, message, MessageButtons.OKCancel);
		}

		public override void CopyPasteGetScript(bool isImportSimple, List<Command> script, List<Container> containers)
		{
			if (DrawingLog.Current?.ProjectId == null || DoesProjectHaveActiveOrPlanningStatus())
			{
				base.CopyPasteGetScript(isImportSimple, script, containers);
			}
			else
			{
				var projectTaskField = script.Single(command => command.FieldName == nameof(DAC.DrawingLog.ProjectTaskId));
				script.Remove(projectTaskField);
			}
		}

		public override IEnumerable ExecuteSelect(string viewName, object[] parameters, object[] searches,
			string[] sortColumns, bool[] descendings, PXFilterRow[] filters, ref int startRow, int maximumRows,
			ref int totalRows)
		{
			OverrideDisciplinesSelectIfRequired(viewName, sortColumns, ref searches);
			return base.ExecuteSelect(viewName, parameters, searches, sortColumns,
				descendings, filters, ref startRow, maximumRows, ref totalRows);
		}

		public bool IsDrawingLogSaved(DrawingLog drawingLog)
		{
			return DrawingLog.Cache.GetStatus(drawingLog) != PXEntryStatus.Inserted;
		}

		private bool DoesProjectHaveActiveOrPlanningStatus()
		{
			var project = ProjectDataProvider.GetProject(this, DrawingLog.Current.ProjectId);
			return project != null && project.Status.IsIn(ProjectStatus.Active, ProjectStatus.Planned);
		}

		private void CreateNewEntity<TRedirectionService>(TRedirectionService service)
			where TRedirectionService : class, IRedirectionService, new()
		{
			Persist();
			service.RedirectToEntity(DrawingLog.Current);
		}

		private static void SetFieldsEnabled(PXCache cache, DrawingLog drawingLog)
		{
			PXUIFieldAttribute.SetEnabled<DrawingLog.projectId>(cache, drawingLog,
				drawingLog.OriginalDrawingId == null);
		}

		private void SetActionsEnabled(DrawingLog drawingLog)
		{
			var isDrawingLogSaved = IsDrawingLogSaved(drawingLog);
			CreateNewProjectIssue.SetEnabled(isDrawingLogSaved);
			CreateNewRequestForInformation.SetEnabled(isDrawingLogSaved);
			DownloadZip.SetEnabled(isDrawingLogSaved);
			EmailDrawingLog.SetEnabled(isDrawingLogSaved);
			var isActiveProject = ProjectDataProvider.IsActiveProject(this, drawingLog.ProjectId);
			DrawingLog.AllowDelete = isActiveProject;
			Delete.SetEnabled(isActiveProject);
		}

		private static void OverrideDisciplinesSelectIfRequired(string viewName, string[] sortColumns, ref object[] searches)
		{
			if (viewName == Constants.DisciplineViewName &&
				sortColumns.Contains(Constants.DisciplineNameField))
			{
				var index = sortColumns.FindIndex(column => column == Constants.DisciplineNameField);
				sortColumns[index] = Constants.DisciplineSortOrderField;
				searches = new[]
				{
					(object) null
				};
			}
		}
	}

	// Acuminator disable once PX1065 NoBqlFieldForDacFieldProperty
	[PXHidden]
	public class UploadFileRevisionWithTags : UploadFileRevision
	{
		/// <summary>
		/// Contains list of associated tags
		/// </summary>
		[PXUIField(DisplayName = "Tags", Visible = false, Visibility = PXUIVisibility.Invisible)]
		[TagsSelector(typeof(fileID), IsActive = true)]
		public virtual string Tags { get; set; }
		public abstract class tags : BqlString.Field<tags> {}

		public new abstract class blobData : BqlByteArray.Field<blobData> {}
		public new abstract class blobHandler : BqlGuid.Field<blobHandler> {}
		public new abstract class comment : BqlString.Field<comment> {}
		public new abstract class createdByID : BqlGuid.Field<createdByID> {}
		public new abstract class createdDateTime : BqlDateTime.Field<createdDateTime> {}
		public new abstract class fileID : BqlGuid.Field<fileID> {}
		public new abstract class fileRevisionID : BqlInt.Field<fileRevisionID> {}
		public new abstract class originalName : BqlString.Field<originalName> {}
		public new abstract class originalTimestamp : BqlDateTime.Field<originalTimestamp> {}
		public new abstract class size : BqlInt.Field<size> {}
	}
}
