using PX.Data;
using PX.Data.WorkflowAPI;

namespace PX.Objects.PM
{
	public partial class ProjectWipAdjustmentEntry_Workflow : PXGraphExtension<ProjectWipAdjustmentEntry>
	{
		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<ProjectWipAdjustmentEntry, PMWipAdjustment>());

		protected static void Configure(WorkflowContext<ProjectWipAdjustmentEntry, PMWipAdjustment> context)
		{
			var processingCategory = context.Categories.CreateNew(ToolbarCategory.ActionCategoryNames.Processing,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Processing));

			var correctionCategory = context.Categories.CreateNew(ToolbarCategory.ActionCategoryNames.Corrections,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Corrections));

			var printingAndEmail = context.Categories.CreateNew(ToolbarCategory.ActionCategoryNames.PrintingAndEmailing,
				category => category.DisplayName(ToolbarCategory.ActionCategory.PrintingAndEmailing));

			var otherCategory = context.Categories.CreateNew(ToolbarCategory.ActionCategoryNames.Other,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Other));

			context.AddScreenConfigurationFor(screen =>
				screen
					.StateIdentifierIs<PMWipAdjustment.status>()
					.AddDefaultFlow(flow => flow
						.WithFlowStates(fss =>
						{
							fss.Add<ProjectWipAdjustmentStatus.onHold>(flowState =>
							{
								return flowState
									.IsInitial()
									.WithActions(actions =>
									{
										actions.Add(g => g.removeHold, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
										actions.Add(g => g.addProjects, c => c.IsDuplicatedInToolbar());
										actions.Add(g => g.refreshLines, c => c.IsDuplicatedInToolbar());
										actions.Add(g => g.printWipReport);
										actions.Add(g => g.printWipAdjustment);
									});
							});
							fss.Add<ProjectWipAdjustmentStatus.open>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add(g => g.hold);
										actions.Add(g => g.release, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
										actions.Add(g => g.printWipReport);
										actions.Add(g => g.printWipAdjustment);
									});
							});
							fss.Add<ProjectWipAdjustmentStatus.released>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add(g => g.reverse, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.None));
										actions.Add(g => g.printWipReport);
										actions.Add(g => g.printWipAdjustment);
									});
							});
						})
						.WithTransitions(transitions =>
						{
							transitions.AddGroupFrom<ProjectWipAdjustmentStatus.onHold>(ts =>
							{
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.open>()
									.IsTriggeredOn(g => g.removeHold));
							});
							transitions.AddGroupFrom<ProjectWipAdjustmentStatus.open>(ts =>
							{
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.onHold>()
									.IsTriggeredOn(g => g.hold));
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.released>()
									.IsTriggeredOn(g => g.release));
							});
							transitions.AddGroupFrom<ProjectWipAdjustmentStatus.released>(ts =>
							{
								ts.Add(t => t
									.To<ProjectWipAdjustmentStatus.onHold>()
									.IsTriggeredOn(g => g.reverse));
							});
						}))
					.WithActions(actions =>
					{
						actions.Add(
							g => g.addProjects,
							c => c.WithCategory(otherCategory));
						actions.Add(
							g => g.refreshLines,
							c => c.WithCategory(otherCategory));
						actions.Add(
							g => g.removeHold,
							c => c.WithCategory(processingCategory)
							.WithFieldAssignments(fa => fa.Add<PMWipAdjustment.hold>(f => f.SetFromValue(false))));
						actions.Add(
							g => g.hold,
							c => c.WithCategory(processingCategory)
							.WithFieldAssignments(fa => fa.Add<PMWipAdjustment.hold>(f => f.SetFromValue(true))));
						actions.Add(
							g => g.release,
							c => c.WithCategory(processingCategory)
							.WithFieldAssignments(fa => {
								fa.Add<PMWipAdjustment.hold>(f => f.SetFromValue(false));
								fa.Add<PMWipAdjustment.released>(f => f.SetFromValue(true));
							}));
						actions.Add(
							g => g.printWipReport,
							c => c.WithCategory(printingAndEmail));
						actions.Add(
							g => g.printWipAdjustment,
							c => c.WithCategory(printingAndEmail));
						actions.Add(
							g => g.reverse,
							c => c.WithCategory(correctionCategory)
							.WithFieldAssignments(fa => {
								fa.Add<PMWipAdjustment.hold>(f => f.SetFromValue(true));
								fa.Add<PMWipAdjustment.released>(f => f.SetFromValue(false));
							}));
					})
					.WithCategories(categories =>
					{
						categories.Add(processingCategory);
						categories.Add(otherCategory);
					}));
		}
	}
}
