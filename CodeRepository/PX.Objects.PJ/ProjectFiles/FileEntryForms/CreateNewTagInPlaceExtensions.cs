#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Data.Wiki.Tags;
using PX.Objects.CS;
using PX.SM;

namespace PX.Objects.PM.ProjectFiles.FileEntryForms
{
	public abstract class CreateNewTagInPlaceExtension<TGraph> : PXGraphExtension<TGraph> where TGraph : PXGraph
	{
		// In derived extensions use: public static bool IsActive() => IsExtensionEnabled().
		public static bool IsExtensionEnabled() => PXAccess.FeatureInstalled<FeaturesSet.fileManagement>();

		protected abstract Guid? CurrentTagID { get; }
		protected abstract PXSelectBase<PMLinkedFile> LinkedFileView { get; }

		public PXFilter<PMCreateNewTagInPlaceFilter> CreateNewTagInPlaceFilter = default!;

		protected virtual void _(Events.FieldVerifying<PMLinkedFile, PMLinkedFile.tags> e)
		{
			if (e.Row == null || e.NewValue == null)
				return;

			var existingTags = TagsSlot.TagByCD();
			var newTag = TagsSelectorAttribute.Split(e.NewValue.ToString())
				.FirstOrDefault(t => !existingTags.ContainsKey(t));
			if (string.IsNullOrEmpty(newTag))
				return;

			var currentTagID = CurrentTagID;
			currentTagID = CommonTags.IsTagCommon(currentTagID) ? null : currentTagID;
			var currentFilter = CreateNewTagInPlaceFilter.Current ?? new();
			currentFilter.TagName = newTag;
			currentFilter.ParentTagID = currentTagID ?? CommonTags.AllTagsID;
			currentFilter.AccessTagID = currentTagID;

			CreateNewTagInPlaceFilter.AskExt();
		}

		protected virtual void _(Events.RowSelected<PMCreateNewTagInPlaceFilter> e)
		{
			if (e.Row == null)
				return;

			if (e.Row.ParentTagID == null || e.Row.AccessTagID == null
				|| string.IsNullOrWhiteSpace(e.Row.TagName))
			{
				createNewTagInPlace.SetEnabled(false);
				return;
			}

			var state = (PXFieldState) e.Cache.GetStateExt<PMCreateNewTagInPlaceFilter.tagName>(e.Row);
			createNewTagInPlace.SetEnabled(state.Error == null);
		}

		protected virtual void _(Events.FieldVerifying<PMCreateNewTagInPlaceFilter, PMCreateNewTagInPlaceFilter.tagName> e)
		{
			// We should check all tags, not only tags visible to user.
			if (e.Row != null && e.NewValue != null && TagsSlot.TagByCD().ContainsKey((string) e.NewValue))
				throw new PXSetPropertyException<PMCreateNewTagInPlaceFilter.tagName>(TagMessages.DuplicateTagAdded);
		}

		public PXAction<PMProjectFilesFilter> createNewTagInPlace = default!;
		[PXButton(DisplayOnMainToolbar = false)]
		[PXUIField(DisplayName = "")]
		public virtual void CreateNewTagInPlace()
		{
			CreateNewTag();

			var filter = CreateNewTagInPlaceFilter.Current;
			var currentFile = LinkedFileView.Current;
			currentFile.Tags = TagsSelectorAttribute.Combine(currentFile.Tags, filter.TagName);
			LinkedFileView.Cache.Update(currentFile);
		}

		protected virtual void CreateNewTag()
		{
			var filter = CreateNewTagInPlaceFilter.Current;
			TagMaint graph = PXGraph.CreateInstance<TagMaint>();

			graph.Folders.Current = Tag.PK.Find(graph, filter.AccessTagID!.Value);
			var accessToCopy = new Dictionary<string, int>();
			foreach (Role row in graph.Members.Select())
			{
				if (TagAccessLevel.HasAccess((short) row.RoleRight.GetValueOrDefault(), TagAccessLevel.View))
				{
					accessToCopy.Add(row.RoleName, row.RoleRight.GetValueOrDefault());
				}
			}

			Tag tag = graph.Caches<Tag>().Insert(new Tag
			{
				TagID = Guid.NewGuid(),
				TagCD = filter.TagName,
				ParentTagID = filter.ParentTagID
			});
			foreach (Role row in graph.Members.Select())
			{
				if (!accessToCopy.TryGetValue(row.RoleName, out var accessLevel))
					continue;

				row.RoleRight = accessLevel;
				graph.Members.Update(row);
			}

			graph.Persist();
			TagsSlot.Clear();
		}
	}

	public class ProjectFilesEntryCreateNewTagInPlaceExtension : CreateNewTagInPlaceExtension<ProjectFilesEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override Guid? CurrentTagID => Base.ProjectTags.Current?.TagID;
		protected override PXSelectBase<PMLinkedFile> LinkedFileView => Base.Preview.ActiveLinkedFileByTag;
	}

	public class ProjectEntitiesEntryCreateNewTagInPlaceExtension : CreateNewTagInPlaceExtension<ProjectEntitiesEntry>
	{
		public static bool IsActive() => IsExtensionEnabled();

		protected override Guid? CurrentTagID => null;
		protected override PXSelectBase<PMLinkedFile> LinkedFileView => Base.ActiveLinkedFileByEntity;
	}
}
