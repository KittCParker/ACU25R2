#nullable enable

using System.Collections;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.PM.ProjectFiles.ProjectEntities;
using PX.SM;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	public class ProjectFilesEntryPreview : PXGraphExtension<ProjectFilesEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();

		[PXHidden]
		public SelectFrom<PMLinkedFile>.View ActiveLinkedFileByTag = default!;

		protected virtual IEnumerable activeLinkedFileByTag()
		{
			if (Base.Filter.Current?.ProjectID == null || Base.Filter.Current.ActiveFileIDByTag == null)
				yield break;

			foreach (PXResult<PMLinkedFile, NoteDoc, PMProjectEntity, UploadFileRevisionNoData> result in
				SelectFrom<PMLinkedFile>
				.InnerJoin<NoteDoc>.On<NoteDoc.fileID.IsEqual<PMLinkedFile.fileID>>
				.InnerJoin<PMProjectEntity>.On<PMProjectEntity.linkedDocumentNoteID.IsEqual<NoteDoc.noteID>>
				.InnerJoin<UploadFileRevisionNoData>.On<
					UploadFileRevisionNoData.fileID.IsEqual<PMLinkedFile.fileID>>
				.Where<PMProjectEntity.projectID.IsEqual<P.AsInt>
					.And<PMLinkedFile.fileID.IsEqual<P.AsGuid>>
					.And<UploadFileRevisionNoData.fileRevisionID.IsEqual<P.AsInt>>>
				.View.Select(Base,
					Base.Filter.Current.ProjectID, Base.Filter.Current.ActiveFileIDByTag, Base.Filter.Current.ActiveFileVersionByTag))
			{
				var (linkedFile, _, entity, fileRevision) = result;

				yield return Base.InitLinkedFile(linkedFile, entity, fileRevision);
			}
		}

		public SelectFrom<PMLinkedFileVersion>
			.OrderBy<PMLinkedFileVersion.fileRevisionID.Desc>
			.View ActiveFileVersionsByTag = default!;

		protected virtual IEnumerable activeFileVersionsByTag()
		{
			var fileID = Base.Filter.Current?.ActiveFileIDByTag;
			if (fileID == null)
				yield break;

			foreach (PMLinkedFileVersion fileVersion in SelectFrom<PMLinkedFileVersion>
				.Where<PMLinkedFileVersion.fileID.IsEqual<P.AsGuid>>
				.OrderBy<PMLinkedFileVersion.fileRevisionID.Desc>
				.View.Select(Base, fileID))
			{
				fileVersion.FullVersion = PXMessages.LocalizeFormat(Messages.FullVersionFormat,
					fileVersion.FileRevisionID);
				fileVersion.CreationDate = fileVersion?.CreatedDateTime != null
					? PXMessages.LocalizeFormat(Messages.CreationDateFormat, fileVersion.CreatedDateTime)
					: string.Empty;
				yield return new PXResult<PMLinkedFileVersion>(fileVersion!);
			}
		}

		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Checked Out Comment")]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.checkedOutComment> _) {}

		[PXCustomizeBaseAttribute(typeof(PXSelectorAttribute), nameof(PXSelectorAttribute.SubstituteKey), typeof(Users.displayName))]
		protected virtual void _(Events.CacheAttached<PMLinkedFile.checkedOutBy> _) {}

		public virtual void RequestRefresh() => ActiveLinkedFileByTag.View.RequestRefresh();

		public virtual void FlushActiveLinkedFile()
		{
			ActiveLinkedFileByTag.Cache.Clear();
			ActiveLinkedFileByTag.Cache.ClearQueryCache();
			ActiveLinkedFileByTag.View.RequestRefresh();
		}

		public PXAction<PMProjectFilesFilter> deleteActiveFileByTag = default!;
		[PXUIField]
		[PXButton(DisplayOnMainToolbar = false)]
		public virtual IEnumerable DeleteActiveFileByTag(PXAdapter adapter)
		{
			if (Base.ActiveLinkedFileID.HasValue)
			{
				Base.DeleteFiles(Base.ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> editActiveFileByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable EditActiveFileByTag(PXAdapter adapter)
		{
			if (Base.ActiveLinkedFileID.HasValue)
			{
				Base.EditFile(Base.ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> uploadActiveFileRevisionByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable UploadActiveFileRevisionByTag(PXAdapter adapter)
		{
			if (Base.ActiveLinkedFileID.HasValue)
			{
				Base.UploadFileRevision(Base.ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> linkActiveFileToEntityByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable LinkActiveFileToEntityByTag(PXAdapter adapter)
		{
			if (Base.ActiveLinkedFileID.HasValue)
			{
				Base.LinkPopup.LinkFileToEntityFromPopup(Base.ActiveLinkedFileID.Value, Base.Filter.Current?.ProjectID);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> unlinkActiveFileFromEntityByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable UnlinkActiveFileFromEntityByTag(PXAdapter adapter)
		{
			if (ActiveLinkedFileByTag.Current.LinkedDocumentNoteID.HasValue && ActiveLinkedFileByTag.Current.FileID.HasValue)
			{
				Base.UnlinkFileFromEntity(
					noteID: ActiveLinkedFileByTag.Current.LinkedDocumentNoteID.Value,
					fileID: ActiveLinkedFileByTag.Current.FileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> checkOutActiveFileByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable CheckOutActiveFileByTag(PXAdapter adapter)
		{
			if (Base.ActiveLinkedFileID.HasValue)
			{
				Base.CheckOutFile(Base.ActiveLinkedFileID.Value);
			}

			return adapter.Get();
		}

		public PXAction<PMProjectFilesFilter> checkInActiveFileByTag = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField]
		public virtual IEnumerable CheckInActiveFileByTag(PXAdapter adapter)
		{
			if (Base.ActiveLinkedFileID.HasValue)
			{
				Base.CheckInFile(Base.ActiveLinkedFileID.Value);
			}
			return adapter.Get();
		}
	}
}
