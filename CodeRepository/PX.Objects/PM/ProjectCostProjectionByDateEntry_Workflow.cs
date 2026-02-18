using PX.Data;
using PX.Data.WorkflowAPI;

namespace PX.Objects.PM
{
	using static BoundedTo<ProjectCostProjectionByDateEntry, PMCostProjectionByDate>;

	public partial class ProjectCostProjectionByDateEntry_Workflow : PXGraphExtension<ProjectCostProjectionByDateEntry>
	{
		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<ProjectCostProjectionByDateEntry, PMCostProjectionByDate>());

		public class Conditions : Condition.Pack
		{
			public Condition CantBeHold => GetOrCreate(c => c.FromBql<
				PMCostProjectionByDate.released.IsEqual<True>.And<PMCostProjectionByDate.updateProjectBudget.IsEqual<True>>
			>());
		}

		protected static void Configure(WorkflowContext<ProjectCostProjectionByDateEntry, PMCostProjectionByDate> context)
		{
			var conditions = context.Conditions.GetPack<Conditions>();

			var processingCategory = context.Categories.CreateNew(ToolbarCategory.ActionCategoryNames.Processing,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Processing));

			var otherCategory = context.Categories.CreateNew(ToolbarCategory.ActionCategoryNames.Other,
				category => category.DisplayName(ToolbarCategory.ActionCategory.Other));

			context.AddScreenConfigurationFor(screen =>
				screen
					.StateIdentifierIs<PMCostProjectionByDate.status>()
					.AddDefaultFlow(flow => flow
						.WithFlowStates(fss =>
						{
							fss.Add<ProjectCostProjectionByDateStatus.onHold>(flowState =>
							{
								return flowState
									.IsInitial()
									.WithActions(actions =>
									{
										actions.Add(g => g.removeHold, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
										actions.Add(g => g.rebuildProjection, c => c.IsDuplicatedInToolbar());
										actions.Add(g => g.uploadProjection, c => c.IsDuplicatedInToolbar());
									});
							});
							fss.Add<ProjectCostProjectionByDateStatus.open>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add(g => g.hold);
										actions.Add(g => g.release, c => c.IsDuplicatedInToolbar().WithConnotation(ActionConnotation.Success));
									});
							});
							fss.Add<ProjectCostProjectionByDateStatus.released>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add(g => g.hold);
									});
							});
						})
						.WithTransitions(transitions =>
						{
							transitions.AddGroupFrom<ProjectCostProjectionByDateStatus.onHold>(ts =>
							{
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.open>()
									.IsTriggeredOn(g => g.removeHold));
							});
							transitions.AddGroupFrom<ProjectCostProjectionByDateStatus.open>(ts =>
							{
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.onHold>()
									.IsTriggeredOn(g => g.hold)
									.WithFieldAssignments(fa => fa.Add<PMCostProjectionByDate.hold>(f => f.SetFromValue(true))));
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.released>()
									.IsTriggeredOn(g => g.release)
									.WithFieldAssignments(fa => fa.Add<PMCostProjectionByDate.released>(f => f.SetFromValue(true))));
							});
							transitions.AddGroupFrom<ProjectCostProjectionByDateStatus.released>(ts =>
							{
								ts.Add(t => t
									.To<ProjectCostProjectionByDateStatus.onHold>()
									.IsTriggeredOn(g => g.hold)
									.WithFieldAssignments(fa => {
										fa.Add<PMCostProjectionByDate.released>(f => f.SetFromValue(false));
										fa.Add<PMCostProjectionByDate.hold>(f => f.SetFromValue(true));
									}));
							});
						}))
					.WithActions(actions =>
					{
						actions.Add(
							g => g.rebuildProjection,
							c => c.WithCategory(otherCategory));
						actions.Add(
							g => g.uploadProjection,
							c => c.WithCategory(otherCategory));
						actions.Add(
							g => g.removeHold,
							c => c.WithCategory(processingCategory)
							.WithFieldAssignments(fa => fa.Add<PMCostProjectionByDate.hold>(f => f.SetFromValue(false))));
						actions.Add(
							g => g.hold,
							c => c.WithCategory(processingCategory)
							.IsHiddenWhen(conditions.CantBeHold)
							.IsDisabledWhen(conditions.CantBeHold));
						actions.Add(
							g => g.release,
							c => c.WithCategory(processingCategory));
					})
					.WithCategories(categories =>
					{
						categories.Add(processingCategory);
						categories.Add(otherCategory);
					}));
		}
	}
}
