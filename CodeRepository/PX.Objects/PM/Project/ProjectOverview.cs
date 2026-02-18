using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.CN.ProjectAccounting.PM.Graphs;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.PM.Project.Overview;
using PX.Objects.PO;
using PX.Objects.SO;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using static PX.Objects.PM.DataViewHelper;
using MyMessages = PX.Objects.PM.Project.Overview.Messages;

namespace PX.Objects.PM
{
	[Serializable]
	public class ProjectOverview : ProjectEntryBase<ProjectOverview>
	{
		#region DAC overrides
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBString(5, IsUnicode = true)]
		[PXUIField(DisplayName = "Project Currency", Enabled = false, FieldClass = nameof(FeaturesSet.ProjectMultiCurrency))]
		protected virtual void _(Events.CacheAttached<PMProject.curyID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBDate]
		[PXUIField(DisplayName = "Start Date", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMProject.startDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project Address", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMProject.siteAddressID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Document Date", Enabled = false)]
		protected virtual void _(Events.CacheAttached<ARInvoice.docDate> e) { }
		#endregion

		public ProjectOverview()
		{
			Insert.SetVisible(false);
			Delete.SetVisible(false);
			Save.SetVisible(false);
			CopyPaste.SetVisible(false);

			bool constructionIsEnabled = PXAccess.FeatureInstalled<CS.FeaturesSet.construction>();

			openPM650500.SetVisible(constructionIsEnabled);
			openSC644000.SetVisible(constructionIsEnabled);
			openPM650000.SetVisible(constructionIsEnabled);
			openPM650050.SetVisible(constructionIsEnabled);
			openCostProjection.SetVisible(constructionIsEnabled);
			openProjectFinancialVision.SetVisible(constructionIsEnabled);

			var isAdvancedProjectReportingEnabled = PXAccess.FeatureInstalled<FeaturesSet.advancedProjectReporting>();

			openProjectVariance.SetVisible(isAdvancedProjectReportingEnabled);
			openProjectCashFlow.SetVisible(isAdvancedProjectReportingEnabled);
			openProjectCommittedCostSummary.SetVisible(isAdvancedProjectReportingEnabled);
		}

		public override void Configure(PXScreenConfiguration config)
		{
			WorkflowContext<ProjectOverview, PMProject> context = config.GetScreenConfigurationContext<ProjectOverview, PMProject>();

			context.Categories.CreateNew(MyMessages.FinancialReports, category => category.DisplayName(MyMessages.FinancialReports));
			context.Categories.CreateNew(MyMessages.TimeReports, category => category.DisplayName(MyMessages.TimeReports));
			context.Categories.CreateNew(MyMessages.ProjectInvoices, category => category.DisplayName(MyMessages.ProjectInvoices));
			context.Categories.CreateNew(MyMessages.ProjectKPI, category => category.DisplayName(MyMessages.ProjectKPI));
			context.Categories.CreateNew(MyMessages.ProjectWIP, category => category.DisplayName(MyMessages.ProjectWIP));
			context.Categories.CreateNew(MyMessages.ProjectReports, category => category.DisplayName(MyMessages.ProjectReports));
			context.Categories.CreateNew(MyMessages.ProjectSettings, category => category.DisplayName(MyMessages.ProjectSettings));

			SidePanel.Configure(context);
		}

		public virtual PMCostProjectionByDate GetActualCostProjectionByDate()
			=> GetGenericInquiryData<PMCostProjectionByDate>(
				GenericInquiryScreens.CostProjectionByDate,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID))
				.FirstOrDefault();

		protected virtual void OpenCostProjectionByDateEntryOrGI()
		{
			var data = GetActualCostProjectionByDate();

			if (data == null)
			{
				ProjectAccountingService.NavigateToGenericIquiry(
					GenericInquiryScreens.CostProjectionByDate,
					DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractCD));
			}

			var graph = CreateInstance<ProjectCostProjectionByDateEntry>();
			graph.Document.Current = PMCostProjectionByDate.PK.Find(this, data.RefNbr);

			ProjectAccountingService.NavigateToScreen(graph);
		}

		#region Email Activity
		public class ProjectWipAdjustmentEntry_ActivityDetailsExt : ActivityDetailsExt<ProjectOverview, PMProject, PMProject.noteID>
		{
			public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

			private bool _getAssistantContact = false;
			public override string GetDefaultMailTo()
			{
				var contactID = Base.Project.Current?.OwnerID;

				if (_getAssistantContact)
				{
					contactID = BAccount.PK.Find(Base, Base.Project.Current.AssistantID, PKFindOptions.IncludeDirty)?.DefContactID;
				}

				return Contact.PK.Find(Base, contactID, PKFindOptions.IncludeDirty)?.Address;
			}

			public override void CreateTimeActivity(PXGraph targetGraph, int classID, string activityType)
			{
				base.CreateTimeActivity(targetGraph, classID, activityType);
				ProjectEntry.ProjectEntry_ActivityDetailsExt.CreateProjectTimeActivity(Base, targetGraph, classID);
			}

			public PXAction<PMProject> NewAssistantMailActivity;
			[PXUIField(DisplayName = CR.Messages.CreateEmail)]
			[PXButton(DisplayOnMainToolbar = false, PopupCommand = "RefreshActivities")]
			public virtual IEnumerable newAssistantMailActivity(PXAdapter adapter)
			{
				_getAssistantContact = true;

				// Creates an email activity addreessed to the project manager assistance.
				CreateNewActivityAndRedirect(CRActivityClass.Email, null);

				return adapter.Get();
			}
		}
		#endregion

		#region Views
		[PXFilterable]
		public SelectFrom<PMBillingRecord>
			.LeftJoin<PMProforma>.On<PMProforma.refNbr.IsEqual<PMBillingRecord.proformaRefNbr>.And<PMProforma.corrected.IsEqual<False>>>
			.LeftJoin<ARInvoice>.On<ARInvoice.docType.IsEqual<PMBillingRecord.aRDocType>.And<ARInvoice.refNbr.IsEqual<PMBillingRecord.aRRefNbr>>>
			.View ProformaInvoices;

		public virtual IEnumerable proformaInvoices()
		{
			PXDelegateResult result = new PXDelegateResult
			{
				IsResultFiltered = false,
				IsResultTruncated = false,
				IsResultSorted = true
			};

			var data = Invoices.Select();

			if (!data.Any_())
				return result;

			var totalArInvoice = new ARInvoice();
			var totalProforma = new PMProforma();

			result.Add(new PXResult<PMBillingRecord, PMProforma, ARInvoice>(new PMBillingRecord { RecordID = 0 }, totalProforma, totalArInvoice));

			foreach (PXResult<PMBillingRecord, PMProforma, ARInvoice> record in data)
			{
				result.Add(record);

				var arInvoice = (ARInvoice)record;
				var proforma = (PMProforma)record;

				totalArInvoice.CuryOrigDocAmt = totalArInvoice.CuryOrigDocAmt.GetValueOrDefault() + arInvoice.CuryOrigDocAmt.GetValueOrDefault();
				totalArInvoice.CuryRetainageTotal = totalArInvoice.CuryRetainageTotal.GetValueOrDefault() + arInvoice.CuryRetainageTotal.GetValueOrDefault();
				totalArInvoice.CuryOrigDocAmtWithRetainageTotal = totalArInvoice.CuryOrigDocAmtWithRetainageTotal.GetValueOrDefault() + arInvoice.CuryOrigDocAmtWithRetainageTotal.GetValueOrDefault();
				totalArInvoice.CuryDocBal = totalArInvoice.CuryDocBal.GetValueOrDefault() + arInvoice.CuryDocBal.GetValueOrDefault();
				totalArInvoice.CuryRetainageUnreleasedAmt = totalArInvoice.CuryRetainageUnreleasedAmt.GetValueOrDefault() + arInvoice.CuryRetainageUnreleasedAmt.GetValueOrDefault();
				totalArInvoice.CuryRetainageReleased = totalArInvoice.CuryRetainageReleased.GetValueOrDefault() + arInvoice.CuryRetainageReleased.GetValueOrDefault();
				totalArInvoice.CuryRetainagePaidTotal = totalArInvoice.CuryRetainagePaidTotal.GetValueOrDefault() + arInvoice.CuryRetainagePaidTotal.GetValueOrDefault();
				totalProforma.CuryDocTotal = totalProforma.CuryDocTotal.GetValueOrDefault() + proforma.CuryDocTotal.GetValueOrDefault();
			}

			return result;
		}

		[PXFilterable]
		public SelectFrom<PMRevenueBudget>
			.Where<PMRevenueBudget.projectID.IsEqual<PMProject.contractID.FromCurrent>>.View RevenueBudgetReport;

		public virtual IEnumerable revenueBudgetReport()
		{
			PXDelegateResult result = new PXDelegateResult
			{
				IsResultFiltered = false,
				IsResultTruncated = false,
				IsResultSorted = false
			};

			var data = RevenueBudget.Select();

			if (!data.Any_())
				return result;

			var total = new PMRevenueBudget();

			result.Add(total);

			foreach (PMRevenueBudget item in data)
			{
				AddBudgets(total, item);
				result.Add(item);
			}

			return result;
		}

		[PXFilterable]
		public SelectFrom<PMCostBudget>
			.Where<PMCostBudget.projectID.IsEqual<PMProject.contractID.FromCurrent>>.View CostBudgetReport;

		public virtual IEnumerable costBudgetReport()
		{
			PXDelegateResult result = new PXDelegateResult
			{
				IsResultFiltered = false,
				IsResultTruncated = false,
				IsResultSorted = false
			};

			var data = CostBudget.Select();

			if (!data.Any_())
				return result;

			var total = new PMCostBudget();

			result.Add(total);

			foreach (PMCostBudget item in data)
			{
				AddBudgets(total, item);
				result.Add(item);
			}

			return result;
		}

		protected virtual void AddBudgets(PMBudget totalBudget, PMBudget itemBudget)
		{
			totalBudget.CuryActualAmount = totalBudget.CuryActualAmount.GetValueOrDefault() + itemBudget.CuryActualAmount.GetValueOrDefault();
			totalBudget.CuryAmount = totalBudget.CuryAmount.GetValueOrDefault() + itemBudget.CuryAmount.GetValueOrDefault();
			totalBudget.CuryAmountToInvoice = totalBudget.CuryAmountToInvoice.GetValueOrDefault() + itemBudget.CuryAmountToInvoice.GetValueOrDefault();
			totalBudget.CuryChangeOrderAmount = totalBudget.CuryChangeOrderAmount.GetValueOrDefault() + itemBudget.CuryChangeOrderAmount.GetValueOrDefault();
			totalBudget.CuryCommittedAmount = totalBudget.CuryCommittedAmount.GetValueOrDefault() + itemBudget.CuryCommittedAmount.GetValueOrDefault();
			totalBudget.CuryCommittedInvoicedAmount = totalBudget.CuryCommittedInvoicedAmount.GetValueOrDefault() + itemBudget.CuryCommittedInvoicedAmount.GetValueOrDefault();
			totalBudget.CuryCommittedOpenAmount = totalBudget.CuryCommittedOpenAmount.GetValueOrDefault() + itemBudget.CuryCommittedOpenAmount.GetValueOrDefault();
			totalBudget.CuryCommittedOrigAmount = totalBudget.CuryCommittedOrigAmount.GetValueOrDefault() + itemBudget.CuryCommittedOrigAmount.GetValueOrDefault();
			totalBudget.CuryCostAtCompletion = totalBudget.CuryCostAtCompletion.GetValueOrDefault() + itemBudget.CuryCostAtCompletion.GetValueOrDefault();
			totalBudget.CuryCostProjectionCostAtCompletion = totalBudget.CuryCostProjectionCostAtCompletion.GetValueOrDefault() + itemBudget.CuryCostProjectionCostAtCompletion.GetValueOrDefault();
			totalBudget.CuryCostProjectionCostToComplete = totalBudget.CuryCostProjectionCostToComplete.GetValueOrDefault() + itemBudget.CuryCostProjectionCostToComplete.GetValueOrDefault();
			totalBudget.CuryCostToComplete = totalBudget.CuryCostToComplete.GetValueOrDefault() + itemBudget.CuryCostToComplete.GetValueOrDefault();
			totalBudget.CuryDraftChangeOrderAmount = totalBudget.CuryDraftChangeOrderAmount.GetValueOrDefault() + itemBudget.CuryDraftChangeOrderAmount.GetValueOrDefault();
			totalBudget.CuryDraftRetainedAmount = totalBudget.CuryDraftRetainedAmount.GetValueOrDefault() + itemBudget.CuryDraftRetainedAmount.GetValueOrDefault();
			totalBudget.CuryInclTaxAmount = totalBudget.CuryInclTaxAmount.GetValueOrDefault() + itemBudget.CuryInclTaxAmount.GetValueOrDefault();
			totalBudget.CuryInvoicedAmount = totalBudget.CuryInvoicedAmount.GetValueOrDefault() + itemBudget.CuryInvoicedAmount.GetValueOrDefault();
			totalBudget.CuryLastCostAtCompletion = totalBudget.CuryLastCostAtCompletion.GetValueOrDefault() + itemBudget.CuryLastCostAtCompletion.GetValueOrDefault();
			totalBudget.CuryLastCostToComplete = totalBudget.CuryLastCostToComplete.GetValueOrDefault() + itemBudget.CuryLastCostToComplete.GetValueOrDefault();
			totalBudget.CuryMaxAmount = totalBudget.CuryMaxAmount.GetValueOrDefault() + itemBudget.CuryMaxAmount.GetValueOrDefault();
			totalBudget.CuryRetainedAmount = totalBudget.CuryRetainedAmount.GetValueOrDefault() + itemBudget.CuryRetainedAmount.GetValueOrDefault();
			totalBudget.CuryRevisedAmount = totalBudget.CuryRevisedAmount.GetValueOrDefault() + itemBudget.CuryRevisedAmount.GetValueOrDefault();
			totalBudget.CuryTotalRetainedAmount = totalBudget.CuryTotalRetainedAmount.GetValueOrDefault() + itemBudget.CuryTotalRetainedAmount.GetValueOrDefault();

			totalBudget.ActualAmount = totalBudget.ActualAmount.GetValueOrDefault() + itemBudget.ActualAmount.GetValueOrDefault();
			totalBudget.Amount = totalBudget.Amount.GetValueOrDefault() + itemBudget.Amount.GetValueOrDefault();
			totalBudget.AmountToInvoice = totalBudget.AmountToInvoice.GetValueOrDefault() + itemBudget.AmountToInvoice.GetValueOrDefault();
			totalBudget.ChangeOrderAmount = totalBudget.ChangeOrderAmount.GetValueOrDefault() + itemBudget.ChangeOrderAmount.GetValueOrDefault();
			totalBudget.CommittedAmount = totalBudget.CommittedAmount.GetValueOrDefault() + itemBudget.CommittedAmount.GetValueOrDefault();
			totalBudget.CommittedInvoicedAmount = totalBudget.CommittedInvoicedAmount.GetValueOrDefault() + itemBudget.CommittedInvoicedAmount.GetValueOrDefault();
			totalBudget.CommittedOpenAmount = totalBudget.CommittedOpenAmount.GetValueOrDefault() + itemBudget.CommittedOpenAmount.GetValueOrDefault();
			totalBudget.CommittedOrigAmount = totalBudget.CommittedOrigAmount.GetValueOrDefault() + itemBudget.CommittedOrigAmount.GetValueOrDefault();
			totalBudget.CostAtCompletion = totalBudget.CostAtCompletion.GetValueOrDefault() + itemBudget.CostAtCompletion.GetValueOrDefault();
			totalBudget.CostProjectionCostAtCompletion = totalBudget.CostProjectionCostAtCompletion.GetValueOrDefault() + itemBudget.CostProjectionCostAtCompletion.GetValueOrDefault();
			totalBudget.CostProjectionCostToComplete = totalBudget.CostProjectionCostToComplete.GetValueOrDefault() + itemBudget.CostProjectionCostToComplete.GetValueOrDefault();
			totalBudget.CostToComplete = totalBudget.CostToComplete.GetValueOrDefault() + itemBudget.CostToComplete.GetValueOrDefault();
			totalBudget.DraftChangeOrderAmount = totalBudget.DraftChangeOrderAmount.GetValueOrDefault() + itemBudget.DraftChangeOrderAmount.GetValueOrDefault();
			totalBudget.DraftRetainedAmount = totalBudget.DraftRetainedAmount.GetValueOrDefault() + itemBudget.DraftRetainedAmount.GetValueOrDefault();
			totalBudget.InclTaxAmount = totalBudget.InclTaxAmount.GetValueOrDefault() + itemBudget.InclTaxAmount.GetValueOrDefault();
			totalBudget.InvoicedAmount = totalBudget.InvoicedAmount.GetValueOrDefault() + itemBudget.InvoicedAmount.GetValueOrDefault();
			totalBudget.LastCostAtCompletion = totalBudget.LastCostAtCompletion.GetValueOrDefault() + itemBudget.LastCostAtCompletion.GetValueOrDefault();
			totalBudget.LastCostToComplete = totalBudget.LastCostToComplete.GetValueOrDefault() + itemBudget.LastCostToComplete.GetValueOrDefault();
			totalBudget.MaxAmount = totalBudget.MaxAmount.GetValueOrDefault() + itemBudget.MaxAmount.GetValueOrDefault();
			totalBudget.RetainedAmount = totalBudget.RetainedAmount.GetValueOrDefault() + itemBudget.RetainedAmount.GetValueOrDefault();
			totalBudget.RevisedAmount = totalBudget.RevisedAmount.GetValueOrDefault() + itemBudget.RevisedAmount.GetValueOrDefault();
			totalBudget.TotalRetainedAmount = totalBudget.TotalRetainedAmount.GetValueOrDefault() + itemBudget.TotalRetainedAmount.GetValueOrDefault();
		}

		// Used for chart building
		public SelectFrom<PMCostProjectionByDate>
			.Where<PMCostProjectionByDate.projectID.IsEqual<PMProject.contractID.FromCurrent>
				.And<PMCostProjectionByDate.released.IsEqual<True>>>
			.OrderBy<PMCostProjectionByDate.projectionDate.Asc>.View ReleasedCostProjections;

		public SelectFrom<EPApprovalProcess.EPOwned>
			.OrderBy<EPApprovalProcess.EPOwned.docDate.Desc>.View Approvals;

		public virtual int MaxApprovalRecordsToShow { get; set; } = 5;
		public IEnumerable approvals()
		{
			var query = SelectFrom<EPApprovalProcess.EPOwned>
				.OrderBy<EPApprovalProcess.EPOwned.docDate.Desc>.View.Select(this);

			EntityHelper helper = new EntityHelper(this);
			int recordsCount = 0;
			foreach (EPApprovalProcess.EPOwned item in query)
			{
				if (IsProjectItem(helper.GetEntityRow(item.RefNoteID), Project.Current?.ProjectID))
				{
					yield return item;
					recordsCount++;
				}

				if (MaxApprovalRecordsToShow > 0 && recordsCount == MaxApprovalRecordsToShow)
					yield break;
			}
		}

		// Acuminator disable once PX1076 CallToInternalApi [Justification]
		public virtual bool IsProjectItem(object entity, int? projectID)
			=> entity switch
			{
				APInvoice ap => ap.ProjectID == projectID,
				ARInvoice ar => ar.ProjectID == projectID,
				PMChangeOrder co => co.ProjectID == projectID,
				PMChangeRequest cr => cr.ProjectID == projectID,
				PMCostProjection cpr => cpr.ProjectID == projectID,
				PMCostProjectionByDate cprd => cprd.ProjectID == projectID,
				EPExpenseClaimDetails ecd => ecd.ContractID == projectID,
				PMProforma pf => pf.ProjectID == projectID,
				PMProgressWorksheet ws => ws.ProjectID == projectID,
				PMQuote q => q.ProjectID == projectID,
				POOrder po => po.ProjectID == projectID,
				SOOrder so => so.ProjectID == projectID,
				IProjectHeader ph => ph.ProjectID == projectID,
				_ => false
			};

		public SelectFrom<ARInvoice>
			.InnerJoin<ProjectARTran>
				.On<ProjectARTran.tranType.IsEqual<ARInvoice.docType>
				.And<ProjectARTran.refNbr.IsEqual<ARInvoice.refNbr>>>
			.Where<ProjectARTran.projectID.IsEqual<PMProject.contractID.FromCurrent>>
			.OrderBy<ARInvoice.docDate.Desc>
			.View ArInvoices;

		public virtual int MaxArInvoiceRecordsToShow { get; set; } = 5;
		public virtual IEnumerable arInvoices()
			=> SelectFrom<ARInvoice>
				.InnerJoin<ProjectARTran>
					.On<ProjectARTran.tranType.IsEqual<ARInvoice.docType>
					.And<ProjectARTran.refNbr.IsEqual<ARInvoice.refNbr>>>
				.Where<ProjectARTran.projectID.IsEqual<PMProject.contractID.FromCurrent>>
				.OrderBy<ARInvoice.docDate.Desc>
				.View.SelectWindowed(this, 0, MaxArInvoiceRecordsToShow);
		#endregion

		#region Screen restrictions
		public SelectFrom<Restriction>.View Restrictions;
		public virtual IEnumerable restrictions()
		{
			yield return RestrictionHelper.CreateByScreenAccessRights(GenericInquiryScreens.APBills);
			yield return RestrictionHelper.CreateByScreenAccessRights(GenericInquiryScreens.ARInvoices);
			yield return RestrictionHelper.CreateByScreenAccessRights<CS.FeaturesSet.approvalWorkflow>(OtherScreens.Approvals);

			foreach (var restriction in GetExtraRestrictions())
				yield return restriction;
		}

		public virtual IEnumerable<Restriction> GetExtraRestrictions() => Enumerable.Empty<Restriction>();
		#endregion

		#region TreeView

		public SelectFrom<NavigationTreeViewNode>
			.OrderBy<NavigationTreeViewNode.index.Asc>.View TreeView;
		public virtual IEnumerable treeView()
		{
			if (TreeView.Cache.Cached.Any_())
			{
				return TreeView.Cache.Cached.RowCast<NavigationTreeViewNode>();
			}

			var navigation = GetTree().Concat(GetExtraTreeViewNodes());
			int currentIndex = 0;

			foreach (var node in navigation)
			{
				node.Index = ++currentIndex;
				TreeView.Cache.Hold(node);
			}

			return navigation;
		}

		public virtual IEnumerable<NavigationTreeViewNode> GetTree() => DefaultNavigation.GetNavigationTree();

		public virtual IEnumerable<NavigationTreeViewNode> GetExtraTreeViewNodes() => Enumerable.Empty<NavigationTreeViewNode>();

		#endregion

		#region Scorecards

		public SelectFrom<ScorecardState>.View Scorecards;
		public virtual IEnumerable scorecards()
		{
			yield return GetProjectCompletedScorecard();
			yield return GetGrossProfitAtCompletionScorecard();
			yield return GetGrossProfitToDateScorecard();
			yield return GetMarginToDateScorecard();
			yield return GetProjectedMarginScorecard();
			yield return GetBudgetedRevenueScorecard();
			yield return GetActualRevenueToDateScorecard();
			yield return GetContractBilledScorecard();
			yield return GetOverbillingUnderbillingScorecard();
			yield return GetRevenueBudgetBacklogScorecard();
			yield return GetExpectedRevenueScorecard();
			yield return GetBudgetedCostScorecard();
			yield return GetActualCostsToDateScorecard();
			yield return GetAnticipatedCostScorecard();
			yield return GetOpenCommitmentsScorecard();
			yield return GetCostBudgetBacklogScorecard();
			yield return GetPerformanceScorecard();
			yield return GetRemainingBudgetScorecard();
			yield return GetOutstandingAPBillsScorecard();
			yield return GetPotentialChangeOrders();
			yield return GetOpenProjectIssuesScorecard();
			yield return GetOpenRFIsScorecard();

			foreach (var scorecard in GetExtraScorecards())
				yield return scorecard;
		}

		public virtual IEnumerable<ScorecardState> GetExtraScorecards() => Enumerable.Empty<ScorecardState>();

		#region ProjectCompleted
		public PXAction<PMProject> openProjectCompleted;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenProjectCompleted(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetProjectCompletedScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.ProjectCompleted),
				Name = MyMessages.ProjectCompleted,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.ProjectCompleted)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.ProjectCompleted,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var percent = data.FirstOrDefault()?.CompletedPctTotal ?? 0M;

			result.Value = ValueFormatter.FormatPercent(percent);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region GrossProfitAtCompletion
		public PXAction<PMProject> openGrossProfitAtCompletion;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenGrossProfitAtCompletion(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetGrossProfitAtCompletionScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.GrossProfitAtCompletion),
				Name = MyMessages.GrossProfitAtCompletion,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectAccounting)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.GrossProfitAtCompletion,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			decimal amount = data.FirstOrDefault()?.CuryProjectedMarginTotal ?? 0M; ;

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalIfPositive(amount);

			return result;
		}
		#endregion

		#region GrossProfitToDate
		public PXAction<PMProject> openGrossProfitToDate;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenGrossProfitToDate(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProjectProfitabilityByProject,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetGrossProfitToDateScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.GrossProfitToDate),
				Name = MyMessages.GrossProfitToDate,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectAccounting)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryDataDictionary(
				ScorecardGenericInquiryScreens.GrossProfitToDate,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD))
				.FirstOrDefault();

			var amount = 0M;

			if (data != null)
			{
				amount = data.GetGenericResultValue<decimal>("ProjectHistoryByDate_Formula4a71b92eae83444f9fdd6a2908cf1ed7");
			}

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalIfPositive(amount);

			return result;
		}
		#endregion

		#region MarginToDate
		public PXAction<PMProject> openMarginToDate;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenMarginToDate(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProjectProfitabilityByProject,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetMarginToDateScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.MarginToDate),
				Name = MyMessages.MarginToDate,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectAccounting)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryDataDictionary(
				ScorecardGenericInquiryScreens.GrossProfitToDate,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD))
				.FirstOrDefault();

			decimal percent = 0;

			if (data != null)
			{
				percent = data.GetGenericResultValue<decimal>("ProjectHistoryByDate_Formulafbf33e89568b49f5acfe9994febb3577");
			}

			result.Value = ValueFormatter.FormatPercent(percent);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region ProjectedMargin
		public PXAction<PMProject> openProjectedMargin;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenProjectedMargin(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetProjectedMarginScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.ProjectedMargin),
				Name = MyMessages.ProjectedMargin,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectAccounting)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.ProjectedMargin,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var percent = data.FirstOrDefault()?.ProjectedMarginPctTotal ?? 0M;

			result.Value = ValueFormatter.FormatPercent(percent);
			result.Level = LevelHelper.NormalIfPositive(percent);

			return result;
		}
		#endregion

		#region BudgetedRevenue
		public PXAction<PMProject> openBudgetedRevenue;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenBudgetedRevenue(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProjectProfitabilityByProject,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetBudgetedRevenueScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.BudgetedRevenue),
				Name = MyMessages.BudgetedRevenue,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectAccounting)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryDataDictionary(
				ScorecardGenericInquiryScreens.GrossProfitToDate,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD))
				.FirstOrDefault();

			var amount = 0M;

			if (data != null)
			{
				amount = data.GetGenericResultValue<decimal>("BudgetHistory_Formula4034c5f5942c4a0eade7e4c61d2983bf");
			}

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region ActualRevenueToDate
		public PXAction<PMProject> openActualRevenueToDate;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenActualRevenueToDate(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProjectProfitabilityByProject,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetActualRevenueToDateScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.ActualRevenueToDate),
				Name = MyMessages.ActualRevenueToDate,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectAccounting)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryDataDictionary(
				ScorecardGenericInquiryScreens.GrossProfitToDate,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD))
				.FirstOrDefault();

			var amount = 0M;

			if (data != null)
			{
				amount = data.GetGenericResultValue<decimal>("ProjectHistoryByDate_Formulaa812d4fd79e84e9aa22b05e50ecefb8f");
			}

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region ContractBilled
		public PXAction<PMProject> openContractBilled;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenContractBilled(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProjectProfitabilityByProject,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetContractBilledScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.ContractBilled),
				Name = MyMessages.ContractBilled,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectAccounting)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryDataDictionary(
				ScorecardGenericInquiryScreens.GrossProfitToDate,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD))
				.FirstOrDefault();

			var percent = 0M;

			if (data != null)
			{
				var billedContract = data.GetGenericResultValue<decimal>("ProjectHistoryByDate_Formulaa812d4fd79e84e9aa22b05e50ecefb8f");
				var revisedContract = data.GetGenericResultValue<decimal>("BudgetHistory_Formula4034c5f5942c4a0eade7e4c61d2983bf");

				if (revisedContract != 0M)
				{
					percent = Math.Round(billedContract / revisedContract * 100M, 2);
				}
			}

			result.Value = ValueFormatter.FormatPercent(percent);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region OverbillingUnderbilling
		public PXAction<PMProject> openOverbillingUnderbilling;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenOverbillingUnderbilling(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetOverbillingUnderbillingScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.OverbillingUnderbilling),
				Name = MyMessages.OverbillingUnderbilling,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.OverbillingUnderbilling)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.OverbillingUnderbilling,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var amount = data.FirstOrDefault()?.CuryOverbillingAmountTotal.GetValueOrDefault() ?? 0M;

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalIfNonNegative(amount);

			return result;
		}
		#endregion

		#region RevenueBudgetBacklog
		public PXAction<PMProject> openRevenueBudgetBacklog;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenRevenueBudgetBacklog(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				ScorecardGenericInquiryScreens.RevenueBudgetBacklog,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetRevenueBudgetBacklogScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.RevenueBudgetBacklog),
				Name = MyMessages.RevenueBudgetBacklog,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.RevenueBudgetBacklog)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.RevenueBudgetBacklog,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var amount = data.FirstOrDefault()?.CuryRevenueBudgetBacklogAmountTotal.GetValueOrDefault() ?? 0M;

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region ExpectedRevenue
		public PXAction<PMProject> openExpectedRevenue;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenExpectedRevenue(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				ScorecardGenericInquiryScreens.ExpectedRevenue,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetExpectedRevenueScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.ExpectedRevenue),
				Name = MyMessages.ExpectedRevenue,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.ExpectedRevenue)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.ExpectedRevenue,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var amount = data.FirstOrDefault()?.CuryRevenueExpectedAmountTotal.GetValueOrDefault() ?? 0M;

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region BudgetedCost
		public PXAction<PMProject> openBudgetedCost;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenBudgetedCost(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetBudgetedCostScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.BudgetedCost),
				Name = MyMessages.BudgetedCost,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.BudgetedCost)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.BudgetedCost,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var amount = data.FirstOrDefault()?.CuryBudgetedAmountTotal.GetValueOrDefault() ?? 0M;

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region ActualCostsToDate
		public PXAction<PMProject> openActualCostsToDate;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenActualCostsToDate(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetActualCostsToDateScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.ActualCostsToDate),
				Name = MyMessages.ActualCostsToDate,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.ActualCostsToDate)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.ActualCostsToDate,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var amount = data.FirstOrDefault()?.CuryActualAmountTotal.GetValueOrDefault() ?? 0M;

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region AnticipatedCost
		public PXAction<PMProject> openAnticipatedCost;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenAnticipatedCost(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetAnticipatedCostScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.AnticipatedCost),
				Name = MyMessages.AnticipatedCost,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.AnticipatedCost)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.AnticipatedCost,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var row = data.FirstOrDefault();

			var amount = row?.CuryCompletedAmountTotal.GetValueOrDefault() ?? 0M;
			var actualAmount = row?.CuryActualAmountTotal.GetValueOrDefault() ?? 0M; 

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalIfNonNegative(actualAmount - amount);

			return result;
		}
		#endregion

		#region OpenCommitments
		public PXAction<PMProject> openOpenCommitments;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenOpenCommitments(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetOpenCommitmentsScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.OpenCommitments),
				Name = MyMessages.OpenCommitments,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.OpenCommitments)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.OpenCommitments,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var row = data.FirstOrDefault();

			var amount = row?.CuryCommitmentOpenAmountTotal.GetValueOrDefault() ?? 0M;

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalNonConditional();

			return result;
		}
		#endregion

		#region CostBudgetBacklog
		public PXAction<PMProject> openCostBudgetBacklog;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenCostBudgetBacklog(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				ScorecardGenericInquiryScreens.CostBudgetBacklog,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetCostBudgetBacklogScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.CostBudgetBacklog),
				Name = MyMessages.CostBudgetBacklog,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.CostBudgetBacklog)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.CostBudgetBacklog,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var amount = data.FirstOrDefault()?.CuryBudgetBacklogAmountTotal.GetValueOrDefault() ?? 0M;

			result.Value = ValueFormatter.FormatAmount(amount);
			result.Level = LevelHelper.NormalIfPositive(amount);

			return result;
		}
		#endregion

		#region Performance
		public PXAction<PMProject> openPerformance;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenPerformance(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetPerformanceScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.Performance),
				Name = MyMessages.Performance,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.Performance)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.Performance,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var percent = data.FirstOrDefault()?.PerformanceTotal ?? 0M;

			result.Value = ValueFormatter.FormatPercent(percent);
			result.Level = LevelHelper.NormalIfLessThen(percent, 100);

			return result;
		}
		#endregion

		#region RemainingBudget
		public PXAction<PMProject> openRemainingBudget;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenRemainingBudget(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		protected virtual ScorecardState GetRemainingBudgetScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.RemainingBudget),
				Name = MyMessages.RemainingBudget,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.Construction) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.RemainingBudget)
			};

			if (result.Disabled == true)
				return result;

			var data = GetGenericInquiryData<PMCostProjectionByDate>(
				ScorecardGenericInquiryScreens.RemainingBudget,
				DataViewFilter.Create<GenericInquiryAliases.Document, PMCostProjectionByDate.projectID>(PXCondition.EQ, Project.Current.ContractID));

			var row = data.FirstOrDefault();
			var percent = 0M;

			if (row != null)
			{
				var revisedBudgetedCost = row.CuryBudgetedAmountTotal.GetValueOrDefault();
				if (revisedBudgetedCost != decimal.Zero)
				{
					percent = Math.Round((revisedBudgetedCost - row.CuryActualAmountTotal.GetValueOrDefault()) / revisedBudgetedCost * 100M, 2);
				}
			}

			result.Value = ValueFormatter.FormatPercent(percent);
			result.Level = LevelHelper.NormalIfPositive(percent);

			return result;
		}
		#endregion

		#region OutstandingAPBills
		public PXAction<PMProject> openOutstandingAPBills;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenOutstandingAPBills(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				ScorecardGenericInquiryScreens.OutstandingAPBills,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		protected virtual ScorecardState GetOutstandingAPBillsScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.OutstandingAPBills),
				Name = MyMessages.OutstandingAPBills,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectAccounting)
			};

			if (result.Disabled == true)
				return result;

			var count = GetGenericInquiryRecordsCount(
				ScorecardGenericInquiryScreens.OutstandingAPBills,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			result.Value = ValueFormatter.FormatAmount(count);
			result.Level = LevelHelper.NormalIfZero(count);

			return result;
		}
		#endregion

		#region PotentialChangeOrders
		public PXAction<PMProject> openPotentialChangeOrders;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenPotentialChangeOrders(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				ScorecardGenericInquiryScreens.PotentialChangeOrders,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD),
				DataViewFilter.Create<PMChangeOrder, PMChangeOrder.status>(PXCondition.EQ, new string[] { ChangeOrderStatus.OnHold, ChangeOrderStatus.Open, ChangeOrderStatus.PendingApproval }));

			return adapter.Get();
		}

		protected virtual ScorecardState GetPotentialChangeOrders()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.PotentialChangeOrders),
				Name = MyMessages.PotentialChangeOrders,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ChangeOrders)
			};

			if (result.Disabled == true)
				return result;

			var count = GetGenericInquiryRecordsCount(
				ScorecardGenericInquiryScreens.PotentialChangeOrders,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD),
				DataViewFilter.Create<PMChangeOrder, PMChangeOrder.status>(PXCondition.EQ, new string[] { ChangeOrderStatus.OnHold, ChangeOrderStatus.Open, ChangeOrderStatus.PendingApproval }));

			result.Value = ValueFormatter.FormatAmount(count);
			result.Level = LevelHelper.NormalIfZero(count);

			return result;
		}
		#endregion

		#region OpenProjectIssues
		public PXAction<PMProject> openOpenProjectIssues;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenOpenProjectIssues(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				ScorecardGenericInquiryScreens.OpenProjectIssues,
				DataViewFilter.Create<GenericInquiryAliases.ProjectIssue, GenericInquiryAliases.ProjectIssue.ProjectId>(PXCondition.EQ, Project.Current.ContractCD),
				DataViewFilter.Create<GenericInquiryAliases.ProjectIssue, GenericInquiryAliases.ProjectIssue.status>(PXCondition.EQ, "O"));

			return adapter.Get();
		}

		protected virtual ScorecardState GetOpenProjectIssuesScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.OpenProjectIssues),
				Name = MyMessages.OpenProjectIssues,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectManagement) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.OpenProjectIssues)
			};

			if (result.Disabled == true)
				return result;

			var count = GetGenericInquiryRecordsCount(
				ScorecardGenericInquiryScreens.OpenProjectIssues,
				DataViewFilter.Create<GenericInquiryAliases.ProjectIssue, GenericInquiryAliases.ProjectIssue.ProjectId>(PXCondition.EQ, Project.Current.ContractID),
				DataViewFilter.Create<GenericInquiryAliases.ProjectIssue, GenericInquiryAliases.ProjectIssue.status>(PXCondition.EQ, "O"));

			result.Value = ValueFormatter.FormatAmount(count);
			result.Level = LevelHelper.NormalIfZero(count);

			return result;
		}
		#endregion

		#region OpenRFIs
		public PXAction<PMProject> openOpenRFIs;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenOpenRFIs(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				ScorecardGenericInquiryScreens.OpenRFIs,
				DataViewFilter.Create<GenericInquiryAliases.RFI, GenericInquiryAliases.RFI.ProjectId>(PXCondition.EQ, Project.Current.ContractCD),
				DataViewFilter.Create<GenericInquiryAliases.RFI, GenericInquiryAliases.RFI.status>(PXCondition.NE, "C"));

			return adapter.Get();
		}

		protected virtual ScorecardState GetOpenRFIsScorecard()
		{
			var result = new ScorecardState
			{
				Key = nameof(MyMessages.OpenRFIs),
				Name = MyMessages.OpenRFIs,
				Disabled = FeatureSetHelper.IsProjectFeatureDisabled(ProjectFeatureSet.ProjectManagement) || !PXAccess.VerifyRights(ScorecardGenericInquiryScreens.OpenRFIs)
			};

			if (result.Disabled == true)
				return result;

			var count = GetGenericInquiryRecordsCount(
				ScorecardGenericInquiryScreens.OpenRFIs,
				DataViewFilter.Create<GenericInquiryAliases.RFI, GenericInquiryAliases.RFI.ProjectId>(PXCondition.EQ, Project.Current.ContractID),
				DataViewFilter.Create<GenericInquiryAliases.RFI, GenericInquiryAliases.RFI.status>(PXCondition.NE, "C"));

			result.Value = ValueFormatter.FormatAmount(count);
			result.Level = LevelHelper.NormalIfZero(count);

			return result;
		}
		#endregion

		#endregion

		#region Charts
		public SelectFrom<ChartPoint>.View.ReadOnly BudgetVsActualChart;
		public virtual IEnumerable budgetVsActualChart()
		{
			PXDelegateResult result = new PXDelegateResult
			{
				IsResultFiltered = true,
				IsResultTruncated = true,
				IsResultSorted = true
			};

			int index = 0;
			foreach (PMCostProjectionByDate costProjection in ReleasedCostProjections.Select())
			{
				var pointName = $"{costProjection.ProjectionDate:d}";
				index++;

				result.Add(new ChartPoint
				{
					GraphKey = "Budget",
					PointName = pointName,
					PointIndex = index,
					PointValue = costProjection.CuryBudgetedAmountTotal
				});

				result.Add(new ChartPoint
				{
					GraphKey = "Actual",
					PointName = pointName,
					PointIndex = index,
					PointValue = costProjection.CuryActualAmountTotal
				});
			}

			return result;
		}
		#endregion

		#region Reports 'Open' actions
		public PXAction<PMProject> openProjectVariance;
		[PXUIField(DisplayName = "Project Variance", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton(Category = MyMessages.ProjectKPI)]
		public virtual IEnumerable OpenProjectVariance(PXAdapter adapter)
		{
			var urlParameters = new Dictionary<string, string>()
			{
				["VarianceSource_Project"] = Project.Current?.ContractCD,
			};
			ProjectAccountingService.NavigateToGenericIquiry(GenericInquiryScreens.ProjectVariance, urlParameters);

			return adapter.Get();
		}

		public PXAction<PMProject> openProjectCashFlow;
		[PXUIField(DisplayName = "Project Cash Flow", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton(Category = MyMessages.ProjectKPI)]
		public virtual IEnumerable OpenProjectCashFlow(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(GenericInquiryScreens.ProjectCashFlow,
				DataViewFilter.Create<GenericInquiryAliases.Project, PMProject.contractCD>(PXCondition.EQ, Project.Current?.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> openProjectCommittedCostSummary;
		[PXUIField(DisplayName = "Project Committed Cost Summary", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton(Category = MyMessages.ProjectKPI)]
		public virtual IEnumerable OpenProjectCommittedCostSummary(PXAdapter adapter)
		{
			var urlParameters = new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			};
			ProjectAccountingService.NavigateToGenericIquiry(GenericInquiryScreens.ProjectCommittedCostSummary, urlParameters);

			return adapter.Get();
		}

		public PXAction<PMProject> openCostProjection;
		[PXUIField(DisplayName = "Cost Projection by Date", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectWIP)]
		public virtual IEnumerable OpenCostProjection(PXAdapter adapter)
		{
			OpenCostProjectionByDateEntryOrGI();

			return adapter.Get();
		}

		public PXAction<PMProject> openWipAdjustments;
		[PXUIField(DisplayName = "Project WIP Adjustment", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectWIP)]
		public virtual IEnumerable OpenWipAdjustments(PXAdapter adapter)
		{
			var graph = CreateInstance<ProjectWipAdjustmentEntry>();
			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<PMProject> openPM652500;
		[PXUIField(DisplayName = "Project WIP Detail", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectWIP)]
		public virtual IEnumerable OpenPM652500(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("PM652500", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openProjectTransactionDetails;
		[PXUIField(DisplayName = "Project Transaction Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectReports)]
		public virtual IEnumerable OpenProjectTransactionDetails(PXAdapter adapter)
		{
			TransactionInquiry graph = CreateInstance<TransactionInquiry>();
			graph.Filter.Current.ProjectID = Project.Current.ProjectID;

			ProjectAccountingService.NavigateToScreen(graph);
			return adapter.Get();
		}

		public PXAction<PMProject> openProjectFinancialVision;
		[PXUIField(DisplayName = "Project Financial Vision", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectReports)]
		public virtual IEnumerable OpenProjectFinancialVision(PXAdapter adapter)
		{
			ProjectDateSensitiveCostsInquiry graph = CreateInstance<ProjectDateSensitiveCostsInquiry>();
			graph.Revision.Current.ProjectID = Project.Current.ProjectID;

			ProjectAccountingService.NavigateToScreen(graph);
			return adapter.Get();
		}

		public PXAction<PMProject> openSC644000;
		[PXUIField(DisplayName = "Subcontract Audit", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectReports)]
		public virtual IEnumerable OpenSC644000(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("SC644000", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openPM650000;
		[PXUIField(DisplayName = "Substantiated Billing", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectInvoices)]
		public virtual IEnumerable OpenPM650000(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("PM650000", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openPM650050;
		[PXUIField(DisplayName = "Substantiated Billing: Consolidated", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectInvoices)]
		public virtual IEnumerable OpenPM650050(PXAdapter adapter)
		{
			SubstantiatedBilling graph = CreateInstance<SubstantiatedBilling>();
			graph.MasterView.Current.ProjectID = Project.Current.ProjectID;

			ProjectAccountingService.NavigateToScreen(graph);
			return adapter.Get();
		}

		public PXAction<PMProject> openAR634100;
		[PXUIField(DisplayName = "AR Documents by Project", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.FinancialReports)]
		public virtual IEnumerable OpenAR634100(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("AR634100", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openAP634100;
		[PXUIField(DisplayName = "AP Documents by Project", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.FinancialReports)]
		public virtual IEnumerable OpenAP634100(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("AP634100", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openAR631200;
		[PXUIField(DisplayName = "AR Aging by Project", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.FinancialReports)]
		public virtual IEnumerable OpenAR631200(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("AR631200", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openAP631200;
		[PXUIField(DisplayName = "AP Aging by Project", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.FinancialReports)]
		public virtual IEnumerable OpenAP631200(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("AP631200", new Dictionary<string, string>()
			{
				["ProjectCD"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openAR630600;
		[PXUIField(DisplayName = "AR Aged Period-Sensitive by Project", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.FinancialReports)]
		public virtual IEnumerable OpenAR630600(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("AR630600", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openAP630600;
		[PXUIField(DisplayName = "AP Aged Period-Sensitive by Project", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.FinancialReports)]
		public virtual IEnumerable OpenAP630600(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("AP630600", new Dictionary<string, string>()
			{
				["ProjectCD"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openPM650500;
		[PXUIField(DisplayName = "Construction Bonding", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.FinancialReports)]
		public virtual IEnumerable OpenPM650500(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("PM650500", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openPM622000;
		[PXUIField(DisplayName = "Employee Hours", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.TimeReports)]
		public virtual IEnumerable OpenPM622000(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToReport("PM622000", new Dictionary<string, string>()
			{
				["ProjectID"] = Project.Current?.ContractCD,
			});

			return adapter.Get();
		}

		public PXAction<PMProject> openProjectEntry;
		[PXUIField(DisplayName = "Edit Budget", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(Category = MyMessages.ProjectSettings, DisplayOnMainToolbar = true, Connotation = ActionConnotation.Success)]
		public virtual IEnumerable OpenProjectEntry(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToProjectScreen(Project.Current?.ContractID, Messages.Project, PXBaseRedirectException.WindowMode.Same);

			return adapter.Get();
		}

		public PXAction<PMProject> openARInvoices;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable OpenARInvoices(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(GenericInquiryScreens.ARInvoices,
				DataViewFilter.Create<ARInvoice, ARInvoice.projectID>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> openAPInvoices;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable OpenAPInvoices(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(GenericInquiryScreens.APBills,
				DataViewFilter.Create<APInvoice, APInvoice.projectID>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> openApprovals;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable OpenApprovals(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToScreen(CreateInstance<EPApprovalProcess>());

			return adapter.Get();
		}
		#endregion

		#region Other 'Open' actions
		public PXAction<ARInvoice> openArInvoice;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable OpenArInvoice(PXAdapter adapter)
		{
			var invoice = ArInvoices.Current;
			if (invoice == null)
				return adapter.Get();

			var graph = CreateInstance<ARInvoiceEntry>();
			graph.Document.Current = ARInvoice.PK.Find(graph, invoice);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<EPApprovalProcess.EPOwned> openApprovalEntity;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable OpenApprovalEntity(PXAdapter adapter)
		{
			EPApprovalProcess.OnEditDetail(this, Approvals.Current, PXRedirectHelper.WindowMode.New);
			return adapter.Get();
		}

		public PXAction<PMProject> openProjectTasks;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenProjectTasks(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProjectTasks,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}

		public PXAction<PMProject> openProFormaInvoices;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable OpenProFormaInvoices(PXAdapter adapter)
		{
			ProjectAccountingService.NavigateToGenericIquiry(
				GenericInquiryScreens.ProFormaInvoices,
				DataViewFilter.Create<PMProject, PMProject.contractCD>(PXCondition.EQ, Project.Current.ContractCD));

			return adapter.Get();
		}
		#endregion

		#region 'Create' actions

		public PXAction<PMProject> createProjectTask;
		[PXUIField(DisplayName = "Create Project Task", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public IEnumerable CreateProjectTask(PXAdapter adapter)
		{
			var graph = CreateInstance<ProjectTaskEntry>();
			graph.Task.Insert();
			graph.Task.SetValueExt<PMTask.projectID>(graph.Task.Current, Project.Current?.ProjectID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		#endregion

		#region Event handlers
		protected virtual void _(Events.FieldSelecting<PMProject, PMProject.siteAddressID> e)
		{
			PMSiteAddress address = SelectFrom<PMSiteAddress>
				.Where<PMSiteAddress.addressID.IsEqual<PMProject.siteAddressID.FromCurrent>>
				.View.Select(this);

			var addressText = !string.IsNullOrWhiteSpace(address?.AddressLine1) ? $"{address.AddressLine1}, {address.City}, {address.State}, {address.PostalCode}, {address.CountryID}" : "";

			e.ReturnState = PXFieldState.CreateInstance(addressText, typeof(string));
		}

		protected virtual void _(Events.RowSelected<PMProject> e)
		{
			var isNewProject = IsNewProject();

			openProjectEntry.SetEnabled(!isNewProject);
			createProjectTask.SetEnabled(!isNewProject && !ProjectHasOneOfTheStatuses(ProjectStatus.Completed, ProjectStatus.Cancelled, ProjectStatus.Rejected));

			var costCommitmentTrackingEnabled = CostCommitmentTrackingEnabled();
			var changeOrderEnabled = PXAccess.FeatureInstalled<FeaturesSet.changeOrder>() && Project.Current?.ChangeOrderWorkflow == true;
			bool payByLine = PXAccess.FeatureInstalled<FeaturesSet.paymentsByLines>();

			// PMTask
			foreach (var field in GetHiddenTaskFields())
			{
				PXUIFieldAttribute.SetVisible(Tasks.Cache, field.Name, false);
			}

			PXUIFieldAttribute.SetVisible<PMTask.defaultCostCodeID>(Tasks.Cache, null, CostCodeAttribute.UseCostCode());

			// PMCostBudget
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyCommittedAmount>(CostBudget.Cache, null, costCommitmentTrackingEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.committedQty>(CostBudget.Cache, null, costCommitmentTrackingEnabled && CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyCommittedOrigAmount>(CostBudget.Cache, null, costCommitmentTrackingEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.committedOrigQty>(CostBudget.Cache, null, costCommitmentTrackingEnabled && CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyCommittedCOAmount>(CostBudget.Cache, null, changeOrderEnabled && costCommitmentTrackingEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.committedCOQty>(CostBudget.Cache, null, changeOrderEnabled && costCommitmentTrackingEnabled && CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyCommittedInvoicedAmount>(CostBudget.Cache, null, costCommitmentTrackingEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.committedInvoicedQty>(CostBudget.Cache, null, costCommitmentTrackingEnabled && CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyCommittedOpenAmount>(CostBudget.Cache, null, costCommitmentTrackingEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.committedOpenQty>(CostBudget.Cache, null, costCommitmentTrackingEnabled && CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.committedReceivedQty>(CostBudget.Cache, null, costCommitmentTrackingEnabled && CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyActualPlusOpenCommittedAmount>(CostBudget.Cache, null, costCommitmentTrackingEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyVarianceAmount>(CostBudget.Cache, null, costCommitmentTrackingEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.inventoryID>(CostBudget.Cache, null, (ProxyIsActive || e.Row.CostBudgetLevel == BudgetLevels.Item || e.Row.CostBudgetLevel == BudgetLevels.Detail) && CostBudgetIsEditable());
			PXUIFieldAttribute.SetVisible<PMCostBudget.costCodeID>(CostBudget.Cache, null, (ProxyIsActive || e.Row.CostBudgetLevel == BudgetLevels.CostCode || e.Row.CostBudgetLevel == BudgetLevels.Detail) && CostBudgetIsEditable());
			PXUIFieldAttribute.SetVisible<PMCostBudget.revenueInventoryID>(CostBudget.Cache, null, (ProxyIsActive || e.Row.CostBudgetLevel == BudgetLevels.Item || e.Row.CostBudgetLevel == BudgetLevels.Detail) && CostBudgetIsEditable());
			PXUIFieldAttribute.SetVisible<PMCostBudget.revenueTaskID>(CostBudget.Cache, null, CostBudgetIsEditable());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyUnitRate>(CostBudget.Cache, null, CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.qty>(CostBudget.Cache, null, CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.revisedQty>(CostBudget.Cache, null, CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.actualQty>(CostBudget.Cache, null, CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.uOM>(CostBudget.Cache, null, CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.isProduction>(CostBudget.Cache, null, CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.accountGroupID>(CostBudget.Cache, null, !IsCostGroupByTask());
			PXUIFieldAttribute.SetVisible<PMCostBudget.draftChangeOrderQty>(CostBudget.Cache, null, changeOrderEnabled && CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyDraftChangeOrderAmount>(CostBudget.Cache, null, changeOrderEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.changeOrderQty>(CostBudget.Cache, null, changeOrderEnabled && CostQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyChangeOrderAmount>(CostBudget.Cache, null, changeOrderEnabled);
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyLastCostAtCompletion>(CostBudget.Cache, null, ProductivityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyCostAtCompletion>(CostBudget.Cache, null, ProductivityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyLastCostToComplete>(CostBudget.Cache, null, ProductivityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.curyCostToComplete>(CostBudget.Cache, null, ProductivityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.lastPercentCompleted>(CostBudget.Cache, null, ProductivityVisible());
			PXUIFieldAttribute.SetVisible<PMCostBudget.percentCompleted>(CostBudget.Cache, null, ProductivityVisible());

			//PMRevenueBudget
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyCommittedAmount>(RevenueBudget.Cache, null, false);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.committedQty>(RevenueBudget.Cache, null, false);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyCommittedInvoicedAmount>(RevenueBudget.Cache, null, false);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.committedInvoicedQty>(RevenueBudget.Cache, null, false);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyCommittedOpenAmount>(RevenueBudget.Cache, null, false);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.committedOpenQty>(RevenueBudget.Cache, null, false);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.committedReceivedQty>(RevenueBudget.Cache, null, false);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyActualPlusOpenCommittedAmount>(RevenueBudget.Cache, null, false);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.inventoryID>(RevenueBudget.Cache, null, RevenueBudgetIsEditable() && (ProxyIsActive || e.Row.BudgetLevel == BudgetLevels.Item || e.Row.BudgetLevel == BudgetLevels.Detail));
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.costCodeID>(RevenueBudget.Cache, null, RevenueBudgetIsEditable() && (ProxyIsActive || e.Row.BudgetLevel == BudgetLevels.CostCode || e.Row.BudgetLevel == BudgetLevels.Detail));
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.draftChangeOrderQty>(RevenueBudget.Cache, null, changeOrderEnabled && RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyDraftChangeOrderAmount>(RevenueBudget.Cache, null, changeOrderEnabled);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.changeOrderQty>(RevenueBudget.Cache, null, changeOrderEnabled && RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyChangeOrderAmount>(RevenueBudget.Cache, null, changeOrderEnabled);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyPrepaymentAmount>(RevenueBudget.Cache, null, PrepaymentVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyPrepaymentInvoiced>(RevenueBudget.Cache, null, PrepaymentVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyPrepaymentAvailable>(RevenueBudget.Cache, null, PrepaymentVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.prepaymentPct>(RevenueBudget.Cache, null, PrepaymentVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.limitQty>(RevenueBudget.Cache, null, false && RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.maxQty>(RevenueBudget.Cache, null, false && RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.limitAmount>(RevenueBudget.Cache, null, LimitsVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyMaxAmount>(RevenueBudget.Cache, null, LimitsVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyUnitRate>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.qty>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.revisedQty>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.actualQty>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.uOM>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.isProduction>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.accountGroupID>(RevenueBudget.Cache, null, !IsRevenueGroupByTask());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.completedPct>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.taxCategoryID>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.qtyToInvoice>(RevenueBudget.Cache, null, RevenueQuantityVisible());
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.invoicedQty>(RevenueBudget.Cache, null, RevenueQuantityVisible());

			PXUIFieldAttribute.SetVisible<PMRevenueBudget.retainagePct>(RevenueBudget.Cache, null, e.Row.RetainageMode != RetainageModes.Contract && e.Row.SteppedRetainage != true);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyDraftRetainedAmount>(RevenueBudget.Cache, null, payByLine);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyRetainedAmount>(RevenueBudget.Cache, null, payByLine);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyTotalRetainedAmount>(RevenueBudget.Cache, null, payByLine);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.retainageMaxPct>(RevenueBudget.Cache, null, e.Row.RetainageMode == RetainageModes.Line);
			PXUIFieldAttribute.SetVisible<PMRevenueBudget.curyCapAmount>(RevenueBudget.Cache, null, e.Row.RetainageMode == RetainageModes.Line);
		}

		protected virtual void _(Events.RowSelected<PMTask> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PMCostBudget> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PMRevenueBudget> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}

		protected virtual void _(Events.RowSelected<PMBillingRecord> e)
		{
			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;
		}
		#endregion

		#region Data Queries based on GI
		public IEnumerable<T> GetGenericInquiryData<T>(string giScreenID, params DataViewFilter[] filters)
			where T : class, IBqlTable, new()
			=> GetGenericInquiryDataDictionary(giScreenID, filters).Select(x => x.GetValue<T>());

		public IEnumerable<IDictionary<string, object>> GetGenericInquiryDataDictionary(string giScreenID, params DataViewFilter[] filters)
			=> GetGenericInquiryCachedDataDictionary(giScreenID, ToFilterRows(filters));

		private static PXFilterRow[] ToFilterRows(DataViewFilter[] filters)
			=> filters.SelectMany(x => x.ToFilterArray()).ToArray();

		private IDictionary<string, IEnumerable<IDictionary<string, object>>> _queryGiCache = new Dictionary<string, IEnumerable<IDictionary<string, object>>>();
		private IEnumerable<IDictionary<string, object>> GetGenericInquiryCachedDataDictionary(string giScreenID, PXFilterRow[] filters)
		{
			var queryKey = $"{giScreenID}: {GetFiltersKey(filters)}";
			if (_queryGiCache.TryGetValue(queryKey, out var queryResult))
			{
				return queryResult;
			}

			return GetGenericInquiryDataDictionary(giScreenID, filters);
		}

		// We need to use the existing GI to avoid creating a lot of custom queries.
		// Acuminator disable once PX1076 CallToInternalApi [Justification]
		private IDictionary<string, PXGenericInqGrph> _giCache = new Dictionary<string, PXGenericInqGrph>();
		private IEnumerable<IDictionary<string, object>> GetGenericInquiryDataDictionary(string giScreenID, PXFilterRow[] filters)
		{
			if (!_giCache.TryGetValue(giScreenID, out var gi))
				// Acuminator disable once PX1076 CallToInternalApi [Justification]
				_giCache.Add(giScreenID, gi = PXGenericInqGrph.CreateInstance(giScreenID));

			// Acuminator disable once PX1076 CallToInternalApi [Justification]
			var data = GetGenericInquiryData(gi, filters);

			foreach (GenericResult row in data)
			{
				yield return row.Values;
			}
		}

		public int GetGenericInquiryRecordsCount(string giScreenID, params DataViewFilter[] filters)
			=> GetGenericInquiryRecordsCount(giScreenID, ToFilterRows(filters));

		private int GetGenericInquiryRecordsCount(string giScreenID, PXFilterRow[] filters)
		{
			// Acuminator disable once PX1076 CallToInternalApi [Justification]
			if (!_giCache.TryGetValue(giScreenID, out var gi))
				// Acuminator disable once PX1076 CallToInternalApi [Justification]
				_giCache.Add(giScreenID, gi = PXGenericInqGrph.CreateInstance(giScreenID));

			return GetGenericInquiryData(gi, filters).Count();
		}

		// Acuminator disable once PX1076 CallToInternalApi [Justification]
		private IEnumerable<object> GetGenericInquiryData(PXGenericInqGrph gi, PXFilterRow[] filters)
		{
			int start = 0, total = 0;

			// Acuminator disable once PX1076 CallToInternalApi [Justification]
			return gi.Results
						 .View
						 .Select(
							null, null, null, null, null,
							filters?.Length > 0 ? filters : null,
							ref start,
							PXView.MaximumRows,
							ref total);
		}

		private string GetFiltersKey(PXFilterRow[] filters)
			=> filters == null ? string.Empty : string.Join(";", filters.Select(GetFilterKey));

		private string GetFilterKey(PXFilterRow filter)
			=> $"[{filter.DataField}]IF({filter.Condition})[{filter.Value}|{filter.Value2}]";
		#endregion
	}

	public static class GIDataHelper
	{
		public static T GetValue<T>(this IDictionary<string, object> dataDictionary)
			where T : new()
			=> (T)dataDictionary.Values.FirstOrDefault(x => x is T) ?? new T();

		public static IDictionary<string, object> GetGenericResult(this IDictionary<string, object> dataDictionary)
			=> dataDictionary.GetValue<Dictionary<string, object>>();

		public static T GetGenericResultValue<T>(this IDictionary<string, object> dataDictionary, string keyPrefix)
			=> (T)dataDictionary.GetValue<Dictionary<string, object>>()?.FirstOrDefault(x => x.Value is T && x.Key.StartsWith(keyPrefix, StringComparison.OrdinalIgnoreCase)).Value ?? default;

		public static T GetValue<T>(this IDictionary<string, object> dataDictionary, string itemName)
			where T : new()
			=> dataDictionary.TryGetValue(itemName, out var result) && result is T tresult ? tresult : new T();
	}
}
