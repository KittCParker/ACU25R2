using PX.Data;
using PX.Data.WorkflowAPI;
using PX.Objects.PJ.PhotoLogs.PJ.DAC;
using PX.Objects.PJ.PhotoLogs.PJ.GraphExtensions;
using PX.Objects.PM;

namespace PX.Objects.PJ.PhotoLogs.PJ.Graphs
{
	public partial class PhotoLogEntry_Workflow : PXGraphExtension<PhotoLogEntry>
	{
		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<PhotoLogEntry, PhotoLog>());

		protected static void Configure(WorkflowContext<PhotoLogEntry, PhotoLog> context)
		{
			var otherCategory = context.Categories.CreateNew(ToolbarCategory.ActionCategoryNames.Other,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Other));

			context.AddScreenConfigurationFor(screen =>
				screen
					.WithActions(actions =>
					{
						actions.Add(g => g.FindImplementation<PhotoLogEntryActionsExtension>().DownloadZip,
							c => c.WithCategory(otherCategory).WithDisplayOnToolbar(DisplayOnToolBar.Always));
						actions.Add(g => g.FindImplementation<PhotoLogEntryActionsExtension>().EmailPhotoLog,
							c => c.WithCategory(otherCategory).WithDisplayOnToolbar(DisplayOnToolBar.Always));
						actions.Add(g => g.UploadFromAttachments, c => c.WithCategory(otherCategory));
					})
					.WithCategories(categories =>
					{
						categories.Add(otherCategory);
					}));
		}
	}
}
