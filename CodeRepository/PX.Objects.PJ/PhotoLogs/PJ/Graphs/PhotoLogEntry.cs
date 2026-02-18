using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Services;
using PX.Objects.Common.Attributes;
using PX.Objects.CS;
using PX.Objects.PJ.PhotoLogs.Descriptor;
using PX.Objects.PJ.PhotoLogs.PJ.DAC;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;
using PX.Objects.PM;
using PX.SM;

using FileInfo = PX.SM.FileInfo;

namespace PX.Objects.PJ.PhotoLogs.PJ.Graphs
{
	public class PhotoLogEntry : ProjectManagementBaseMaint<PhotoLogEntry, PhotoLog>
	{
		[PXCopyPasteHiddenFields(typeof(PhotoLog.date))]
		[PXViewName("Photo Log")]
		public SelectFrom<PhotoLog>
			.LeftJoin<PMProject>.On<PMProject.contractID.IsEqual<PhotoLog.projectId>>
			.Where<PMProject.contractID.IsNull.Or<MatchUserFor<PMProject>>>
			.View PhotoLog;

		[PXCopyPasteHiddenView]
		[PXFilterable(typeof(Photo))]
		public SelectFrom<Photo>
			.Where<Photo.photoLogId.IsEqual<PhotoLog.photoLogId.FromCurrent>>
			.View Photos;

		[PXHidden]
		public SelectFrom<Photo>.View PhotoImage;
		public virtual IEnumerable photoImage()
			=> SelectFrom<Photo>
				.Where<
					Photo.photoCd.IsEqual<P.AsString>
					.And<Photo.photoLogId.IsEqual<P.AsInt>>>
				.View.Select(this, Photos.Current?.PhotoCd, Photos.Current?.PhotoLogId);

		public PXSetup<PhotoLogSetup> PhotoLogSetup;

		public PXSelect<CSAttributeGroup,
			Where<
				CSAttributeGroup.entityType, Equal<Photo.typeName>,
				And<CSAttributeGroup.entityClassID, Equal<Photo.photoClassId>>>> PhotoAttributes;

		public SelectFrom<CSAnswers>
			.RightJoin<Photo>.On<CSAnswers.refNoteID.IsEqual<Photo.noteID>>
			.View Answers;

		public PhotoLogEntry()
		{
			var _ = PhotoLogSetup.Current;

			var commonAttributeColumnCreator = new CommonAttributeColumnCreator(this, PhotoAttributes);
			commonAttributeColumnCreator.GenerateColumns(Photos.Cache, nameof(Photos), nameof(Answers), false);
		}

		public PXAction<PhotoLog> UploadFiles;
		[PXButton]
		[PXUIField(DisplayName = "Upload Files", Visible = false)]
		public virtual IEnumerable uploadFiles(PXAdapter adapter)
		{
			var filesData = new List<KeyValuePair<string, byte[]>>();
			foreach (var pair in adapter.Arguments)
			{
				if (pair.Value is byte[] fileData)
					filesData.Add(new(pair.Key, fileData));
			}

			Actions.PressSave();

			if (filesData.Any())
			{
				var currentPhotoLog = PhotoLog.Current;

				LongOperationManager.StartAsyncOperation(async (ct) =>
				{
					await Task.Delay(100);
					var photoLogEntry = CreateInstance<PhotoLogEntry>();
					photoLogEntry.PhotoLog.Current = currentPhotoLog;
					photoLogEntry.UploadPhotos(filesData, attachToProject: true);
					// Show error message if there were some unsupported file types
					photoLogEntry.CheckUnsupportedFileTypes(filesData.Select(x => x.Key).ToArray());
					await Task.Delay(100);
				});
			}

			return adapter.Get();
		}

		public PXAction<PhotoLog> UploadFromAttachments;
		[PXButton]
		[PXUIField(DisplayName = "Upload Photos from Attachments")]
		public virtual IEnumerable uploadFromAttachments(PXAdapter adapter)
		{
			var photoLog = PhotoLog.Current;
			var attachmentIds = PXNoteAttribute.GetFileNotes(PhotoLog.Cache, photoLog);

			if (attachmentIds.Any())
			{
				LongOperationManager.StartAsyncOperation(async (ct) =>
				{
					await Task.Delay(100);
					var photoLogEntry = CreateInstance<PhotoLogEntry>();
					photoLogEntry.PhotoLog.Current = photoLog;
					var uploadedAttachmentIds = photoLogEntry.GeneratePhotosByAttachmentIds(attachmentIds);
					await Task.Delay(100);
				});
			}

			return adapter.Get();
		}

		public PXAction<PhotoLog> CreatePhoto;
		[PXButton(CommitChanges = true, OnClosingPopup = PXSpecialButtonType.Cancel)]
		[PXUIField(DisplayName = "Create Photo", Visible = false)]
		public void createPhoto()
		{
			var photoEntry = CreateInstance<PhotoEntry>();
			if (PhotoLog.Cache.GetStatus(PhotoLog.Current) != PXEntryStatus.Inserted)
			{
				var photo = photoEntry.Photos.Insert();
				photo.PhotoLogId = PhotoLog.Current.PhotoLogId;
			}
			PXRedirectHelper.TryRedirect(photoEntry, PXRedirectHelper.WindowMode.New);
		}

		public PXAction<PhotoLog> ViewPhoto;
		[PXButton]
		[PXUIField(DisplayName = "View Photo", Visible = false)]
		public void viewPhoto()
		{
			var photoEntry = CreateInstance<PhotoEntry>();
			photoEntry.Photos.Current =
				photoEntry.Photos.Search<Photo.photoId>(Photos.Current.PhotoId);
			PXRedirectHelper.TryRedirect(photoEntry, PXRedirectHelper.WindowMode.New);
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXNoteAttribute))]
		[BorrowedNote(
			typeof(PhotoLog),
			typeof(PhotoLogEntry),
			ShowInReferenceSelector = true,
			Selector = typeof(SelectFrom<PhotoLog>
				.InnerJoin<PMProject>.On<PMProject.contractID.IsEqual<PhotoLog.projectId>>
				.Where<MatchUserFor<PMProject>>
				.SearchFor<PhotoLog.photoLogCd>),
			DescriptionField = typeof(PhotoLog.description))]
		protected virtual void _(Events.CacheAttached<PhotoLog.noteID> _) {}

		protected virtual void _(Events.RowSelected<Photo> e)
		{
			PXUIFieldAttribute.SetEnabled(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetEnabled<Photo.isMainPhoto>(e.Cache, e.Row);
			if (PXAccess.FeatureInstalled<FeaturesSet.fileManagement>())
			{
				PXUIFieldAttribute.SetEnabled<Photo.tags>(e.Cache, e.Row);
			}
		}

		protected virtual void _(Events.RowSelected<PhotoLog> e)
		{
			var photoLog = e.Row;
			if (photoLog == null)
				return;

			var uploadingIsEnabled = PhotoLog.Cache.GetStatus(photoLog) != PXEntryStatus.Inserted;

			CreatePhoto.SetEnabled(uploadingIsEnabled);
			UploadFiles.SetEnabled(uploadingIsEnabled);
			UploadFromAttachments.SetEnabled(uploadingIsEnabled);
		}

		protected virtual void _(Events.RowSelecting<Photo> e)
		{
			var photo = e.Row;
			if (photo == null)
				return;

			photo.ImageUrl = photo.ImageUrl ?? string.Concat(PXUrl.SiteUrlWithPath(), Constants.FileUrl, photo.FileId);
		}

		private string[] _imageFileExtensions = null;
		private string[] GetImageFileExtensions()
		{
			if (_imageFileExtensions != null)
				return _imageFileExtensions;

			var allowedFileTypes = SelectFrom<UploadAllowedFileTypes>
				.Where<UploadAllowedFileTypes.isImage.IsEqual<True>
				.And<UploadAllowedFileTypes.forbidden.IsNotEqual<True>>>
				.View.Select(this).FirstTableItems.ToArray();

			return _imageFileExtensions = allowedFileTypes
				.Select(x => x.FileExt)
				.Where(ext => !string.IsNullOrWhiteSpace(ext))
				.ToArray();
		}

		private bool IsImageFile(string fileName)
		{
			var fileNameExtension = Path.GetExtension(fileName);
			return !string.IsNullOrWhiteSpace(fileNameExtension)
				&& GetImageFileExtensions().Contains(fileNameExtension, StringComparer.OrdinalIgnoreCase);
		}

		private Guid[] GeneratePhotosByAttachmentIds(Guid[] attachmentIds)
		{
			var uploadFileMaintenace = CreateInstance<UploadFileMaintenance>();
			var imagesAttachments = new List<Guid>();
			var images = new List<FileInfo>();

			foreach (var attachmentId in attachmentIds)
			{
				var fileInfo = uploadFileMaintenace.GetFile(attachmentId);

				if (fileInfo != null && IsImageFile(fileInfo.FullName))
				{
					images.Add(fileInfo);
					imagesAttachments.Add(attachmentId);
				}
			}

			if (!images.Any())
			{
				return Array.Empty<Guid>();
			}

			UploadPhotos(images, attachToProject: false);

			return imagesAttachments.ToArray();
		}

		private void CheckUnsupportedFileTypes(string[] fileNames)
		{
			if (fileNames.Any(x => !IsImageFile(x)))
			{
				throw new PXException(PhotoLogEntryMessages.UnsupprtedFileType, string.Join(",", GetImageFileExtensions()));
			}
		}

		private void UploadPhotos(IEnumerable<FileInfo> fileInfos, bool attachToProject)
		{
			UploadPhotos(fileInfos.Select(x => new KeyValuePair<string, byte[]>(x.Name, x.BinData)), attachToProject);
		}

		private void UploadPhotos(IEnumerable<KeyValuePair<string, byte[]>> filesData, bool attachToProject)
		{
			using (PXTransactionScope ts = new PXTransactionScope())
			{
				var existingPhotoNames = Photos.Select().RowCast<Photo>()
					.Select(x => Path.GetFileName(x.Name).ToLower()).ToHashSet();

				foreach (var fileData in filesData)
				{
					if (existingPhotoNames.Contains(Path.GetFileName(fileData.Key).ToLower()))
						continue;

					AppendPhoto(fileData.Key, fileData.Value, attachToProject);
				}

				ts.Complete(this);
			}
		}

		private bool AppendPhoto(string fileName, byte[] fileData, bool attachToProject)
		{
			if (!IsImageFile(fileName))
				return false;

			var photo = Photos.Insert();
			photo.PhotoLogId = PhotoLog.Current.PhotoLogId;

			AttachImageToPhoto(photo, fileName, fileData, attachToProject);
			Persist();

			return true;
		}

		private void AttachImageToPhoto(Photo photo, string fileName, byte[] fileData, bool attachToProject)
		{
			var uploadFileMaintenance = CreateInstance<UploadFileMaintenance>();
			var photoName = PhotoEntry.BuildPhotoName(photo, fileName);

			var attachedImageInfo = new FileInfo(photoName, null, fileData);
			if (!uploadFileMaintenance.SaveFile(attachedImageInfo))
			{
				throw new PXException(PhotoLogEntryMessages.FileNotFound, fileName);
			}

			PhotoEntry.FillPhotoFields(photo, attachedImageInfo, Accessinfo);
			PXNoteAttribute.SetFileNotes(Photos.Cache, photo, attachedImageInfo.UID.GetValueOrDefault());
			if (attachToProject && PhotoLog.Cache.Current != null)
			{
				PXNoteAttribute.SetFileNotes(PhotoLog.Cache, PhotoLog.Cache.Current, attachedImageInfo.UID.GetValueOrDefault());
			}
		}
	}

	[PXLocalizable]
	public static class PhotoLogEntryMessages
	{
		public const string FileNotFound = "The {0} file cannot be saved.";
		public const string UnsupprtedFileType = PX.SM.Messages.UnsupportedFile + "{0}";
	}
}
