using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Data.WorkflowAPI;
using PX.Objects.CS;
using PX.Objects.Common.Extensions;
using System;
using PX.Objects.PM.Project.Overview;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using static PX.Objects.PM.DataViewHelper;

namespace PX.Objects.PM.ChangeRequest.GraphExtensions
{
	public abstract class ProjectEntryExtBase<TProjectGraph> : ProjectEntrySharedComponent<TProjectGraph>
		where TProjectGraph : ProjectEntryBase<TProjectGraph>
	{
		public PXAction<PMProject> createChangeRequest;
		[PXUIField(DisplayName = "Create Change Request", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		protected virtual IEnumerable CreateChangeRequest(PXAdapter adapter)
		{
			if (Base.Project.Current != null)
			{
				ChangeRequestEntry target = PXGraph.CreateInstance<ChangeRequestEntry>();
				target.Document.Insert();
				target.Document.SetValueExt<PMChangeRequest.projectID>(target.Document.Current, Base.Project.Current.ContractID);

				ProjectAccountingService.NavigateToScreen(target);
			}

			return adapter.Get();
		}
	}

	public class ProjectEntryExt : ProjectEntryExtBase<ProjectEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.changeRequest>();
		}

		[PXCopyPasteHiddenView]
		[PXViewName(Messages.Markup)]
		public PXSelect<PMMarkup, Where<PMMarkup.projectID, Equal<Current<PMProject.contractID>>>> Markups;

		[PXFilterable]
		[PXCopyPasteHiddenView]
		[PXViewName(Messages.ChangeRequest)]
		public PXSelect<PMChangeRequest, Where<PMChangeRequest.projectID, Equal<Current<PMProject.contractID>>>> ChangeRequests;

		#region DAC Attributes Override

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBDefault(typeof(PMProject.contractID))]
		[PXDBInt(IsKey = true)]
		protected virtual void PMMarkup_ProjectID_CacheAttached(PXCache sender) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBDefault(typeof(PMTask.taskID), PersistingCheck = PXPersistingCheck.Nothing)]
		protected virtual void PMMarkup_TaskID_CacheAttached(PXCache sender) { }


		#endregion

		public PXAction<PMProject> viewChangeRequest;
		[PXUIField(DisplayName = Messages.ViewChangeRequest, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable ViewChangeRequest(PXAdapter adapter)
		{
			if (ChangeRequests.Current != null)
			{
				ChangeRequestEntry target = PXGraph.CreateInstance<ChangeRequestEntry>();
				target.Document.Current = ChangeRequests.Current;

				throw new PXRedirectRequiredException(target, true, Messages.ViewChangeRequest) { Mode = PXBaseRedirectException.WindowMode.New };
			}
			return adapter.Get();
		}

		//stores Original TaskID by Markup LineNbr.
		private Dictionary<int, int?> markupMapping = new Dictionary<int, int?>();
		protected virtual void _(Events.RowInserted<PMProject> e)
		{
			int? sourceProjectID = ProjectDefaultAttribute.NonProject();
			if (Base.IsCopyPaste && Base.CopySource != null && Base.CopySource.Project.Current != null)
			{
				sourceProjectID = Base.CopySource.Project.Current.ContractID;
			}

			var select = new PXSelect<PMMarkup, Where<PMMarkup.projectID, Equal<Required<PMMarkup.projectID>>>>(Base);

			markupMapping.Clear();
			bool MarkupsCacheIsDirty = Markups.Cache.IsDirty;
			foreach (PMMarkup setup in select.Select(sourceProjectID))
			{
				PMMarkup markup = new PMMarkup();
				markup.ProjectID = e.Row.ContractID;
				markup.Type = setup.Type;
				markup.Description = setup.Description;
				markup.Value = setup.Value;
				markup.AccountGroupID = setup.AccountGroupID;
				markup.CostCodeID = setup.CostCodeID;
				markup.InventoryID = setup.InventoryID;

				markup = Markups.Insert(markup);
				markupMapping.Add(markup.LineNbr.Value, setup.TaskID);
			}

			Markups.Cache.IsDirty = MarkupsCacheIsDirty;
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			createChangeRequest.SetVisible(ChangeRequestVisible());
			createChangeRequest.SetEnabled(ChangeRequestEnabled());
			if (e.Row == null) return;

			var isProjectClosed = e.Row.Status == ProjectStatus.Closed;
			Markups.Cache.SetAllEditPermissions(!isProjectClosed);

			PXUIFieldAttribute.SetVisible<PMMarkup.inventoryID>(Markups.Cache, null, e.Row.BudgetLevel == BudgetLevels.Item);

			bool visible = CostCodeAttribute.UseCostCode() && e.Row.BudgetLevel == BudgetLevels.CostCode;
			PXUIFieldAttribute.SetVisible<PMMarkup.costCodeID>(Markups.Cache, null, visible);
		}

		public virtual bool ChangeRequestEnabled()
		{
			return Base.GetExtension<ProjectEntry_ChangeOrderExt>() != null && Base.GetExtension<ProjectEntry_ChangeOrderExt>().ChangeOrderEnabled();
		}

		public virtual bool ChangeRequestVisible()
		{
			return Base.GetExtension<ProjectEntry_ChangeOrderExt>() != null
				&& Base.GetExtension<ProjectEntry_ChangeOrderExt>().ChangeOrderFeatureEnabled()
				&& ChangeRequestFeatureEnabled()
				&& !Base.IsUserNumberingOn(Base.Setup.Current?.ChangeRequestNumbering);
		}

		public virtual bool ChangeRequestFeatureEnabled()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.changeRequest>();
		}

		/// Overrides <seealso cref="ProjectEntry.OnCopyPasteTasksInserted(ProjectEntry, Dictionary{int, int})"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void OnCopyPasteTasksInserted(ProjectEntry target, Dictionary<int, int> taskMap)
		{
			ProjectEntryExt ext = target.GetExtension<ProjectEntryExt>();
			if (ext != null)
			{
				foreach (PMMarkup markup in ext.Markups.Select())
				{
					int? originalTaskID;
					if (ext.markupMapping.TryGetValue(markup.LineNbr.Value, out originalTaskID) && originalTaskID != null)
					{
						markup.TaskID = taskMap[originalTaskID.Value];
					}
				}
			}

		}

		/// Overrides <seealso cref="ProjectEntry.OnDefaultFromTemplateTasksInserted(PMProject, PMProject, Dictionary{int, int})"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void OnDefaultFromTemplateTasksInserted(PMProject project, PMProject template, Dictionary<int, int> taskMap)
		{
			foreach (PMMarkup markup in Markups.Select())
			{
				Markups.Delete(markup);
			}

			foreach (PMMarkup source in Markups.View.SelectMultiBound(new object[] { template }))
			{
				PMMarkup markup = PXCache<PMMarkup>.CreateCopy(source);
				markup.ProjectID = project.ContractID;
				markup.TaskID = null;
				markup.NoteID = null;
				markup = Markups.Insert(markup);
				markup.TaskID = null;//reset value set by DBDefault based on 'Current'

				if (source.TaskID != null)
				{
					int taskID;
					if (taskMap.TryGetValue(source.TaskID.Value, out taskID))
					{
						markup.TaskID = taskID;
					}
				}
			}
		}

		/// Overrides <seealso cref="ProjectEntry.OnCreateTemplateTasksInserted(TemplateMaint, PMProject, Dictionary{int, int})"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void OnCreateTemplateTasksInserted(TemplateMaint target, PMProject template, Dictionary<int, int> taskMap)
		{
			TemplateMaintExt ext = target.GetExtension<TemplateMaintExt>();
			if (ext != null)
			{
				foreach (PMMarkup markup in ext.Markups.Select())
				{
					ext.Markups.Delete(markup);
				}

				foreach (PMMarkup source in Markups.Select())
				{
					PMMarkup markup = PXCache<PMMarkup>.CreateCopy(source);
					markup.ProjectID = template.ContractID;
					markup.TaskID = null;
					markup.NoteID = null;
					markup = ext.Markups.Insert(markup);
					markup.TaskID = null;//reset value set by DBDefault based on 'Current'

					if (source.TaskID != null)
					{
						int taskID;
						if (taskMap.TryGetValue(source.TaskID.Value, out taskID))
						{
							markup.TaskID = taskID;
						}
					}
				}
			}
		}

		/// Overrides <seealso cref="ProjectEntry.ValidateProjectClosure(int?)"/>
		[PXOverride]
		public List<string> ValidateProjectClosure(int? projectID,
			Func<int?, List<string>> base_ValidateProjectClosure)
		{
			var errors = base_ValidateProjectClosure(projectID);

			var unprocessedChangeRequests = SelectFrom<PMChangeRequest>
				.Where<PMChangeRequest.projectID.IsEqual<P.AsInt>
					.And<PMChangeRequest.status.IsNotIn<ChangeRequestStatus.closed, ChangeRequestStatus.cancel>>>
				.View.Select(Base, projectID).FirstTableItems;
			errors.AddRange(unprocessedChangeRequests.Select(x =>
				PXMessages.LocalizeFormatNoPrefix(PM.Messages.CannotCloseProjectUnprocessedChangeRequest, x.RefNbr)));

			return errors;
		}
	}

	public class ProjectEntryExt_Workflow : PXGraphExtension<ProjectEntry_ApprovalWorkflow, ProjectEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.changeRequest>();
		}

		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<ProjectEntry, PMProject>());

		protected static void Configure(WorkflowContext<ProjectEntry, PMProject> context)
		{
			context.UpdateScreenConfigurationFor(screen =>
			{
				return screen
					.UpdateDefaultFlow(flow => flow
						.WithFlowStates(fss =>
						{
							fss.Update<ProjectStatus.planned>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add<ProjectEntryExt>(g => g.createChangeRequest);
									});
							});
							fss.Update<ProjectStatus.pendingApproval>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add<ProjectEntryExt>(g => g.createChangeRequest);
									});
							});
							fss.Update<ProjectStatus.active>(flowState =>
							{
								return flowState
									.WithActions(actions =>
									{
										actions.Add<ProjectEntryExt>(g => g.createChangeRequest);
									});
							});
						}))
					.WithActions(actions =>
					{
						actions.Add<ProjectEntryExt>(g => g.createChangeRequest,
							c => c.InFolder(context.Categories.Get(ToolbarCategory.ActionCategoryNames.ChangeManagement), g => g.validateAddresses)
								.PlaceAfter(g => g.validateAddresses));
					});
			});
		}
	}

	public class ProjectOverviewExt : ProjectEntryExtBase<ProjectOverview>
	{
		public static new bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.changeRequest>();
		}

		public override void Initialize()
		{
			base.Initialize();
			// Acuminator disable once PX1085 DatabaseQueriesInPXGraphInitialization [Justification]
			createChangeRequest.SetVisible(!Base.IsUserNumberingOn(Base.Setup.Current?.ChangeRequestNumbering));
		}

		[PXFilterable]
		[PXCopyPasteHiddenView]
		[PXViewName(Messages.ChangeRequest)]
		public SelectFrom<PMChangeRequest>
			.Where<PMChangeRequest.projectID.IsEqual<PMProject.contractID.FromCurrent>>.View ChangeRequests;

		public virtual IEnumerable changeRequests()
		{
			PXDelegateResult result = new PXDelegateResult
			{
				IsResultFiltered = false,
				IsResultTruncated = false,
				IsResultSorted = false
			};

			var data = SelectFrom<PMChangeRequest>
				.Where<PMChangeRequest.projectID.IsEqual<PMProject.contractID.FromCurrent>>.View.Select(Base);

			if (!data.Any_())
				return result;

			var total = new PMChangeRequest();

			result.Add(total);

			foreach (PMChangeRequest item in data)
			{
				result.Add(item);

				total.LineTotal = total.LineTotal.GetValueOrDefault() + item.LineTotal.GetValueOrDefault();
				total.CostTotal = total.CostTotal.GetValueOrDefault() + item.CostTotal.GetValueOrDefault();
				total.MarkupTotal = total.MarkupTotal.GetValueOrDefault() + item.MarkupTotal.GetValueOrDefault();
				total.PriceTotal = total.PriceTotal.GetValueOrDefault() + item.PriceTotal.GetValueOrDefault();
			}

			return result;
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			createChangeRequest.SetEnabled(!Base.IsNewProject() && !Base.ProjectIsInactive());
		}

		protected virtual void _(Events.RowSelected<PMChangeRequest> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		public PXAction<PMProject> openChangeRequests;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenChangeRequests(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ChangeRequests,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Base.Project.Current?.ContractCD));

			return adapter.Get();
		}
	}
}
