#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.CS;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.Wiki.Tags;
using PX.Objects.Common;
using PX.Objects.PJ.ProjectFiles.FileEntryForms;
using PX.Objects.PM.ProjectFiles.ProjectEntities;
using PX.SM;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	public class ProjectEntitiesEntry : PXGraph<ProjectEntitiesEntry>, ICaptionable
	{
		public ProjectEntitiesPathHelper FilePathHelper => GetExtension<ProjectEntitiesPathHelper>();

		public ProjectEntitiesEntryLinkPopup LinkPopup => GetExtension<ProjectEntitiesEntryLinkPopup>();

		public PXFilter<PMProjectFilesFilter> Filter = null!;

		public PXFilter<PMProjectFilesFeedFilter> FeedFilter = default!;

		public PXSelect<PMProjectFilesFilter> UploadLinkedFilePanel = null!;

		public SelectFrom<PMProject>
			.Where<PMProject.contractID.IsEqual<PMProjectFilesFilter.projectID.FromCurrent>>
			.View Project = default!;

		public PXFilter<WikiFileMaintenance.CheckOutComment> CheckoutComment = null!;

		public ProjectEntitiesEntry()
		{
			InitializeUdf<PMLinkedFile>();

			PXStringListAttribute.SetList<PMProjectFilesFeedFilter.linkType>(FeedFilter.Cache, null,
				PMLinkTypeHelper.GetLinkTypeWithAllSelectorList());

			PXStringListAttribute.SetList<PMProjectEntityWithDescription.linkType>(
				this.Caches<PMProjectEntityWithDescription>(), null, PMLinkTypeHelper.GetLinkTypeSelectorList());
		}

		private void InitializeUdf<TTable>() where TTable : PXBqlTable, IBqlTable
		{
			var cache = Caches[typeof(TTable)];
			if (cache == null)
				return;

			foreach (var udf in cache.Fields.Where(name => name.StartsWith(KeyValueHelper.AttributePrefix)))
			{
				PXUIFieldAttribute.SetVisibility(cache, udf, PXUIVisibility.Dynamic);
			}
		}

		public PXSave<PMProjectFilesFilter> Save = null!;
		public PXCancel<PMProjectFilesFilter> Cancel = null!;

		public virtual string Caption()
		{
			var project = Project.Current;
			return project != null
				? $"Project {project.ContractCD} - {project.Description}"
				: string.Empty;
		}

		public SelectFrom<PMProjectLinkType>
			.OrderBy<PMProjectLinkType.typeName.Asc>
			.View ProjectLinkTypes = null!;
		protected virtual IEnumerable projectLinkTypes(string? typeID)
		{
			if (!string.IsNullOrEmpty(typeID))
				yield break;

			foreach (var linkType in PMLinkTypeHelper.GetAllLinkTypes().OrderBy(lt => lt.SectionName))
			{
				if (!PXAccess.VerifyRights(linkType.MainGraphType))
					continue;

				yield return new PMProjectLinkType
				{
					TypeID = linkType.ID,
					TypeName = linkType.SectionName
				};
			}
		}

		[PXFilterable]
		public SelectFrom<PMLinkedFile>.OrderBy<PMLinkedFile.createdDateTime.Desc>.View LinkedFilesByEntity = null!;
		protected virtual IEnumerable linkedFilesByEntity()
		{
			if (Filter.Current?.ProjectID == null)
				yield break;

			var linkType = ProjectLinkTypes.Current;
			if (linkType?.TypeID == null)
				yield break;

			var updatedFileMap = this.Caches<PMLinkedFile>().Rows.Updated.ToDictionary(f => f.FileID, f => f);

			foreach (PXResult<PMLinkedFile, NoteDoc, PMProjectEntity, PMUploadFileTag, UploadFileRevisionNoData> result in
				SelectFrom<PMLinkedFile>
					.RightJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<PMLinkedFile.fileID>>
					.RightJoin<PMProjectEntity>.On<PMProjectEntity.linkedDocumentNoteID.IsEqual<NoteDoc.noteID>>
					.LeftJoin<PMUploadFileTag>.On<PMUploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
					.LeftJoin<UploadFileRevisionNoData>.On<
						UploadFileRevisionNoData.fileID.IsEqual<PMLinkedFile.fileID>
						.And<UploadFileRevisionNoData.fileRevisionID.IsEqual<PMLinkedFile.lastRevisionID>>>
					.Where<PMProjectEntity.projectID.IsEqual<P.AsInt>
						.And<PMProjectEntity.linkType.IsEqual<P.AsString>>
						.And<Brackets<
							PMProjectFilesFeedFilter.fileName.FromCurrent.IsNull
							.Or<PMLinkedFile.name.IsLike<P.AsString>>>>
						.And<Brackets<
							PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent.IsNull
							.Or<PMProjectEntity.linkedDocumentNoteID.IsEqual<PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent>>>>
						.And<Brackets<
							PMProjectFilesFeedFilter.showMyFilesOnly.FromCurrent.IsEqual<False>
							.Or<PMLinkedFile.createdByID.IsEqual<AccessInfo.userID.FromCurrent>>>>
						.And<Brackets<
							PMProjectFilesFeedFilter.tag.FromCurrent.IsNull
							.Or<PMUploadFileTag.tagID.IsEqual<PMProjectFilesFeedFilter.tag.FromCurrent>>>>>
					.AggregateTo<GroupBy<PMProjectEntity.linkedDocumentNoteID>, GroupBy<PMLinkedFile.fileID>>
					.OrderBy<PMLinkedFile.createdDateTime.Desc>
					.View.ReadOnly.Select(this,
						Filter.Current.ProjectID, linkType.TypeID, GetLikePattern(FeedFilter.Current?.FileName)))
			{
				var (linkedFile, _, entity, _, fileRevision) = result;
				if (linkedFile?.FileID != null && updatedFileMap.TryGetValue(linkedFile.FileID, out var file))
				{
					linkedFile.Tags = file.Tags;
					linkedFile.TagIDs = file.TagIDs;
				}
				yield return InitLinkedFile(linkedFile, entity, fileRevision);
			}
		}

		protected virtual PXResult<PMLinkedFile, UploadFileRevisionNoData?> InitLinkedFile(
			PMLinkedFile? linkedFile,
			PMProjectEntity entity,
			UploadFileRevisionNoData? fileRevision)
		{
			linkedFile ??= new();

			linkedFile.Initialized = true;

			if (!string.IsNullOrEmpty(linkedFile.ShortName))
			{
				linkedFile.FileType = FilePathHelper.GetFileIcon(linkedFile.ShortName);
				if (linkedFile.FileID != null)
				{
					linkedFile.ImageUrl = FilePathHelper.GetImageUrl(
						linkedFile.FileID.Value,
						linkedFile.ShortName,
						fileRevision?.FileRevisionID);
				}
			}

			linkedFile.LinkType = entity.LinkType;
			linkedFile.LinkedDocumentType = entity.LinkedDocumentType;
			linkedFile.LinkedDocumentNoteID = entity.LinkedDocumentNoteID;
			linkedFile.LinkedDocumentNumber = entity.LinkedDocumentNoteID;
			linkedFile.Version = PXMessages.LocalizeFormat(Messages.VersionFormat, fileRevision?.FileRevisionID);
			linkedFile.CreatedDateTime ??= entity.CreatedDateTime;
			linkedFile.CreationDate = fileRevision?.CreatedDateTime != null
				? PXMessages.LocalizeFormat(Messages.CreationDateFormat, fileRevision.CreatedDateTime)
				: string.Empty;
			linkedFile.CheckOutEnabled = !linkedFile.CheckedOutBy.HasValue;
			linkedFile.CheckInEnabled = !linkedFile.CheckOutEnabled;
			linkedFile.UnlinkFromEntityEnabled =
				linkedFile.FileID.HasValue && CanUnlinkFile(linkedFile.FileID.Value);

			return new(linkedFile, fileRevision);
		}

		protected virtual string GetLikePattern(string? toFind) => string.IsNullOrEmpty(toFind) ? "%" : $"%{toFind}%";

		[PXHidden]
		public SelectFrom<PMLinkedFile>.View ActiveLinkedFileByEntity = null!;
		protected virtual IEnumerable activeLinkedFileByEntity()
		{
			if (Filter.Current?.ProjectID == null
				|| Filter.Current.ActiveEntityIDByEntity == null
				|| Filter.Current.ActiveFileIDByEntity == null)
				yield break;

			foreach (PXResult<PMLinkedFile, NoteDoc, PMProjectEntity, UploadFileRevisionNoData> result in
				SelectFrom<PMLinkedFile>
					.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<PMLinkedFile.fileID>>
					.InnerJoin<PMProjectEntity>.On<PMProjectEntity.linkedDocumentNoteID.IsEqual<NoteDoc.noteID>>
					.InnerJoin<UploadFileRevisionNoData>.On<UploadFileRevisionNoData.fileID.IsEqual<PMLinkedFile.fileID>>
					.Where<
						PMProjectEntity.projectID.IsEqual<P.AsInt>
						.And<PMProjectEntity.linkedDocumentNoteID.IsEqual<P.AsGuid>>
						.And<PMLinkedFile.fileID.IsEqual<P.AsGuid>>
						.And<UploadFileRevisionNoData.fileRevisionID.IsEqual<P.AsInt>>>
					.View.Select(this, Filter.Current.ProjectID, Filter.Current.ActiveEntityIDByEntity,
						Filter.Current.ActiveFileIDByEntity, Filter.Current.ActiveFileVersionByEntity))
			{
				var (linkedFile, _, entity, fileRevision) = result;
				yield return InitLinkedFile(linkedFile, entity, fileRevision);
			}
		}

		public SelectFrom<PMLinkedFileVersion>
			.OrderBy<PMLinkedFileVersion.fileRevisionID.Desc>
			.View ActiveFileVersionsByEntity = null!;
		protected virtual IEnumerable activeFileVersionsByEntity()
		{
			var fileID = Filter.Current?.ActiveFileIDByEntity;
			if (fileID == null)
				yield break;

			foreach (PMLinkedFileVersion fileVersion in SelectFrom<PMLinkedFileVersion>
				.Where<PMLinkedFileVersion.fileID.IsEqual<P.AsGuid>>
				.OrderBy<PMLinkedFileVersion.fileRevisionID.Desc>
				.View.Select(this, fileID))
			{
				fileVersion.FullVersion = PXMessages.LocalizeFormat(Messages.FullVersionFormat,
					fileVersion.FileRevisionID);
				fileVersion.CreationDate = fileVersion.CreatedDateTime != null
					? PXMessages.LocalizeFormat(Messages.CreationDateFormat, fileVersion.CreatedDateTime)
					: string.Empty;
				yield return new PXResult<PMLinkedFileVersion>(fileVersion);
			}
		}

		public SelectFrom<PMProjectEntity>
			.InnerJoin<NoteDoc>
			.On<NoteDoc.noteID.IsEqual<PMProjectEntity.linkedDocumentNoteID>>
			.Where<
				PMProjectEntity.projectID.IsEqual<PMProjectFilesFilter.projectID.FromCurrent>
				.And<NoteDoc.fileID.IsEqual<PMProjectFilesFilter.activeFileIDByEntity.FromCurrent>>>
			.OrderBy<PMProjectEntity.linkedDocumentType.Asc, PMProjectEntity.linkedDocumentNoteID.Asc>
			.View ActiveFileLinkedEntitiesByEntity = null!;

		protected virtual void _(Events.RowSelected<PMProjectFilesFilter> e)
		{
			var filter = e.Row;
			if (filter == null)
				return;

			var isEnabled = filter.ProjectID != null;
			LinkedFilesByEntity.AllowDelete = false;
			LinkedFilesByEntity.AllowInsert = false;
			LinkedFilesByEntity.AllowUpdate = isEnabled;
		}

		protected virtual void _(Events.FieldSelecting<PMLinkedFile, PMLinkedFile.linkedDocumentNumber> e)
		{
			var id = e.Row?.LinkedDocumentNoteID;
			if (id == null)
				return;

			var helper = new EntityHelper(this);
			e.ReturnValue = helper.GetEntityRowID(id, null);
		}

		protected virtual void _(Events.FieldSelecting<PMLinkedFile, PMLinkedFile.linkedDocumentType> e)
		{
			var linkType = e.Row?.LinkType;
			var linkedDocumentType = e.Row?.LinkedDocumentType;
			if (string.IsNullOrEmpty(linkType) || string.IsNullOrEmpty(linkedDocumentType))
				return;

			var typeName = PMLinkTypeHelper.GetLinkedDocumentTypeName(linkType, linkedDocumentType!.Trim());
			if (!string.IsNullOrEmpty(typeName))
				e.ReturnValue = typeName;
		}

		protected virtual void _(Events.FieldUpdating<PMLinkedFile, PMLinkedFile.shortName> e)
		{
			var newName = e.NewValue as string;
			var oldName = e.OldValue as string;

			if (string.IsNullOrWhiteSpace(newName) ||
				string.IsNullOrWhiteSpace(oldName) ||
				newName == oldName ||
				!e.Row.Name.EndsWith(oldName))
			{
				return;
			}

			if (!e.Row.Name.EndsWith(oldName)) return;

			e.Row.Name = e.Row.Name.Substring(0, e.Row.Name.Length - oldName!.Length) + newName;
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[SingleTagSelector(hasSubstitute: true, IncludeAllTags = true, IgnoreAccessRights = true)]
		protected virtual void _(Events.CacheAttached<Tag.parentTagID> e) {}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), false)]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.createdByID> _) {}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), false)]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.createdDateTime> _) {}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Full Name")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), false)]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		[PXCheckUnique]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.name> _) {}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), false)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Enabled), true)]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.shortName> _) {}

		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Checked Out Comment")]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.checkedOutComment> _) {}

		[PXCustomizeBaseAttribute(typeof(PXSelectorAttribute), nameof(PXSelectorAttribute.SubstituteKey), typeof(Users.displayName))]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.checkedOutBy> _) {}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		[PXCustomizeBaseAttribute(typeof(TagsSelectorAttribute), nameof(TagsSelectorAttribute.IsActive), true)]
		[PXCustomizeBaseAttribute(typeof(TagsSelectorAttribute), nameof(TagsSelectorAttribute.AllowTagsCreation), true)]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.tags> _) {}

		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Project Status")]
		protected virtual void _(Events.CacheAttached<PMProject.status> e) {}

		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Project Start Date")]
		protected virtual void _(Events.CacheAttached<PMProject.startDate> e) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDependsOnFields(typeof(PMLinkedFileVersion.size))]
		[PMReadableSize(typeof(PMLinkedFileVersion.size))]
		protected virtual void _(Events.CacheAttached<PMLinkedFileVersion.readableSize> _) {}

		protected virtual void _(Events.RowSelected<PMLinkedFile> e)
		{
			var checkoutVisible = e.Row?.CheckedOutBy.HasValue ?? false;

			PXUIFieldAttribute.SetVisible<PMLinkedFile.checkedOutBy>(
				e.Cache,
				e.Row,
				checkoutVisible);

			PXUIFieldAttribute.SetVisible<PMLinkedFile.checkedOutComment>(
				e.Cache,
				e.Row,
				checkoutVisible);
		}

		protected virtual Guid? ActiveLinkedFileID
		{
			get => Filter.Current?.ActiveFileIDByEntity;
			set
			{
				if (Filter.Current != null)
					Filter.Current.ActiveFileIDByEntity = value;
			}
		}

		protected virtual Guid? ActiveEntityID
		{
			get => Filter.Current?.ActiveEntityIDByEntity;
			set
			{
				if (Filter.Current != null)
					Filter.Current.ActiveEntityIDByEntity = value;
			}
		}

		protected virtual int? ActiveFileVersionID
		{
			get => Filter.Current?.ActiveFileVersionByEntity;
			set
			{
				if (Filter.Current != null)
					Filter.Current.ActiveFileVersionByEntity = value;
			}
		}

		public PXAction<PMProjectFilesFilter> goToProject = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "")]
		public virtual void GoToProject()
		{
			ProjectAccountingService.NavigateToProjectScreen(Filter.Current.ProjectID);
		}

		public PXAction<PMProjectFilesFilter> linkTypeSelected = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "", Visible = false)]
		public virtual IEnumerable LinkTypeSelected(PXAdapter adapter)
		{
			if (Filter.Current == null)
				return adapter.Get();

			ActiveLinkedFileID = null;
			ActiveEntityID = null;
			ActiveFileVersionID = null;
			Filter.UpdateCurrent();
			Filter.Cache.IsDirty = false;

			var linkType = ProjectLinkTypes.Current?.TypeID;
			FeedFilter.Current.LinkType = linkType;
			FeedFilter.Current.LinkedDocumentNoteID = null;
			FeedFilter.UpdateCurrent();
			FeedFilter.Cache.IsDirty = false;

			ActiveLinkedFileByEntity.View.RequestRefresh();
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> downloadFileByEntity = null!;
		[PXButton]
		[PXUIField]
		public virtual void DownloadFileByEntity()
		{
			if (ActiveLinkedFileID.HasValue)
			{
				DownloadFile(ActiveLinkedFileID.Value);
			}
		}

		public PXAction<PMProjectFilesFilter> editActiveFileByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable EditActiveFileByEntity(PXAdapter adapter)
		{
			if (ActiveLinkedFileID.HasValue)
			{
				EditFile(ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> editFileByEntity = null!;
		[PXButton]
		[PXUIField]
		public virtual IEnumerable EditFileByEntity(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			EditFile(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> openLinkedEntityByEntity = null!;
		[PXButton]
		[PXUIField]
		public virtual void OpenLinkedEntityByEntity()
		{
			var noteID = LinkedFilesByEntity.Current?.LinkedDocumentNoteID;
			if (noteID == null)
				return;

			var helper = new EntityHelper(this);
			helper.NavigateToRow(noteID, PXRedirectHelper.WindowMode.New);
		}

		public PXAction<PMProjectFilesFilter> openLinkedEntityFromIDByEntity = null!;
		[PXButton]
		[PXUIField]
		public virtual IEnumerable OpenLinkedEntityFromIDByEntity(PXAdapter adapter)
		{
			var noteID = GetIDFromAdapter(adapter);
			var helper = new EntityHelper(this);
			helper.NavigateToRow(noteID, PXRedirectHelper.WindowMode.New);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> downloadFileFromIDByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable DownloadFileFromIDByEntity(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			throw new PXRedirectToFileException(fileID, true);
		}

		public PXAction<PMProjectFilesFilter> deleteActiveFileByEntity = null!;

		[PXUIField]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable DeleteActiveFileByEntity(PXAdapter adapter)
		{
			if (ActiveLinkedFileID.HasValue)
			{
				DeleteFile(ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> deleteFileByEntity = null!;

		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable DeleteFileByEntity(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			DeleteFile(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> setActiveFileByEntity = null!;
		[PXButton]
		[PXUIField]
		public virtual IEnumerable SetActiveFileByEntity(PXAdapter adapter)
		{
			if (Filter.Current == null)
				return adapter.Get();

			var (fileID, entityID, fileVersion) = GetActiveIDsFromAdapter(adapter);
			if (fileID == null || entityID == null || fileVersion == null)
				return adapter.Get();

			ActiveLinkedFileID = fileID;
			ActiveEntityID = entityID;
			ActiveFileVersionID = fileVersion;
			Filter.UpdateCurrent();
			Filter.Cache.IsDirty = false;
			ActiveLinkedFileByEntity.View.RequestRefresh();
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> uploadActiveFileRevisionByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable UploadActiveFileRevisionByEntity(PXAdapter adapter)
		{
			if (ActiveLinkedFileID.HasValue)
			{
				UploadFileRevision(ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> uploadFileRevisionByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable UploadFileRevisionByEntity(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			UploadFileRevision(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> setActiveVersionByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable SetActiveVersionByEntity(PXAdapter adapter)
		{
			if (Filter.Current == null)
				return adapter.Get();

			var fileVersion = GetVersionFromAdapter(adapter);
			if (fileVersion == null)
				return adapter.Get();

			ActiveFileVersionID = fileVersion;
			Filter.UpdateCurrent();
			Filter.Cache.IsDirty = false;
			ActiveLinkedFileByEntity.View.RequestRefresh();
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> uploadLinkedFileByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Upload File", Visible = false)]
		public virtual IEnumerable UploadLinkedFileByEntity(PXAdapter adapter)
		{
			var projectID = Filter.Current?.ProjectID;
			if (projectID == null)
				return adapter.Get();

			var noteID = GetIDFromAdapter(adapter);

			Note note = SelectFrom<Note>.Where<Note.noteID.IsEqual<P.AsGuid>>.View.Select(this, noteID);
			if (note == null)
				return adapter.Get();

			if (UploadLinkedFilePanel.AskExt() != WebDialogResult.OK)
				return adapter.Get();

			var fileInfo = PXContext.SessionTyped<PXSessionStatePXData>()
				.FileInfo["ProjectEntitiesEntry_UploadLinkedFilePanel"];
			if (fileInfo == null)
				return adapter.Get();

			PXLongOperation.StartOperation(this, () =>
			{
				var graph = CreateInstance(GraphHelper.GetType(note.GraphType));
				var entityHelper = new EntityHelper(graph);
				var row = entityHelper.GetEntityRow(note.NoteID);
				if (row == null)
					return;

				var primaryCache = graph.GetPrimaryCache();
				primaryCache!.Current = row;
				var uploader = new PMPackageUploader(graph, graph.GetPrimaryCache(), row);
				uploader.Start(fileInfo, null);
			});

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> linkActiveFileToEntityByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable LinkActiveFileToEntityByEntity(PXAdapter adapter)
		{
			if (ActiveLinkedFileID.HasValue)
			{
				LinkPopup.LinkFileToEntityFromPopup(ActiveLinkedFileID.Value, Filter.Current?.ProjectID);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> linkFileToEntityByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Link File to Document", Visible = false)]
		public virtual IEnumerable LinkFileToEntityByEntity(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			LinkPopup.LinkFileToEntityFromPopup(fileID, Filter.Current?.ProjectID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> unlinkActiveFileFromEntityByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable UnlinkActiveFileFromEntityByEntity(PXAdapter adapter)
		{
			if (ActiveLinkedFileByEntity.Current.LinkedDocumentNoteID.HasValue && ActiveLinkedFileByEntity.Current.FileID.HasValue)
			{
				UnlinkFileFromEntity(
					noteID: ActiveLinkedFileByEntity.Current.LinkedDocumentNoteID.Value,
					fileID: ActiveLinkedFileByEntity.Current.FileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> unlinkFileFromEntityByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Remove Link", Visible = false)]
		public virtual IEnumerable UnlinkFileFromEntityByEntity(PXAdapter adapter)
		{
			var ids = GetIDsFromAdapter(adapter);
			var noteID = ids[0];
			var fileID = ids[1];

			UnlinkFileFromEntity(noteID: noteID, fileID: fileID);

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> checkOutActiveFileByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable CheckOutActiveFileByEntity(PXAdapter adapter)
		{
			if (ActiveLinkedFileID.HasValue)
			{
				CheckOutFile(ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> checkOutFileByEntity = null!;
		[PXButton]
		[PXUIField(DisplayName = "Check Out File")]
		public virtual IEnumerable CheckOutFileByEntity(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			CheckOutFile(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> checkInActiveFileByEntity = null!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable CheckInActiveFileByEntity(PXAdapter adapter)
		{
			if (ActiveLinkedFileID.HasValue)
			{
				CheckInFile(ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> checkInFileByEntity = null!;
		[PXButton]
		[PXUIField(DisplayName = "Undo Check Out")]
		public virtual IEnumerable CheckInFileByEntity(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			CheckInFile(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> toggleFeedFilter = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "")]
		public virtual void ToggleFeedFilter()
		{
			var filter = FeedFilter.Current ?? new();
			filter.IsShown = filter.IsShown != true;
			FeedFilter.Update(filter);
			FeedFilter.Cache.IsDirty = false;
		}

		protected virtual void DownloadFile(Guid fileID)
		{
			throw new PXRedirectToFileException(fileID, true);
		}

		protected virtual void DeleteFile(Guid fileID)
		{
			UploadFile file = SelectFrom<UploadFile>.Where<UploadFile.fileID.IsEqual<P.AsGuid>>
				.View.ReadOnly.Select(this, fileID);
			var message = string.Format(Messages.DeleteFileConfirmation, file.ShortName);
			var result = Filter.Ask(
				Messages.DeleteFileHeader,
				message,
				MessageButtons.OKCancel,
				new Dictionary<WebDialogResult, string>
				{
					{ WebDialogResult.OK, Messages.DeleteButton },
					{ WebDialogResult.Cancel, Messages.CancelButton }
				});

			if (result != WebDialogResult.OK)
				return;

			UploadFileMaintenance.DeleteFile(fileID);
		}

		protected virtual void EditFile(Guid fileID)
		{
			var target = CreateInstance<WikiFileMaintenance>();
			target.Files.Current = SelectFrom<UploadFileWithIDSelector>
				.Where<UploadFileWithIDSelector.fileID.IsEqual<P.AsGuid>>
				.View.Select(target, fileID);
			ProjectAccountingService.NavigateToScreen(target);
		}

		protected virtual void UploadFileRevision(Guid fileID)
		{
			var projectID = Filter.Current?.ProjectID;
			if (projectID == null)
				return;

			if (UploadLinkedFilePanel.AskExt() != WebDialogResult.OK)
				return;

			var fileInfo = PXContext.SessionTyped<PXSessionStatePXData>()
				.FileInfo["ProjectEntitiesEntry_UploadLinkedFilePanel"];
			if (fileInfo == null)
				return;

			Actions.PressSave();

			PXLongOperation.StartOperation(this, () =>
			{
				var graph = CreateInstance<WikiFileMaintenance>();
				graph.Files.Current = SelectFrom<UploadFileWithIDSelector>
					.Where<UploadFileWithIDSelector.fileID.IsEqual<P.AsGuid>>
					.View.Select(graph, fileID);
				graph.NewRevision(fileInfo, fileInfo.CheckIn);
			});
		}

		private bool CanUnlinkFile(Guid fileID) =>
			SelectFrom<NoteDoc>
				.Where<NoteDoc.fileID.IsEqual<P.AsGuid>>
				.View
				.Select(this, fileID)
				.Count() > 1;

		protected virtual void UnlinkFileFromEntity(Guid noteID, Guid fileID)
		{
			var noteDoc = SelectFrom<NoteDoc>
				.Where<NoteDoc.fileID.IsEqual<P.AsGuid>
					.And<NoteDoc.noteID.IsEqual<P.AsGuid>>>
				.View
				.SelectSingleBound(
					this,
					null,
					fileID,
					noteID);

			if (noteDoc != null)
			{
				this.Caches<NoteDoc>().Delete(noteDoc);
			}

			UploadFileMaintenance.DeleteFileLink(fileID, noteID);
		}

		protected virtual void CheckOutFile(Guid fileID)
		{
			if (CheckoutComment.AskExt() != WebDialogResult.OK) return;

			var graph = CreateInstance<WikiFileMaintenance>();
			graph.Files.Current = SelectFrom<UploadFileWithIDSelector>
				.Where<UploadFileWithIDSelector.fileID.IsEqual<P.AsGuid>>
				.View.Select(graph, fileID);

			graph.GetExtension<WikiFileMaintenanceExtension>().CheckOutFile(CheckoutComment.Current.Comment ?? string.Empty);
			CheckoutComment.Current.Comment = string.Empty;

			FlushActiveLinkedFile();
		}

		protected virtual void CheckInFile(Guid fileID)
		{
			var graph = CreateInstance<WikiFileMaintenance>();
			graph.Files.Current = SelectFrom<UploadFileWithIDSelector>
				.Where<UploadFileWithIDSelector.fileID.IsEqual<P.AsGuid>>
				.View.Select(graph, fileID);

			graph.GetExtension<WikiFileMaintenanceExtension>().CheckInFile();

			FlushActiveLinkedFile();
		}

		protected virtual void FlushActiveLinkedFile()
		{
			ActiveLinkedFileByEntity.Cache.Clear();
			ActiveLinkedFileByEntity.Cache.ClearQueryCache();
			ActiveLinkedFileByEntity.View.RequestRefresh();
		}

		protected virtual Guid GetIDFromAdapter(PXAdapter? adapter)
			=> GetIDsFromAdapter(adapter).First();

		protected virtual Guid[] GetIDsFromAdapter(PXAdapter? adapter)
			=> adapter?.CommandArguments.Split(',').Select(Guid.Parse).ToArray() ?? Array.Empty<Guid>();

		protected virtual int? GetVersionFromAdapter(PXAdapter? adapter)
			=> !string.IsNullOrEmpty(adapter?.CommandArguments)
				&& int.TryParse(adapter!.CommandArguments, out var version)
				? version
				: null;

		protected virtual (Guid? ID, int? Version) GetIDAndVersionFromAdapter(PXAdapter? adapter)
		{
			if (string.IsNullOrEmpty(adapter?.CommandArguments))
				return (null, null);

			var split = adapter!.CommandArguments.Split(',');
			return split.Length == 2
					&& Guid.TryParse(split[0], out var id)
					&& int.TryParse(split[1], out var version)
				? (id, version)
				: (null, null);
		}

		protected virtual (Guid? FileID, Guid? EntityID, int? FileVersion) GetActiveIDsFromAdapter(PXAdapter? adapter)
		{
			if (string.IsNullOrEmpty(adapter?.CommandArguments))
				return (null, null, null);

			var split = adapter!.CommandArguments.Split(',');
			return split.Length == 3 && Guid.TryParse(split[0], out var fileID)
				&& Guid.TryParse(split[1], out var entityID) && int.TryParse(split[2], out var version)
				? (fileID, entityID, version)
				: (null, null, null);
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXCustomizeBaseAttribute(typeof(PXDefaultAttribute), nameof(PXDefaultAttribute.Constant), PMLinkTypeID.INAdjustment)]
		protected virtual void _(Events.CacheAttached<PMProjectFilesFeedFilter.linkType> _) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visibility), PXUIVisibility.Visible)]
		protected virtual void _(Events.CacheAttached<PMProjectEntityWithDescription.linkType> _) {}

		protected virtual void _(Events.FieldSelecting<PMProjectEntityWithDescription, PMProjectEntityWithDescription.linkedDocumentType> e)
		{
			var linkType = e.Row?.LinkType;
			var linkedDocumentType = e.Row?.LinkedDocumentType;
			if (string.IsNullOrEmpty(linkType) || string.IsNullOrEmpty(linkedDocumentType))
				return;

			var typeName = PMLinkTypeHelper.GetLinkedDocumentTypeName(linkType, linkedDocumentType!.Trim());
			if (!string.IsNullOrEmpty(typeName))
				e.ReturnValue = typeName;
		}
	}
}
