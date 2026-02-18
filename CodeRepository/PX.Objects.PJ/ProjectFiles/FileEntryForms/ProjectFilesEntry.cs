#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Archiver;
using PX.Common;
using PX.CS;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.Wiki.Tags;
using PX.Objects.CN.Common.Extensions;
using PX.Objects.Common;
using PX.Objects.PJ.ProjectFiles.FileEntryForms;
using PX.Objects.PM.ProjectFiles.ProjectEntities;
using PX.SM;

using PXResultByTag = PX.Data.PXResult<
	PX.Objects.PM.ProjectFiles.FileEntryForms.PMLinkedFile,
	PX.Data.NoteDoc,
	PX.Objects.PM.ProjectFiles.ProjectEntities.PMProjectEntity,
	PX.Data.Wiki.Tags.UploadFileTag,
	PX.Objects.PM.ProjectFiles.FileEntryForms.PMUploadFileTag,
	PX.SM.UploadFileRevisionNoData>;
using PXResultSetByTag = PX.Data.PXResultset<
	PX.Objects.PM.ProjectFiles.FileEntryForms.PMLinkedFile,
	PX.Data.NoteDoc,
	PX.Objects.PM.ProjectFiles.ProjectEntities.PMProjectEntity,
	PX.Data.Wiki.Tags.UploadFileTag,
	PX.Objects.PM.ProjectFiles.FileEntryForms.PMUploadFileTag,
	PX.SM.UploadFileRevisionNoData>;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	public class ProjectFilesEntry : PXGraph<ProjectFilesEntry>, ICaptionable
	{
		public ProjectFilesPathHelper FilePathHelper => GetExtension<ProjectFilesPathHelper>();

		public ProjectFilesEntryLinkPopup LinkPopup => GetExtension<ProjectFilesEntryLinkPopup>();

		public ProjectFilesEntryPreview Preview => GetExtension<ProjectFilesEntryPreview>();

		public PXFilter<PMProjectFilesFilter> Filter = default!;

		public PXFilter<PMProjectFilesFeedFilter> FeedFilter = default!;

		public PXSelect<PMProjectFilesFilter> UploadLinkedFilePanel = default!;

		public SelectFrom<PMProject>
			.Where<PMProject.contractID.IsEqual<PMProjectFilesFilter.projectID.FromCurrent>>
			.View Project = default!;

		public ProjectFilesEntry()
		{
			InitializeUdf<PMLinkedFile>();

			PXStringListAttribute.SetList<PMProjectFilesFeedFilter.linkType>(FeedFilter.Cache, null,
				PMLinkTypeHelper.GetLinkTypeWithAllSelectorList());

			PXStringListAttribute.SetList<PMProjectEntityWithDescription.linkType>(
				this.Caches<PMProjectEntityWithDescription>(), null, PMLinkTypeHelper.GetLinkTypeSelectorList());
		}

		protected virtual void InitializeUdf<TTable>() where TTable : PXBqlTable, IBqlTable
		{
			var cache = Caches[typeof(TTable)];
			if (cache == null)
				return;

			foreach (var udf in cache.Fields.Where(name => name.StartsWith(KeyValueHelper.AttributePrefix)))
			{
				PXUIFieldAttribute.SetVisibility(cache, udf, PXUIVisibility.Dynamic);
			}
		}

		public PXSave<PMProjectFilesFilter> Save = default!;
		public PXCancel<PMProjectFilesFilter> Cancel = default!;

		public virtual string Caption()
		{
			var project = Project.Current;
			return project != null
				? $"Project {project.ContractCD} - {project.Description}"
				: string.Empty;
		}

		public virtual PXResult<PMLinkedFile, UploadFileRevisionNoData?> InitLinkedFile(
			PMLinkedFile? linkedFile,
			PMProjectEntity? entity,
			UploadFileRevisionNoData? fileRevision)
		{
			linkedFile ??= new PMLinkedFile();
			linkedFile.Initialized = true;
			linkedFile.ImageUrl = null;

			linkedFile.CheckOutEnabled = CheckTagAccess(linkedFile, TagAccessLevel.CreateVersion)
				&& !linkedFile.CheckedOutBy.HasValue;

			linkedFile.CheckInEnabled = CheckTagAccess(linkedFile, TagAccessLevel.CreateVersion)
				&& linkedFile.CheckedOutBy.HasValue;

			linkedFile.CreateNewVersionEnabled = CheckTagAccess(linkedFile, TagAccessLevel.CreateVersion);

			linkedFile.LinkToEntityEnabled = CheckTagAccess(linkedFile, TagAccessLevel.Upload);

			linkedFile.UnlinkFromEntityEnabled = CheckTagAccess(linkedFile, TagAccessLevel.Delete)
				&& linkedFile.FileID.HasValue && CanUnlinkFile(linkedFile.FileID.Value);

			linkedFile.DeleteFileEnabled = CheckTagAccess(linkedFile, TagAccessLevel.Delete);

			if (!string.IsNullOrEmpty(linkedFile.ShortName))
			{
				linkedFile.FileType = this.FilePathHelper.GetFileIcon(linkedFile.ShortName);
				if (linkedFile.FileID != null)
				{
					linkedFile.ImageUrl = this.FilePathHelper.GetImageUrl(
						linkedFile.FileID.Value,
						linkedFile.ShortName,
						fileRevision?.FileRevisionID);
				}
			}

			if (entity != null)
			{
				linkedFile.LinkType = entity.LinkType;
				linkedFile.LinkedDocumentType = entity.LinkedDocumentType;
				linkedFile.LinkedDocumentNoteID = entity.LinkedDocumentNoteID;
				linkedFile.LinkedDocumentNumber = entity.LinkedDocumentNoteID;
			}

			linkedFile.Version = PXMessages.LocalizeFormat(Messages.VersionFormat, fileRevision?.FileRevisionID);
			linkedFile.CreationDate = fileRevision?.CreatedDateTime != null
				? PXMessages.LocalizeFormat(Messages.CreationDateFormat, fileRevision.CreatedDateTime)
				: string.Empty;

			return new(linkedFile, fileRevision);
		}

		protected virtual string GetLikePattern(string? toFind) => string.IsNullOrEmpty(toFind) ? "%" : $"%{toFind}%";

		protected virtual bool CheckTagAccess(PMLinkedFile linkedFile, short accessLevel)
			=> linkedFile.TagIDs.Length > 0
				? linkedFile.TagIDs.Any(id => TagsSlot.HasAccessToTag(id, accessLevel))
				: TagsSlot.HasAccessToTag(CommonTags.UntaggedID, accessLevel);

		protected virtual void _(Events.RowSelected<PMProjectFilesFilter> e)
		{
			var filter = e.Row;
			if (filter == null)
				return;

			var isEnabled = filter.ProjectID != null;
			LinkedFilesByTag.AllowDelete = false;
			LinkedFilesByTag.AllowInsert = false;
			LinkedFilesByTag.AllowUpdate = isEnabled;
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

		protected virtual Guid GetIDFromAdapter(PXAdapter? adapter)
			=> GetIDsFromAdapter(adapter).First();

		protected virtual Guid[] GetIDsFromAdapter(PXAdapter? adapter)
			=> adapter?.CommandArguments.Split(',').Select(Guid.Parse).ToArray() ?? Array.Empty<Guid>();

		protected virtual int? GetVersionFromAdapter(PXAdapter? adapter)
			=> !string.IsNullOrEmpty(adapter?.CommandArguments)
				&& int.TryParse(adapter!.CommandArguments, out var version)
				? version : null;

		protected virtual (Guid? ID, int? Version) GetIDAndVersionFromAdapter(PXAdapter? adapter)
		{
			if (string.IsNullOrEmpty(adapter?.CommandArguments))
				return (null, null);

			var split = adapter!.CommandArguments.Split(',');
			return split?.Length == 2
				&& Guid.TryParse(split[0], out var id)
				&& int.TryParse(split[1], out var version)
				? (id, version) : (null, null);
		}

		protected virtual void DownloadFile()
		{
			if (ActiveLinkedFileID.HasValue)
				throw new PXRedirectToFileException(ActiveLinkedFileID.Value, true);
		}

		protected virtual IEnumerable DownloadFileFromID(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			throw new PXRedirectToFileException(fileID, true);
		}

		protected virtual IEnumerable DeleteActiveFile(PXAdapter adapter)
		{
			if (ActiveLinkedFileID.HasValue)
			{
				DeleteFiles(ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		protected virtual IEnumerable DeleteFile(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			DeleteFiles(fileID);
			return adapter.Get();
		}

		public void DeleteFiles(params Guid[] fileIDs)
		{
			var message = string.Empty;
			if (fileIDs.Length == 1)
			{
				UploadFile file = SelectFrom<UploadFile>.Where<UploadFile.fileID.IsEqual<P.AsGuid>>
					.View.ReadOnly.Select(this, fileIDs[0]);
				message = string.Format(Messages.DeleteFileConfirmation, file.ShortName);
			}
			else
			{
				message = Messages.DeleteFilesConfirmation;
			}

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

			PXLongOperation.StartOperation(this, () =>
			{
				foreach (var fileID in fileIDs)
				{
					UploadFileMaintenance.DeleteFile(fileID);
				}
			});
		}

		public void EditFile(Guid fileID)
		{
			var target = CreateInstance<WikiFileMaintenance>();
			target.Files.Current = SelectFrom<UploadFileWithIDSelector>
				.Where<UploadFileWithIDSelector.fileID.IsEqual<P.AsGuid>>
				.View.Select(target, fileID);
			RedirectToGraph(target);
		}

		protected virtual void OpenLinkedEntity()
		{
			var noteID = LinkedFilesByTag.Current?.LinkedDocumentNoteID;
			if (noteID == null)
				return;

			var helper = new EntityHelper(this);
			helper.NavigateToRow(noteID, PXRedirectHelper.WindowMode.New);
		}

		protected virtual IEnumerable OpenLinkedEntityFromID(PXAdapter adapter)
		{
			var noteID = GetIDFromAdapter(adapter);
			if (noteID == null)
				return adapter.Get();

			var helper = new EntityHelper(this);
			helper.NavigateToRow(noteID, FeedFilter.Current?.IsHeaderShown == true
				? PXRedirectHelper.WindowMode.New
				: PXRedirectHelper.WindowMode.Popup);
			return adapter.Get();
		}

		protected virtual void SetActiveFile(Guid fileID, int fileVersion)
		{
			ActiveLinkedFileID = fileID;
			ActiveFileVersionID = fileVersion;
			Filter.UpdateCurrent();
			Filter.Cache.IsDirty = false;
			Preview.RequestRefresh();
		}

		protected virtual void ResetActiveFile()
		{
			if (Filter.Current == null)
				return;

			ActiveLinkedFileID = null;
			ActiveFileVersionID = null;
			Filter.UpdateCurrent();
			Filter.Cache.IsDirty = false;
			Preview.RequestRefresh();
		}

		protected virtual IEnumerable SetActiveVersion(PXAdapter adapter)
		{
			if (Filter.Current == null)
				return adapter.Get();

			var fileVersion = GetVersionFromAdapter(adapter);
			if (fileVersion == null)
				return adapter.Get();

			ActiveFileVersionID = fileVersion;
			Filter.UpdateCurrent();
			Filter.Cache.IsDirty = false;
			Preview.RequestRefresh();
			return adapter.Get();
		}

		public void UploadFileRevision(Guid fileID)
		{
			var projectID = Filter.Current?.ProjectID;
			if (projectID == null)
				return;

			if (UploadLinkedFilePanel.AskExt() != WebDialogResult.OK)
				return;

			var fileInfo = PXContext.SessionTyped<PXSessionStatePXData>().FileInfo["ProjectFilesEntry_UploadLinkedFilePanel"];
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

		protected virtual bool CanUnlinkFile(Guid fileID) =>
			SelectFrom<NoteDoc>
				.Where<NoteDoc.fileID.IsEqual<P.AsGuid>>
				.View
				.Select(this, fileID)
				.Count() > 1;

		public void UnlinkFileFromEntity(Guid noteID, Guid fileID)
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

		public PXFilter<WikiFileMaintenance.CheckOutComment> CheckoutComment = default!;

		public void CheckOutFile(Guid fileID)
		{
			if (CheckoutComment.AskExt() != WebDialogResult.OK) return;

			var graph = PXGraph.CreateInstance<WikiFileMaintenance>();
			graph.Files.Current = SelectFrom<UploadFileWithIDSelector>
				.Where<UploadFileWithIDSelector.fileID.IsEqual<P.AsGuid>>
				.View.Select(graph, fileID);

			graph.GetExtension<WikiFileMaintenanceExtension>().CheckOutFile(CheckoutComment.Current.Comment ?? string.Empty);
			CheckoutComment.Current.Comment = string.Empty;

			Preview.FlushActiveLinkedFile();
		}

		public void CheckInFile(Guid fileID)
		{
			var graph = PXGraph.CreateInstance<WikiFileMaintenance>();
			graph.Files.Current = SelectFrom<UploadFileWithIDSelector>
				.Where<UploadFileWithIDSelector.fileID.IsEqual<P.AsGuid>>
				.View.Select(graph, fileID);

			graph.GetExtension<WikiFileMaintenanceExtension>().CheckInFile();

			Preview.FlushActiveLinkedFile();
		}

		public virtual Guid? ActiveLinkedFileID
		{
			get => Filter.Current?.ActiveFileIDByTag;
			set
			{
				if (Filter.Current != null)
					Filter.Current.ActiveFileIDByTag = value;
			}
		}

		protected virtual int? ActiveFileVersionID
		{
			get => Filter.Current?.ActiveFileVersionByTag;
			set
			{
				if (Filter.Current != null)
					Filter.Current.ActiveFileVersionByTag = value;
			}
		}

		public SelectFrom<Tag>.OrderBy<Tag.tagCD.Asc>.View ProjectTags = default!;

		protected virtual IEnumerable projectTags([PXGuid] Guid? tagID)
		{
			var accessRightsMap = TagsSlot.GetTagsAccessForUser(PXContext.PXIdentity.AuthUser);
			var hasVisibleTags = false;
			foreach (var pair in accessRightsMap)
			{
				if (CommonTags.IsTagCommon(pair.Key))
					continue;

				if (TagAccessLevel.HasAccess(pair.Value, TagAccessLevel.View))
				{
					hasVisibleTags = true;
					break;
				}
			}

			if (tagID == null)
			{
				yield return CommonTags.AllFiles;

				if (hasVisibleTags)
				{
					yield return CommonTags.AllTags;
				}

				if (hasVisibleTags && TagsSlot.CanViewTag(CommonTags.UntaggedID, accessRightsMap))
				{
					yield return CommonTags.Untagged;
				}

				yield break;
			}

			foreach (Tag tag
				in SelectFrom<Tag>.Where<Tag.parentTagID.IsEqual<P.AsGuid>>.View.ReadOnly.Select(this, tagID))
			{
				var id = tag.TagID;
				if (id != null && TagsSlot.CanViewTag(id.Value, accessRightsMap))
				{
					yield return tag;
				}
			}

			if (tagID != CommonTags.AllTagsID)
				yield break;

			var allInvisibleTags = TagsSlot.GetChildren(CommonTags.AllTagsID)
				.Where(id => !TagsSlot.CanViewTag(id, accessRightsMap))
				.ToArray();

			if (allInvisibleTags.Length == 0)
				yield break;

			foreach (Tag tag
				in SelectFrom<Tag>.Where<Tag.parentTagID.IsIn<P.AsGuid>>.View.ReadOnly.Select(this, allInvisibleTags.ToArray()))
			{
				var id = tag.TagID;
				if (id != null && TagsSlot.CanViewTag(id.Value, accessRightsMap))
				{
					tag.ParentTagID = CommonTags.AllTagsID;
					yield return tag;
				}
			}
		}

		[PXFilterable]
		public SelectFrom<PMLinkedFile>.OrderBy<PMLinkedFile.createdDateTime.Desc>.View LinkedFilesByTag = default!;

		protected virtual IEnumerable linkedFilesByTag()
		{
			var projectID = Filter.Current?.ProjectID;
			if (projectID == null)
				yield break;

			var tagID = ProjectTags.Current?.TagID;
			if (tagID == null)
				yield break;

			var updatedFileMap = this.Caches<PMLinkedFile>().Rows.Updated.ToDictionary(f => f.FileID, f => f);

			var accessRightsMap = TagsSlot.GetTagsAccessForUser(PXContext.PXIdentity.AuthUser);
			var resultSet = tagID switch
			{
				var tid when tid == CommonTags.UntaggedID => GetResultSetForUntagged(projectID.Value, accessRightsMap),
				var tid when tid == CommonTags.AllTagsID => GetResultSetForAllTags(projectID.Value, accessRightsMap),
				var tid when tid == CommonTags.AllFilesID => GetResultSetForAllFiles(projectID.Value, accessRightsMap),
				_ => GetResultSetForSingleTag(tagID.Value, projectID.Value)
			};

			foreach (PXResultByTag result in resultSet)
			{
				var (linkedFile, _, entity, _, _, fileRevision) = result;
				if (updatedFileMap.TryGetValue(linkedFile.FileID, out var file))
				{
					linkedFile = file;
				}
				yield return InitLinkedFile(linkedFile, entity, fileRevision);
			}
		}

		protected virtual PXResultSetByTag GetResultSetForUntagged(int projectID, IDictionary<Guid, short> accessRightsMap)
			=> TagsSlot.CanViewTag(CommonTags.UntaggedID, accessRightsMap)
				? SelectFrom<PMLinkedFile>
					.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<PMLinkedFile.fileID>>
					.InnerJoin<PMProjectEntity>.On<PMProjectEntity.linkedDocumentNoteID.IsEqual<NoteDoc.noteID>>
					.LeftJoin<UploadFileTag>.On<UploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
					.LeftJoin<PMUploadFileTag>.On<PMUploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
					.InnerJoin<UploadFileRevisionNoData>.On<
						UploadFileRevisionNoData.fileID.IsEqual<PMLinkedFile.fileID>
						.And<UploadFileRevisionNoData.fileRevisionID.IsEqual<PMLinkedFile.lastRevisionID>>>
					.Where<PMProjectEntity.projectID.IsEqual<P.AsInt>
						.And<UploadFileTag.tagID.IsNull>
						.And<PMUploadFileTag.tagID.IsNull>
						.And<Brackets<
							PMProjectFilesFeedFilter.fileName.FromCurrent.IsNull
							.Or<PMLinkedFile.name.IsLike<P.AsString>>>>
						.And<Brackets<
							PMProjectFilesFeedFilter.linkType.FromCurrent.IsNull
							.Or<PMProjectFilesFeedFilter.linkType.FromCurrent.IsEqual<PMLinkTypeID.all>>
							.Or<PMProjectEntity.linkType.IsEqual<PMProjectFilesFeedFilter.linkType.FromCurrent>>>>
						.And<Brackets<
							PMProjectFilesFeedFilter.showMyFilesOnly.FromCurrent.IsEqual<False>
							.Or<PMLinkedFile.createdByID.IsEqual<AccessInfo.userID.FromCurrent>>>>
						.And<Brackets<
							PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent.IsNull
							.Or<PMProjectEntity.linkedDocumentNoteID.IsEqual<PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent>>>>>
					.AggregateTo<GroupBy<PMLinkedFile.fileID>>
					.OrderBy<PMLinkedFile.createdDateTime.Desc>
					.View.Select<PXResultSetByTag>(this, projectID, GetLikePattern(FeedFilter.Current?.FileName))
				: new PXResultSetByTag();

		protected virtual PXResultSetByTag GetResultSetForAllTags(int projectID, IDictionary<Guid, short> accessRightsMap)
		{
			var nestedTags = TagsSlot
				.GetChildren(CommonTags.AllTagsID)
				.Where(childID => TagsSlot.CanViewTag(childID, accessRightsMap))
				.ToArray();

			return SelectFrom<PMLinkedFile>
				.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<PMProjectEntity>.On<PMProjectEntity.linkedDocumentNoteID.IsEqual<NoteDoc.noteID>>
				.InnerJoin<UploadFileTag>.On<UploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<PMUploadFileTag>.On<PMUploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<UploadFileRevisionNoData>.On<
					UploadFileRevisionNoData.fileID.IsEqual<PMLinkedFile.fileID>
					.And<UploadFileRevisionNoData.fileRevisionID.IsEqual<PMLinkedFile.lastRevisionID>>>
				.Where<PMProjectEntity.projectID.IsEqual<P.AsInt>
					.And<UploadFileTag.tagID.IsIn<P.AsGuid>>
					.And<Brackets<
						PMProjectFilesFeedFilter.fileName.FromCurrent.IsNull
						.Or<PMLinkedFile.name.IsLike<P.AsString>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.linkType.FromCurrent.IsNull
						.Or<PMProjectFilesFeedFilter.linkType.FromCurrent.IsEqual<PMLinkTypeID.all>>
						.Or<PMProjectEntity.linkType.IsEqual<PMProjectFilesFeedFilter.linkType.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent.IsNull
						.Or<PMProjectEntity.linkedDocumentNoteID.IsEqual<PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.showMyFilesOnly.FromCurrent.IsEqual<False>
						.Or<PMLinkedFile.createdByID.IsEqual<AccessInfo.userID.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.tag.FromCurrent.IsNull
						.Or<PMUploadFileTag.tagID.IsEqual<PMProjectFilesFeedFilter.tag.FromCurrent>>>>>
				.AggregateTo<GroupBy<PMLinkedFile.fileID>>
				.OrderBy<PMLinkedFile.createdDateTime.Desc>
				.View.Select<PXResultSetByTag>(
					this, projectID, nestedTags, GetLikePattern(FeedFilter.Current?.FileName));
		}

		protected virtual PXResultSetByTag GetResultSetForAllFiles(int projectID, IDictionary<Guid, short> accessRightsMap)
		{
			if (!TagsSlot.CanViewTag(CommonTags.UntaggedID, accessRightsMap))
				return GetResultSetForAllTags(projectID, accessRightsMap);

			var nestedTags = TagsSlot
				.GetChildren(CommonTags.AllTagsID)
				.Where(childID => TagsSlot.CanViewTag(childID, accessRightsMap))
				.ToArray();

			return SelectFrom<PMLinkedFile>
				.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<PMProjectEntity>.On<PMProjectEntity.linkedDocumentNoteID.IsEqual<NoteDoc.noteID>>
				.LeftJoin<UploadFileTag>.On<UploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
				.LeftJoin<PMUploadFileTag>.On<PMUploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<UploadFileRevisionNoData>.On<
					UploadFileRevisionNoData.fileID.IsEqual<PMLinkedFile.fileID>
					.And<UploadFileRevisionNoData.fileRevisionID.IsEqual<PMLinkedFile.lastRevisionID>>>
				.Where<PMProjectEntity.projectID.IsEqual<P.AsInt>
					.And<Brackets<
						UploadFileTag.tagID.IsNull
						.Or<UploadFileTag.tagID.IsIn<P.AsGuid>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.fileName.FromCurrent.IsNull
						.Or<PMLinkedFile.name.IsLike<P.AsString>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.linkType.FromCurrent.IsNull
						.Or<PMProjectFilesFeedFilter.linkType.FromCurrent.IsEqual<PMLinkTypeID.all>>
						.Or<PMProjectEntity.linkType.IsEqual<PMProjectFilesFeedFilter.linkType.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent.IsNull
						.Or<PMProjectEntity.linkedDocumentNoteID.IsEqual<PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.showMyFilesOnly.FromCurrent.IsEqual<False>
						.Or<PMLinkedFile.createdByID.IsEqual<AccessInfo.userID.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.tag.FromCurrent.IsNull
						.Or<PMUploadFileTag.tagID.IsEqual<PMProjectFilesFeedFilter.tag.FromCurrent>>>>>
				.AggregateTo<GroupBy<PMLinkedFile.fileID>>
				.OrderBy<PMLinkedFile.createdDateTime.Desc>
				.View.Select<PXResultSetByTag>(
					this, projectID, nestedTags, GetLikePattern(FeedFilter.Current?.FileName));
		}

		protected virtual PXResultSetByTag GetResultSetForSingleTag(Guid tagID, int projectID)
			=> SelectFrom<PMLinkedFile>
				.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<PMProjectEntity>.On<PMProjectEntity.linkedDocumentNoteID.IsEqual<NoteDoc.noteID>>
				.InnerJoin<UploadFileTag>.On<UploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<PMUploadFileTag>.On<PMUploadFileTag.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<UploadFileRevisionNoData>.On<
					UploadFileRevisionNoData.fileID.IsEqual<PMLinkedFile.fileID>
					.And<UploadFileRevisionNoData.fileRevisionID.IsEqual<PMLinkedFile.lastRevisionID>>>
				.Where<PMProjectEntity.projectID.IsEqual<P.AsInt>
					.And<UploadFileTag.tagID.IsEqual<P.AsGuid>>
					.And<Brackets<
						PMProjectFilesFeedFilter.fileName.FromCurrent.IsNull
						.Or<PMLinkedFile.name.IsLike<P.AsString>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.linkType.FromCurrent.IsNull
						.Or<PMProjectFilesFeedFilter.linkType.FromCurrent.IsEqual<PMLinkTypeID.all>>
						.Or<PMProjectEntity.linkType.IsEqual<PMProjectFilesFeedFilter.linkType.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent.IsNull
						.Or<PMProjectEntity.linkedDocumentNoteID.IsEqual<PMProjectFilesFeedFilter.linkedDocumentNoteID.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.showMyFilesOnly.FromCurrent.IsEqual<False>
						.Or<PMLinkedFile.createdByID.IsEqual<AccessInfo.userID.FromCurrent>>>>
					.And<Brackets<
						PMProjectFilesFeedFilter.tag.FromCurrent.IsNull
						.Or<PMUploadFileTag.tagID.IsEqual<PMProjectFilesFeedFilter.tag.FromCurrent>>>>>
				.AggregateTo<GroupBy<PMLinkedFile.fileID>>
				.View.Select<PXResultSetByTag>(
					this, projectID, tagID, GetLikePattern(FeedFilter.Current?.FileName));

		public SelectFrom<PMProjectEntity>
			.InnerJoin<NoteDoc>
				.On<NoteDoc.noteID.IsEqual<PMProjectEntity.linkedDocumentNoteID>>
			.Where<
				PMProjectEntity.projectID.IsEqual<PMProjectFilesFilter.projectID.FromCurrent>
				.And<NoteDoc.fileID.IsEqual<PMProjectFilesFilter.activeFileIDByTag.FromCurrent>>>
			.OrderBy<PMProjectEntity.linkedDocumentType.Asc, PMProjectEntity.linkedDocumentNoteID.Asc>
			.View ActiveFileLinkedEntitiesByTag = default!;

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[SingleTagSelector(hasSubstitute: true, IncludeAllTags = true, IgnoreAccessRights = true)]
		protected virtual void _(Events.CacheAttached<Tag.parentTagID> e) {}

		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Project Status")]
		protected virtual void _(Events.CacheAttached<PMProject.status> e) {}

		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Project Start Date")]
		protected virtual void _(Events.CacheAttached<PMProject.startDate> e) {}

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

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), true)]
		[PXCustomizeBaseAttribute(typeof(TagsSelectorAttribute), nameof(TagsSelectorAttribute.IsActive), true)]
		[PXCustomizeBaseAttribute(typeof(TagsSelectorAttribute), nameof(TagsSelectorAttribute.AllowTagsCreation), true)]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.tags> _) {}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDependsOnFields(typeof(PMLinkedFileVersion.size))]
		[PMReadableSize(typeof(PMLinkedFileVersion.size))]
		protected virtual void _(Events.CacheAttached<PMLinkedFileVersion.readableSize> _) {}

		protected virtual void _(Events.RowSelected<Tag> e)
		{
			if (e.Row == null)
				return;

			if (Filter.Current?.ProjectID == null)
			{
				uploadLinkedFilesByTag.SetEnabled(false);
				return;
			}

			var tagID = ProjectTags.Current?.TagID ?? CommonTags.AllTagsID;
			if (tagID == CommonTags.AllTagsID)
			{
				uploadLinkedFilesByTag.SetEnabled(false);
				return;
			}

			if (tagID == CommonTags.AllFilesID)
				tagID = CommonTags.UntaggedID;

			uploadLinkedFilesByTag.SetEnabled(TagsSlot.HasAccessToTag(tagID, TagAccessLevel.Upload));
		}

		protected virtual void _(Events.RowSelected<PMLinkedFile> e)
		{
			var isEnabled = e.Row?.FileID != null;
			downloadFileByTag.SetEnabled(isEnabled);
			editFileByTag.SetEnabled(isEnabled);
			openLinkedEntityByTag.SetEnabled(isEnabled);
			openLinkedEntityFromIDByTag.SetEnabled(isEnabled);

			var checkoutVisible = e.Row?.CheckedOutBy.HasValue ?? false;

			PXUIFieldAttribute.SetVisible<PMLinkedFile.checkedOutBy>(
				e.Cache,
				e.Row,
				checkoutVisible);

			PXUIFieldAttribute.SetVisible<PMLinkedFile.checkedOutComment>(
				e.Cache,
				e.Row,
				checkoutVisible);

			var editShortNameEnabled = e.Row != null && CheckTagAccess(e.Row, TagAccessLevel.CreateVersion);

			PXUIFieldAttribute.SetEnabled<PMLinkedFile.shortName>(
				e.Cache,
				e.Row,
				editShortNameEnabled);

			var editTagsEnabled = HasUploadAccess(e.Row?.TagIDs);
			PXUIFieldAttribute.SetEnabled<PMLinkedFile.tags>(e.Cache, e.Row, editTagsEnabled);

			SetupCheckedFilesActions();
		}

		protected virtual void SetupCheckedFilesActions()
		{
			var hasCheckedFiles = this.Caches<PMLinkedFile>().Rows
				.Updated.Any(f => f.IsChecked.GetValueOrDefault());

			downloadAllFiles.SetVisible(!hasCheckedFiles);
			downloadCheckedFiles.SetVisible(hasCheckedFiles);

			var tagID = ProjectTags.Current?.TagID;
			deleteCheckedFiles.SetVisible(tagID != null
				&& tagID != CommonTags.AllFilesID && tagID != CommonTags.AllTagsID
				&& TagsSlot.HasAccessToTag(tagID, TagAccessLevel.Delete));
			deleteCheckedFiles.SetEnabled(hasCheckedFiles);
		}

		protected virtual bool HasUploadAccess(Guid[]? tagIDs)
		{
			if (tagIDs == null || tagIDs.Length == 0)
			{
				return TagsSlot.HasAccessToTag(CommonTags.UntaggedID, TagAccessLevel.Upload);
			}

			foreach (var tagID in tagIDs)
			{
				if (TagsSlot.HasAccessToTag(tagID, TagAccessLevel.Upload))
					return true;
			}

			return false;
		}

		private bool _isDirtyLinkedFilesByTag;

		protected virtual void _(Events.RowUpdating<PMLinkedFile> e)
		{
			if (e.Row != null)
			{
				_isDirtyLinkedFilesByTag = LinkedFilesByTag.Cache.IsDirty;
			}
		}

		protected virtual void _(Events.RowUpdated<PMLinkedFile> e)
		{
			if (e.OldRow == null || e.Row == null
				|| e.OldRow.IsChecked.GetValueOrDefault() == e.Row.IsChecked.GetValueOrDefault())
				return;

			LinkedFilesByTag.Cache.IsDirty = _isDirtyLinkedFilesByTag;

			if (string.IsNullOrEmpty(e.Row.Version) && e.Row.LastRevisionID != null)
			{
				UploadFileRevisionNoData revision = SelectFrom<UploadFileRevisionNoData>
					.Where<UploadFileRevisionNoData.fileID.IsEqual<P.AsGuid>
						.And<UploadFileRevisionNoData.fileRevisionID.IsEqual<P.AsInt>>>
					.View.ReadOnly.Select(this, e.Row.FileID, e.Row.LastRevisionID);
				InitLinkedFile(e.Row, null, revision);
			}

			Guid? fileID = null;
			int? fileVersion = null;
			foreach (var file in this.Caches<PMLinkedFile>().Rows.Updated)
			{
				if (!file.IsChecked.GetValueOrDefault())
					continue;

				if (fileID == null)
				{
					fileID = file.FileID;
					fileVersion = file.LastRevisionID;
				}
				else
				{
					fileID = null;
					fileVersion = null;
					break;
				}
			}

			if (fileID == ActiveLinkedFileID)
				return;

			if (fileID != null)
			{
				SetActiveFile(fileID.Value, fileVersion!.Value);
			}
			else
			{
				ResetActiveFile();
			}
		}

		protected virtual void _(Events.RowUpdated<PMProjectFilesFeedFilter> e)
		{
			if (e.OldRow != null && e.Row != null
				&& (e.OldRow.LinkType != e.Row.LinkType
					|| e.OldRow.LinkedDocumentNoteID != e.Row.LinkedDocumentNoteID
					|| e.OldRow.FileName != e.Row.FileName
					|| e.OldRow.Tag != e.Row.Tag
					|| e.OldRow.ShowMyFilesOnly != e.Row.ShowMyFilesOnly))
			{
				ResetCheckedFiles();
			}
		}

		protected virtual void ResetCheckedFiles()
		{
			var isDirty = LinkedFilesByTag.Cache.IsDirty;
			foreach (var file in this.Caches<PMLinkedFile>().Rows.Updated.Where(f => f.IsChecked.GetValueOrDefault()))
			{
				file.IsChecked = false;
				LinkedFilesByTag.Cache.Update(file);
			}
			LinkedFilesByTag.Cache.IsDirty = isDirty;
		}

		public PXAction<PMProjectFilesFilter> goToProject = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "")]
		public virtual void GoToProject()
		{
			var graph = CreateInstance<ProjectEntry>();
			graph.Project.Current = PMProject.PK.Find(graph, Filter.Current.ProjectID);
			RedirectToGraph(graph);
		}

		protected virtual void RedirectToGraph(PXGraph graph)
		{
			if (FeedFilter.Current?.IsHeaderShown == true)
				throw new PXRedirectRequiredException(graph, string.Empty)
				{
					Mode = PXBaseRedirectException.WindowMode.New
				};
			else
				throw new PXPopupRedirectException(graph, string.Empty);
		}

		public PXAction<PMProjectFilesFilter> projectTagSelected = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "", Visible = false)]
		public virtual IEnumerable ProjectTagSelected(PXAdapter adapter)
		{
			ResetActiveFile();
			ResetCheckedFiles();
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> downloadFileByTag = default!;
		[PXButton]
		[PXUIField]
		public virtual void DownloadFileByTag() => DownloadFile();

		public PXAction<PMProjectFilesFilter> downloadCheckedFiles = default!;
		[PXButton]
		[PXUIField(DisplayName = "Download", Visible = false)]
		public virtual void DownloadCheckedFiles()
		{
			var checkedFiles = LinkedFilesByTag
				.Cache
				.Updated
				.Cast<PMLinkedFile>()
				.Where(f => (f.IsChecked ?? false) && f.FileID.HasValue)
				.Select(f => f.FileID!.Value)
				.ToArray();

			DownloadFiles(checkedFiles);
		}

		public PXAction<PMProjectFilesFilter> downloadAllFiles = default!;
		[PXButton]
		[PXUIField(DisplayName = "Download All")]
		public virtual void DownloadAllFiles()
		{
			var allFiles = LinkedFilesByTag
				.Select()
				.RowCast<PMLinkedFile>()
				.Where(f => f.FileID.HasValue)
				.Select(f => f.FileID!.Value)
				.ToArray();

			if (allFiles.Length == 0)
				throw new PXException(Messages.FileListIsEmpty);

			DownloadFiles(allFiles);
		}

		private void DownloadFiles(IList<Guid> fileIDs)
		{
			if (fileIDs.Count == 0)
				return;

			if (fileIDs.Count == 1)
			{
				throw new PXRedirectToFileException(fileIDs.Single(), true);
			}

			using var memoryStream = new System.IO.MemoryStream();
			using (var zipArchive = new ZipArchiveWrapper(memoryStream))
			{
				AddDocumentFilesToZipArchive(zipArchive, fileIDs);
			}

			var archiveName = $"{ProjectTags.Current.TagCD} {DateTime.Now:yyyy-MM-dd_HH-mm}.zip";
			var archive = new FileInfo(archiveName, null, memoryStream.ToArray());
			throw new PXRedirectToFileException(archive, true);
		}

		private static void AddDocumentFilesToZipArchive(ZipArchiveWrapper zipArchive, IEnumerable<Guid> fileIds)
		{
			var graph = CreateInstance<UploadFileMaintenance>();
			foreach (var file in fileIds.Select(fileId => graph.GetFile(fileId)))
			{
				zipArchive[file.Name] = file.BinData;
			}
		}

		public PXAction<PMProjectFilesFilter> editFileByTag = default!;
		[PXButton]
		[PXUIField]
		public virtual IEnumerable EditFileByTag(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			EditFile(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> openLinkedEntityByTag = default!;
		[PXButton]
		[PXUIField]
		public virtual void OpenLinkedEntityByTag() => OpenLinkedEntity();

		public PXAction<PMProjectFilesFilter> downloadFileFromIDByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable DownloadFileFromIDByTag(PXAdapter adapter)
			=> DownloadFileFromID(adapter);

		public PXAction<PMProjectFilesFilter> deleteFileByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable DeleteFileByTag(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			DeleteFiles(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> deleteCheckedFiles = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Delete", Visible = false)]
		public virtual IEnumerable DeleteCheckedFiles(PXAdapter adapter)
		{
			var checkedFiles = LinkedFilesByTag
				.Cache
				.Updated
				.Cast<PMLinkedFile>()
				.Where(f => (f.IsChecked ?? false) && f.FileID.HasValue)
				.Select(f => f.FileID!.Value)
				.ToArray();

			DeleteFiles(checkedFiles);

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> openLinkedEntityFromIDByTag = default!;
		[PXButton]
		[PXUIField]
		public virtual IEnumerable OpenLinkedEntityFromIDByTag(PXAdapter adapter)
			=> OpenLinkedEntityFromID(adapter);

		public PXAction<PMProjectFilesFilter> setActiveFileByTag = default!;
		[PXButton]
		[PXUIField]
		public virtual IEnumerable SetActiveFileByTag(PXAdapter adapter)
		{
			var checkedFile = this.Caches<PMLinkedFile>().Rows.Updated.FirstOrDefault();
			if (checkedFile != null)
			{
				ResetCheckedFiles();
			}

			var (fileID, fileVersion) = GetIDAndVersionFromAdapter(adapter);
			if (fileID != null && fileVersion != null)
				SetActiveFile(fileID.Value, fileVersion.Value);

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> setActiveVersionByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable SetActiveVersionByTag(PXAdapter adapter) => SetActiveVersion(adapter);

		public PXAction<PMProjectFilesFilter> uploadFileRevisionByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable UploadFileRevisionByTag(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			UploadFileRevision(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> uploadLinkedFilesByTag = default!;
		[PXButton]
		[PXUIField(DisplayName = "Upload Files")]
		public virtual IEnumerable UploadLinkedFilesByTag(PXAdapter adapter)
		{
			var projectID = Filter.Current?.ProjectID;
			if (projectID == null)
				return adapter.Get();

			var tagID = ProjectTags.Current?.TagID;
			if (tagID == null)
				return adapter.Get();

			var filesData = new List<FileInfo>();
			foreach (var pair in adapter.Arguments)
			{
				if (pair.Value is byte[] fileData)
				{
					filesData.Add(new FileInfo(pair.Key, null, fileData));
				}
			}

			if (filesData.Any())
			{
				PXLongOperation.StartOperation(this, () =>
				{
					var graph = CreateInstance<ProjectEntry>();
					var project = PMProject.PK.Find(graph, projectID);
					var uploader = new PMPackageUploader(graph, graph.Project.Cache, project);
					var tags = tagID != CommonTags.UntaggedID && tagID != CommonTags.AllFilesID && tagID != CommonTags.AllTagsID
						? new[] { tagID.Value } : Array.Empty<Guid>();
					uploader.Start(filesData.ToArray(), tags);
				});
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> linkFileToEntityByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Link File to Document", Visible = false)]
		public virtual IEnumerable LinkFileToEntityByTag(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			LinkPopup.LinkFileToEntityFromPopup(fileID, Filter.Current?.ProjectID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> unlinkFileFromEntityByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "Remove Link", Visible = false)]
		public virtual IEnumerable UnlinkFileFromEntityByTag(PXAdapter adapter)
		{
			var ids = GetIDsFromAdapter(adapter);
			var noteID = ids[0];
			var fileID = ids[1];

			UnlinkFileFromEntity(noteID: noteID, fileID: fileID);

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> checkOutFileByTag = default!;
		[PXButton]
		[PXUIField(DisplayName = "Check Out File")]
		public virtual IEnumerable CheckOutFileByTag(PXAdapter adapter)
		{
			var fileID = GetIDFromAdapter(adapter);
			CheckOutFile(fileID);
			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> checkInFileByTag = default!;
		[PXButton]
		[PXUIField(DisplayName = "Undo Check Out")]
		public virtual IEnumerable CheckInFileByTag(PXAdapter adapter)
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

		protected virtual void _(Events.FieldUpdated<PMProjectFilesFeedFilter, PMProjectFilesFeedFilter.linkType> e)
		{
			var filter = e.Row;
			if (filter == null)
				return;

			e.Cache.SetValueExt<PMProjectFilesFeedFilter.linkedDocumentNoteID>(filter, null);
		}
	}
}
