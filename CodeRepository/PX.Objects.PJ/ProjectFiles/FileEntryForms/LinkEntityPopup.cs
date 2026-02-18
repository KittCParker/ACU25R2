#nullable enable

using System;

using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.PM.ProjectFiles.ProjectEntities;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	public abstract class LinkEntityPopup<TGraph> : PXGraphExtension<TGraph> where TGraph : PXGraph
	{
		// In derived extensions use: public static bool IsActive() => IsExtensionEnabled().
		public static bool IsExtensionEnabled() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();

		public override void Initialize()
		{
			base.Initialize();

			PXStringListAttribute.SetList<PMEntityToLinkFilter.linkType>(EntityToLinkFilter.Cache, null,
				PMLinkTypeHelper.GetLinkTypeSelectorList());
		}

		public PXFilter<PMEntityToLinkFilter> EntityToLinkFilter = default!;
		public SelectFrom<PMProjectEntity>
			.Where<PMProjectEntity.projectID.IsEqual<PMEntityToLinkFilter.projectID.FromCurrent>
				.And<PMProjectEntity.linkType.IsEqual<PMEntityToLinkFilter.linkType.FromCurrent>>>
			.OrderBy<PMProjectEntity.linkedDocumentType.Asc, PMProjectEntity.linkedDocumentNoteID.Asc>
			.View EntitiesToLink = default!;

		protected virtual void _(Events.FieldSelecting<PMProjectEntity, PMProjectEntity.linkedDocumentType> e)
		{
			var linkType = e.Row?.LinkType;
			var linkedDocumentType = e.Row?.LinkedDocumentType;
			if (string.IsNullOrEmpty(linkType) || string.IsNullOrEmpty(linkedDocumentType))
				return;

			var typeName = PMLinkTypeHelper.GetLinkedDocumentTypeName(linkType, linkedDocumentType!.Trim());
			if (!string.IsNullOrEmpty(typeName))
				e.ReturnValue = typeName;
		}

		protected virtual void _(Events.FieldSelecting<PMProjectEntity, PMProjectEntity.linkedDocumentNumber> e)
		{
			var id = e.Row?.LinkedDocumentNoteID;
			if (id == null)
				return;

			var helper = new EntityHelper(Base);
			e.ReturnValue = helper.GetEntityRowID(id, null);
		}

		protected virtual void _(Events.RowUpdated<PMProjectEntity> e)
		{
			if (e.Row != null)
			{
				EntitiesToLink.Cache.IsDirty = false;
			}
		}

		public PXAction<PMProjectFilesFilter> navigateToEntityToLink = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "")]
		public virtual void NavigateToEntityToLink()
		{
			var noteID = EntitiesToLink.Current?.LinkedDocumentNoteID;
			if (noteID == null)
				return;

			var helper = new EntityHelper(Base);
			helper.NavigateToRow(noteID, PXRedirectHelper.WindowMode.New);
		}

		public virtual void LinkFileToEntityFromPopup(Guid fileID, int? projectID)
		{
			if (projectID == null)
				return;

			var currentFilter = EntityToLinkFilter.Current ?? new PMEntityToLinkFilter();
			currentFilter.ProjectID = projectID;
			EntityToLinkFilter.Update(currentFilter);
			EntityToLinkFilter.Cache.IsDirty = false;

			if (EntityToLinkFilter.AskExt() != WebDialogResult.OK)
			{
				EntitiesToLink.Cache.Clear();
				return;
			}

			var helper = new EntityHelper(Base);
			foreach (PMProjectEntity projectEntity in EntitiesToLink.Cache.Updated)
			{
				if (projectEntity.Selected != true)
					continue;

				var noteID = projectEntity.LinkedDocumentNoteID;
				if (noteID == null)
					continue;

				var entity = helper.GetEntityRow(noteID);
				if (entity == null)
					continue;

				var cache = Base.Caches[entity.GetType()];
				PXNoteAttribute.ForcePassThrow(cache, EntityHelper.GetNoteField(cache.GetItemType()));
				PXNoteAttribute.SetFileNotes(cache, entity, fileID);
			}

			EntitiesToLink.Cache.Clear();
		}
	}

	public class ProjectFilesEntryLinkPopup : LinkEntityPopup<ProjectFilesEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();
	}

	public class ProjectEntitiesEntryLinkPopup : LinkEntityPopup<ProjectEntitiesEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();
	}
}
