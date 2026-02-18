#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;

namespace PX.Objects.PM.ProjectFiles.ProjectEntities
{
	public abstract class ProjectEntityUpdateFromDocumentExtension<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		// In derived extensions use: public static bool IsActive() => IsExtensionEnabled().
		public static bool IsExtensionEnabled() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();

		protected abstract PXSelectBase Document { get; }

		protected abstract string LinkType { get; }
		protected virtual string GetLinkedDocumentType() => LinkType;

		protected virtual string ProjectIDField => "ProjectID";
		protected virtual string DocumentNoteIDField => "NoteID";
		protected virtual string CreatedDateTimeField => "CreatedDateTime";

		[PXHidden]
		public SelectFrom<PMProjectEntity>.View ProjectEntities = default!;

		/// Overrides <seealso cref="PXGraph.PrePersist"/>
		[PXOverride]
		public virtual bool PrePersist(
			Func<bool> base_PrePersist)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (!base_PrePersist())
				return false;

			UpdateProjectEntities();
			return true;
		}

		protected virtual void UpdateProjectEntities()
		{
			var documentNoteID = GetDocumentNoteID();
			var pmLinkType = PMLinkTypeHelper.GetLinkTypeByID(LinkType);
			if (documentNoteID == null || pmLinkType == null)
				return;

			var oldProjectID = GetOldDocumentProjectID();
			var newProjectID = GetDocumentProjectID();
			if (newProjectID == null || newProjectID < 0)
				return;

			if (oldProjectID != null && oldProjectID != newProjectID)
			{
				foreach (PMProjectEntity oldEntity in SelectFrom<PMProjectEntity>
					.Where<PMProjectEntity.projectID.IsEqual<P.AsInt>
						.And<PMProjectEntity.linkedDocumentNoteID.IsEqual<P.AsGuid>>>
					.View.ReadOnly.Select(Base, oldProjectID, documentNoteID))
				{
					ProjectEntities.Delete(oldEntity);
				}
			}

			InsertProjectEntity(newProjectID, documentNoteID.Value, pmLinkType);
		}

		protected virtual void InsertProjectEntity(int? projectID, Guid documentNoteID, PMLinkType pmLinkType)
		{
			if (projectID == null || projectID == ProjectDefaultAttribute.NonProject())
				return;

			PMProjectEntity newEntity = SelectFrom<PMProjectEntity>
				.Where<PMProjectEntity.projectID.IsEqual<P.AsInt>
					.And<PMProjectEntity.linkedDocumentNoteID.IsEqual<P.AsGuid>>>
				.View.ReadOnly.Select(Base, projectID, documentNoteID);
			if (newEntity?.LinkedDocumentNoteID != null)
				return;

			newEntity = new PMProjectEntity
			{
				ProjectID = projectID,
				LinkType = LinkType,
				LinkedDocumentType = GetLinkedDocumentType(),
				LinkedDocumentNoteID = documentNoteID,
				CreatedDateTime = (DateTime?) Document.Cache.GetValue(Document.Cache.Current, CreatedDateTimeField)
			};
			ProjectEntities.Insert(newEntity);
		}

		protected virtual Guid? GetDocumentNoteID()
			=> Document.Cache.Current != null
				? Document.Cache.GetValue(Document.Cache.Current, DocumentNoteIDField) as Guid?
				: null;

		protected virtual int? GetDocumentProjectID()
			=> Document.Cache.Current != null
				? Document.Cache.GetValue(Document.Cache.Current, ProjectIDField) as int?
				: null;

		protected virtual int? GetOldDocumentProjectID()
			=> Document.Cache.Current != null
				? Document.Cache.GetValueOriginal(Document.Cache.Current, ProjectIDField) as int?
				: null;
	}

	public abstract class ProjectEntityUpdateFromDetailsExtension<TGraph>
		: ProjectEntityUpdateFromDocumentExtension<TGraph>
		where TGraph : PXGraph
	{
		protected abstract PXSelectBase Details { get; }

		protected override void UpdateProjectEntities()
		{
			var documentNoteID = GetDocumentNoteID();
			var pmLinkType = PMLinkTypeHelper.GetLinkTypeByID(LinkType);
			if (documentNoteID == null || pmLinkType == null)
				return;

			var projectsToInsert = new HashSet<int?>(Details.Cache.Inserted.Cast<object>().Select(GetDetailProjectID));
			projectsToInsert.UnionWith(Details.Cache.Updated.Cast<object>().Select(GetDetailProjectID));
			foreach (var projectID in projectsToInsert)
			{
				InsertProjectEntity(projectID, documentNoteID.Value, pmLinkType);
			}
		}

		protected virtual int? GetDetailProjectID(object detail) => Details.Cache.GetValue(detail, ProjectIDField) as int?;
	}
}
