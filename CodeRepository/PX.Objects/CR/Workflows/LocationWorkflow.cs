using PX.Data;
using PX.Data.WorkflowAPI;

namespace PX.Objects.CR.Workflows
{
	public static class LocationWorkflow
	{
		public static void Configure(PXScreenConfiguration configuration) =>
			Configure(configuration.GetScreenConfigurationContext<LocationMaint, Location>());
		public static void Configure(WorkflowContext<LocationMaint, Location> context)
		{
			#region Categories
			var customOtherCategory = context.Categories.CreateNew(ActionCategoryNames.CustomOther,
				category => category.DisplayName(ActionCategory.Other));
			#endregion

			var isDefaultCondition = context
				.Conditions
				.FromBql<Location.isDefault.IsEqual<True>>()
				.WithSharedName("IsDefault");

			context.AddScreenConfigurationFor(screen => screen
				.WithActions(actions =>
				{
					actions.Add(g => g.validateAddresses, a => a.InFolder(customOtherCategory));
				})
				.WithCategories(categories =>
				{
					categories.Add(customOtherCategory);
				}));
		}

		public static class ActionCategoryNames
		{
			public const string CustomOther = "CustomOther";
		}

		public static class ActionCategory
		{
			public const string Other = "Other";
		}
	}
}
