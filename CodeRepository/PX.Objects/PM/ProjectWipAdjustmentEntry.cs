using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.PO;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.Extensions.MultiCurrency;
using PX.Objects.CM.Extensions;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Data.BQL;
using PX.Common;
using PX.Objects.Common;

namespace PX.Objects.PM
{
	[Serializable]
	public class ProjectWipAdjustmentEntry : PXGraph<ProjectWipAdjustmentEntry, PMWipAdjustment>
	{
		#region CacheAttached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Manager Phone", Visible = false)]
		protected virtual void _(Events.CacheAttached<Contact.phone1> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Phone 2", Visible = false)]
		protected virtual void _(Events.CacheAttached<Contact.phone2> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Phone 3", Visible = false)]
		protected virtual void _(Events.CacheAttached<Contact.phone3> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Email", Visible = false)]
		protected virtual void _(Events.CacheAttached<Contact.eMail> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Adjustment Date", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMCostProjectionByDate.projectionDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project Status", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMProject.status> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Project Description", Enabled = false)]
		protected virtual void _(Events.CacheAttached<PMProject.description> e) { }
		#endregion

		public ProjectWipAdjustmentEntry()
		{
			CopyPaste.SetVisible(false);
			Items.Cache.AllowDelete = false;
		}

		public class MultiCurrency : MultiCurrencyGraph<ProjectWipAdjustmentEntry, PMWipAdjustment>
		{
			public static bool IsActive()
			{
				return true;
			}

			protected override string Module => BatchModule.GL;

			protected override bool AllowOverrideCury() => Base.DocumentIsOnHold;
			protected override bool AllowOverrideRate(PXCache sender, CurrencyInfo info, CurySource source)
			{
				return Base.DocumentIsOnHold;
			}

			protected override PXSelectBase[] GetChildren() => new PXSelectBase[]
			{
				Base.Items
			};

			protected override PXSelectBase[] GetTrackedExceptChildren() => new PXSelectBase[]
			{
				Base.Document
			};

			protected override CurySourceMapping GetCurySourceMapping()
			{
				return new CurySourceMapping(typeof(Company))
				{
					CuryID = typeof(Company.baseCuryID)
				};
			}

			protected override DocumentMapping GetDocumentMapping()
			{
				return new DocumentMapping(typeof(PMWipAdjustment))
				{
					BranchID = typeof(PMWipAdjustment.branchID),
					CuryInfoID = typeof(PMWipAdjustment.curyInfoID),
					CuryID = typeof(PMWipAdjustment.curyID),
					DocumentDate = typeof(PMWipAdjustment.projectionDate)
				};
			}

			protected override void _(Events.FieldVerifying<Document, Document.curyID> e)
			{
				Base.AskAboutFieldUpdatingIfLinesExist(Messages.WipAdjustmentParametersUpdateWarningTitle, Messages.WipAdjustmentParametersUpdateWarning, () =>
				{
					e.NewValue = e.OldValue;
					e.Cancel = true;
				});

				if (!e.Cancel)
					// Acuminator disable once PX1044 ChangesInPXCacheInEventHandlers [PX1044 is suppressed in the base handler as well]
					base._(e);
			}

			protected virtual void _(Events.FieldUpdated<Document, Document.curyID> e)
			{
				Base.ClearAllLines();
			}
		}

		#region Views
		public PXSetup<PMSetup> Setup;

		[PXViewName(Messages.PMWipAdjustment)]
		public SelectFrom<PMWipAdjustment>.View Document;

		public SelectFrom<PMWipAdjustment>.Where<PMWipAdjustment.refNbr.IsEqual<PMWipAdjustment.refNbr.FromCurrent>>.View CurrentDocument;

		[PXViewName(Messages.CostProjectionDetail)]
		public SelectFrom<PMWipAdjustmentLine>
			.LeftJoin<PMProject>.On<PMWipAdjustmentLine.FK.Project>
			.LeftJoin<PMCostProjectionByDate>.On<PMWipAdjustmentLine.FK.Projection>
			.LeftJoin<Contact>.On<Contact.contactID.IsEqual<PMProject.ownerID>>
			.Where<PMWipAdjustmentLine.refNbr.IsEqual<PMWipAdjustment.refNbr.FromCurrent>>
			.OrderBy<PMWipAdjustmentLine.lineNbr.Asc>.View Items;

		[PXHidden]
		public PXSetup<Company> Company;

		[PXCopyPasteHiddenView]
		[PXViewName(Messages.Approval)]
		public EPApprovalAutomation<PMWipAdjustment, PMWipAdjustment.approved, PMWipAdjustment.rejected, PMWipAdjustment.hold, PMSetupWipAdjustmentApproval> Approval;
		#endregion

		#region Event Handlers
		protected virtual bool DocumentIsOnHold => Document.Current?.Status == ProjectWipAdjustmentStatus.OnHold;
		protected virtual bool DocumentIsOpen => Document.Current?.Status == ProjectWipAdjustmentStatus.Open;
		private bool DocumentHasLines => Items.Current != null || Items.Select().RowCast<PMWipAdjustmentLine>().Any_();
		public virtual bool UseBudgetForPlannedCostEstimation => Setup.Current?.UseBudgetForPlannedCostEstimationInWipAdjustments == true;

		protected virtual void _(Events.FieldUpdated<PMWipAdjustment, PMWipAdjustment.includePendingChangeOrders> e)
		{
			foreach (PMWipAdjustmentLine line in Items.Select())
			{
				if (line.ProjectionRefNbr == null)
				{
					line.IncludePendingChangeOrders = e.Row?.IncludePendingChangeOrders;
					UpdateLineWithCostProjection(line, null);
					Items.Update(line);
				}
			}
		}

		protected virtual void _(Events.FieldVerifying<PMWipAdjustmentLine, PMWipAdjustmentLine.projectID> e)
		{
			if (BulkMode)
				return;

			var projectId = e.NewValue as int?;

			PMWipAdjustmentLine duplicate = SelectFrom<PMWipAdjustmentLine>
			.Where<PMWipAdjustmentLine.refNbr.IsEqual<PMWipAdjustment.refNbr.FromCurrent>
			.And<PMWipAdjustmentLine.lineNbr.IsNotEqual<@P.AsInt>
			.And<PMWipAdjustmentLine.projectID.IsEqual<@P.AsInt>>>>.View.Select(this, e.Row.LineNbr, projectId);

			if (duplicate != null)
			{
				e.NewValue = PMProject.PK.Find(this, projectId)?.ContractCD;
				throw new PXSetPropertyException<PMWipAdjustmentLine.projectID>(Messages.WipAdjustmentLineProjectIsDuplicated, PXErrorLevel.Error);
			}
		}

		protected virtual void _(Events.FieldUpdated<PMWipAdjustmentLine, PMWipAdjustmentLine.projectID> e)
		{
			if (BulkMode)
				return;

			UpdateLineWithProject(e.Row, e.NewValue as int?);
			DefaultLineAccounts(e.Row);

			e.Cache.SetDefaultExt<PMWipAdjustmentLine.projectionRefNbr>(e.Row);
		}

		protected virtual void _(Events.FieldUpdated<PMWipAdjustmentLine, PMWipAdjustmentLine.projectionRefNbr> e)
		{
			UpdateLineWithCostProjection(e.Row, e.NewValue as string);
		}

		protected virtual void _(Events.FieldUpdated<PMWipAdjustmentLine, PMWipAdjustmentLine.curyOverbillingAdjustmentAmount> e)
		{
			decimal? newValue = e.NewValue as decimal?;

			if (newValue.HasValue && newValue != decimal.Zero && e.Row.CuryUnderbillingAdjustmentAmount.HasValue && e.Row.CuryUnderbillingAdjustmentAmount != decimal.Zero)
				e.Cache.SetValueExt<PMWipAdjustmentLine.curyUnderbillingAdjustmentAmount>(e.Row, decimal.Zero);
		}

		protected virtual void _(Events.FieldUpdated<PMWipAdjustmentLine, PMWipAdjustmentLine.curyUnderbillingAdjustmentAmount> e)
		{
			decimal? newValue = e.NewValue as decimal?;

			if (newValue.HasValue && newValue != decimal.Zero && e.Row.CuryOverbillingAdjustmentAmount.HasValue && e.Row.CuryOverbillingAdjustmentAmount != decimal.Zero)
				e.Cache.SetValueExt<PMWipAdjustmentLine.curyOverbillingAdjustmentAmount>(e.Row, decimal.Zero);
		}

		protected virtual void _(Events.RowUpdated<PMWipAdjustmentLine> e)
		{
			if (!DocumentIsOnHold && e.OldRow?.Selected.GetValueOrDefault() != e.Row.Selected.GetValueOrDefault())
			{
				e.Cache.IsDirty = false;
			}
		}

		protected virtual void _(Events.FieldUpdated<PMWipAdjustmentLine, PMWipAdjustmentLine.includePendingChangeOrders> e)
		{
			UpdateLineWithCostProjection(e.Row, e.Row?.ProjectionRefNbr);
		}

		protected virtual void _(Events.FieldDefaulting<PMWipAdjustmentLine, PMWipAdjustmentLine.projectionRefNbr> e)
		{
			if (!UseBudgetForPlannedCostEstimation)
			{
				PMCostProjectionByDate projection = SelectFrom<PMCostProjectionByDate>
				.InnerJoin<PMProject>.On<PMCostProjectionByDate.FK.Project>
					.Where<PMCostProjectionByDate.released.IsEqual<True>
					.And<PMProject.contractID.IsEqual<PMWipAdjustmentLine.projectID.FromCurrent>>
					.And<PMCostProjectionByDate.projectionDate.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>>>
					.OrderBy<PMCostProjectionByDate.projectionDate.Desc>
					.View.ReadOnly.Select(this);

				e.NewValue = projection?.RefNbr;
			}
		}

		protected virtual void _(Events.RowSelected<PMWipAdjustment> e)
		{
			var isInserted = Document.Cache.GetStatus(e.Row) == PXEntryStatus.Inserted;
			var isOnHold = DocumentIsOnHold;
			var isOpen = DocumentIsOpen;
			var useBudgetForPlannedCostEstimation = UseBudgetForPlannedCostEstimation;

			Document.Cache.AllowDelete = isOnHold;
			Items.Cache.AllowInsert = isOnHold;

			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.ownerID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetRequired<PMWipAdjustment.ownerID>(e.Cache, true);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.workgroupID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.date>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.projectionDate>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.finPeriodID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.branchID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.projectStatus>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.overbillingUnderbillingOption>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.revenueOption>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.description>(e.Cache, e.Row, isOnHold || isOpen);

			PostingOptions.ParsePostingOptions(e.Row?.OverbillingUnderbillingOption, out var useOverbillingUnderbillingLineProjects, out var useOverbillingUnderbillingLineAccounts, out var postTotalOnly);
			PostingOptions.ParsePostingOptions(e.Row?.RevenueOption, out var useRevenueLineProjects, out var useRevenueLineAccounts);

			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.overbillingAccountID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.overbillingSubID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetRequired<PMWipAdjustment.overbillingAccountID>(e.Cache, !useOverbillingUnderbillingLineAccounts);
			PXUIFieldAttribute.SetRequired<PMWipAdjustment.overbillingSubID>(e.Cache, !useOverbillingUnderbillingLineAccounts);

			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.underbillingAccountID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.underbillingSubID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetRequired<PMWipAdjustment.underbillingAccountID>(e.Cache, !useOverbillingUnderbillingLineAccounts);
			PXUIFieldAttribute.SetRequired<PMWipAdjustment.underbillingSubID>(e.Cache, !useOverbillingUnderbillingLineAccounts);

			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.revenueAccountID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.revenueSubID>(e.Cache, e.Row, isOnHold);
			PXUIFieldAttribute.SetRequired<PMWipAdjustment.revenueAccountID>(e.Cache, !useRevenueLineAccounts);
			PXUIFieldAttribute.SetRequired<PMWipAdjustment.revenueSubID>(e.Cache, !useRevenueLineAccounts);

			PXUIFieldAttribute.SetVisible<PMWipAdjustment.includePendingChangeOrders>(e.Cache, e.Row, useBudgetForPlannedCostEstimation);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustment.includePendingChangeOrders>(e.Cache, e.Row, useBudgetForPlannedCostEstimation && isOnHold);

			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.projectID>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetVisible<PMWipAdjustmentLine.projectTaskID>(Items.Cache, null, useOverbillingUnderbillingLineProjects || useRevenueLineProjects);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.projectTaskID>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetVisible<PMWipAdjustmentLine.projectionRefNbr>(Items.Cache, null, !useBudgetForPlannedCostEstimation);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.projectionRefNbr>(Items.Cache, null, isOnHold && !useBudgetForPlannedCostEstimation);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.curyOverbillingAdjustmentAmount>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.curyUnderbillingAdjustmentAmount>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.overbillingAccountID>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.overbillingSubID>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.underbillingAccountID>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.underbillingSubID>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.revenueAccountID>(Items.Cache, null, isOnHold);
			PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.revenueSubID>(Items.Cache, null, isOnHold);

			PXUIFieldAttribute.SetRequired<PMWipAdjustmentLine.projectTaskID>(Items.Cache, useOverbillingUnderbillingLineProjects || useRevenueLineProjects);
			PXUIFieldAttribute.SetRequired<PMWipAdjustmentLine.overbillingAccountID>(Items.Cache, useOverbillingUnderbillingLineAccounts);
			PXUIFieldAttribute.SetRequired<PMWipAdjustmentLine.overbillingSubID>(Items.Cache, useOverbillingUnderbillingLineAccounts);
			PXUIFieldAttribute.SetRequired<PMWipAdjustmentLine.underbillingAccountID>(Items.Cache, useOverbillingUnderbillingLineAccounts);
			PXUIFieldAttribute.SetRequired<PMWipAdjustmentLine.underbillingSubID>(Items.Cache, useOverbillingUnderbillingLineAccounts);
			PXUIFieldAttribute.SetRequired<PMWipAdjustmentLine.revenueAccountID>(Items.Cache, useRevenueLineAccounts);
			PXUIFieldAttribute.SetRequired<PMWipAdjustmentLine.revenueSubID>(Items.Cache, useRevenueLineAccounts);

			PXUIFieldAttribute.SetVisible<PMCostProjectionByDate.projectionDate>(Caches[typeof(PMCostProjectionByDate)], null, !useBudgetForPlannedCostEstimation);

			printWipReport.SetEnabled(!isInserted);
			printWipAdjustment.SetEnabled(!isInserted);

			UpdateLineActionStates();

			Approval.AllowSelect = PXAccess.FeatureInstalled<CS.FeaturesSet.approvalWorkflow>();
		}

		protected virtual void _(Events.RowSelected<PMWipAdjustmentLine> e)
		{
			UpdateLineActionStates();

			if (e.Row != null)
			{
				PXUIFieldAttribute.SetEnabled<PMWipAdjustmentLine.includePendingChangeOrders>(e.Cache, e.Row, e.Row.ProjectionRefNbr == null && DocumentIsOnHold && UseBudgetForPlannedCostEstimation);
			}
		}

		private void UpdateLineActionStates()
		{
			var itemExists = DocumentHasLines;
			var isOnHold = DocumentIsOnHold;
			var selectedAny = SelectedItems.Any();

			addProjects.SetEnabled(!itemExists && isOnHold);
			refreshLines.SetEnabled(itemExists && isOnHold);
			refreshSelected.SetEnabled(selectedAny && itemExists && isOnHold);
			deleteSelected.SetEnabled(selectedAny && itemExists && isOnHold);
			sendEmail.SetEnabled(selectedAny && itemExists);
		}

		protected virtual void _(Events.FieldVerifying<PMWipAdjustment, PMWipAdjustment.branchID> e)
		{
			AskAboutFieldUpdatingIfLinesExist(Messages.WipAdjustmentParametersUpdateWarningTitle, Messages.WipAdjustmentParametersUpdateWarning, () => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMWipAdjustment, PMWipAdjustment.branchID> e)
		{
			ClearAllLines();
		}

		protected virtual void _(Events.FieldVerifying<PMWipAdjustment, PMWipAdjustment.projectStatus> e)
		{
			AskAboutFieldUpdatingIfLinesExist(Messages.WipAdjustmentParametersUpdateWarningTitle, Messages.WipAdjustmentParametersUpdateWarning, () => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMWipAdjustment, PMWipAdjustment.projectStatus> e)
		{
			ClearAllLines();
		}

		protected virtual void _(Events.FieldVerifying<PMWipAdjustment, PMWipAdjustment.projectionDate> e)
		{
			AskAboutFieldUpdatingIfLinesExist(Messages.WipAdjustmentLinesRefreshWarningTitle, Messages.WipAdjustmentLinesRefreshWarning, () => e.NewValue = e.OldValue);
		}

		protected virtual void _(Events.FieldUpdated<PMWipAdjustment, PMWipAdjustment.projectionDate> e)
		{
			RefreshAllLines();
		}

		protected virtual void AskAboutFieldUpdatingIfLinesExist(string title, string message, Action ifNoAction)
		{
			if (Items.Select().Any())
			{
				if (Document.Ask(title, message, MessageButtons.YesNo) == WebDialogResult.No)
				{
					ifNoAction.Invoke();
				}
			}
		}

		protected virtual void Validate(bool throwIfError = false)
		{
			var errors = ValidateDocument().ToList();

			foreach (PMWipAdjustmentLine item in Items.Select())
			{
				errors.AddRange(ValidateLine(item));
			}

			if (errors.Any() && throwIfError)
			{
				throw errors.First();
			}
		}

		protected virtual IEnumerable<PXException> ValidateDocument()
		{
			var document = Document.Current;
			PostingOptions.ParsePostingOptions(document.OverbillingUnderbillingOption, out var _, out var useOverbillingUnderbillingLineAccounts, out var _);
			PostingOptions.ParsePostingOptions(document.RevenueOption, out var _, out var useRevenueLineAccounts);

			if (document.OverbillingAccountID == null && !useOverbillingUnderbillingLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustment.overbillingAccountID>(Document.Cache, document, document.OverbillingUnderbillingOption);

			if (document.OverbillingSubID == null && !useOverbillingUnderbillingLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustment.overbillingSubID>(Document.Cache, document, document.OverbillingUnderbillingOption);

			if (document.UnderbillingAccountID == null && !useOverbillingUnderbillingLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustment.underbillingAccountID>(Document.Cache, document, document.OverbillingUnderbillingOption);

			if (document.UnderbillingSubID == null && !useOverbillingUnderbillingLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustment.underbillingSubID>(Document.Cache, document, document.OverbillingUnderbillingOption);

			if (document.RevenueAccountID == null && !useRevenueLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustment.revenueAccountID>(Document.Cache, document, document.RevenueOption);

			if (document.RevenueSubID == null && !useRevenueLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustment.revenueSubID>(Document.Cache, document, document.RevenueOption);
		}

		protected virtual IEnumerable<PXException> ValidateLine(PMWipAdjustmentLine line)
		{
			var document = Document.Current;
			PostingOptions.ParsePostingOptions(Document.Current.OverbillingUnderbillingOption, out var useOverbillingUnderbillingLineProjects, out var useOverbillingUnderbillingLineAccounts, out var _);
			PostingOptions.ParsePostingOptions(Document.Current.RevenueOption, out var useRevenueLineProjects, out var useRevenueLineAccounts);

			if (line.ProjectTaskID == null && (useOverbillingUnderbillingLineProjects || useRevenueLineProjects))
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustmentLine.projectTaskID>(Items.Cache, line, useOverbillingUnderbillingLineProjects ? document.OverbillingUnderbillingOption : document.RevenueOption);

			if (line.OverbillingAccountID == null && useOverbillingUnderbillingLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustmentLine.overbillingAccountID>(Items.Cache, line, document.OverbillingUnderbillingOption);

			if (line.OverbillingSubID == null && useOverbillingUnderbillingLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustmentLine.overbillingSubID>(Items.Cache, line, document.OverbillingUnderbillingOption);

			if (line.UnderbillingAccountID == null && useOverbillingUnderbillingLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustmentLine.underbillingAccountID>(Items.Cache, line, document.OverbillingUnderbillingOption);

			if (line.UnderbillingSubID == null && useOverbillingUnderbillingLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustmentLine.underbillingSubID>(Items.Cache, line, document.OverbillingUnderbillingOption);

			if (line.RevenueAccountID == null && useRevenueLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustmentLine.revenueAccountID>(Items.Cache, line, document.RevenueOption);

			if (line.RevenueSubID == null && useRevenueLineAccounts)
				yield return RaisePostingOptionFieldExceptionHandling<PMWipAdjustmentLine.revenueSubID>(Items.Cache, line, document.RevenueOption);

			if (line.OverbillingAccountID != null && useOverbillingUnderbillingLineAccounts && useOverbillingUnderbillingLineProjects)
			{
				CheckIfAccountIsMappedToAccountGroup<PMWipAdjustmentLine.overbillingAccountID>(Items.Cache, line, out var ex);

				if (ex != null)
					yield return ex;
			}

			if (line.UnderbillingAccountID != null && useOverbillingUnderbillingLineAccounts && useOverbillingUnderbillingLineProjects)
			{
				CheckIfAccountIsMappedToAccountGroup<PMWipAdjustmentLine.underbillingAccountID>(Items.Cache, line, out var ex);

				if (ex != null)
					yield return ex;
			}

			if (line.RevenueAccountID != null && useRevenueLineAccounts && useRevenueLineProjects)
			{
				CheckIfAccountIsMappedToAccountGroup<PMWipAdjustmentLine.revenueAccountID>(Items.Cache, line, out var ex);

				if (ex != null)
					yield return ex;
			}

			if (line.ProjectID != null && (useOverbillingUnderbillingLineProjects || useRevenueLineProjects) && document.ProjectStatus != ProjectStatuses.Active)
			{
				CheckIfProjectCanBeAdjusted(Items.Cache, line, out var ex);

				if (ex != null)
					yield return ex;
			}
		}

		private void CheckIfAccountIsMappedToAccountGroup<TField>(PXCache cache, PMWipAdjustmentLine line, out PXException ex)
			where TField : IBqlField
		{
			ex = null;

			var accountId = cache.GetValue<TField>(line) as int?;

			if (!accountId.HasValue)
				return;

			var account = Account.PK.Find(this, accountId, PKFindOptions.IncludeDirty);

			if (account.AccountGroupID.HasValue)
				return;

			ex = RaiseFieldExceptionHandling<TField>(cache, line, account.AccountCD, Messages.AccountIsNotMappedToAccountGroup, account.AccountCD);
		}

		private void CheckIfProjectCanBeAdjusted(PXCache cache, PMWipAdjustmentLine line, out PXException ex)
		{
			ex = null;

			var project = PMProject.PK.Find(this, line.ProjectID, PKFindOptions.IncludeDirty);

			if (project == null || project.Status == ProjectStatus.Active)
			{
				return;
			}

			var projectStatus = PXStringListAttribute.GetLocalizedLabel<PMProject.status>(Caches[typeof(PMProject)], project);

			ex = RaiseFieldExceptionHandling<PMWipAdjustmentLine.projectID>(cache, line, project.ContractCD, Messages.WipAdjustmentCompletedProjectCantBeAdjusted, projectStatus);
		}

		private PXException RaisePostingOptionFieldExceptionHandling<TField>(PXCache cache, object row, string postingOption)
			where TField : IBqlField
			=> RaiseFieldExceptionHandling<TField>(
					cache,
					row,
					cache.GetValue<TField>(row),
					Messages.WipAdjustmentFieldIsRequiredWithCurrentPostingOption,
					PXUIFieldAttribute.GetDisplayName<TField>(cache),
					PostingOptions.GetOptionDisplayName(postingOption));

		private PXException RaiseFieldExceptionHandling<TField>(PXCache cache, object row, object value, string message, params object[] args)
			where TField : IBqlField
		{
			var ex = new PXSetPropertyException<TField>(message, PXErrorLevel.Error, args);

			cache.RaiseExceptionHandling<TField>(row, value, ex);

			return ex;
		}
		#endregion

		#region Actions
		public PXAction<PMWipAdjustment> addProjects;
		[PXUIField(DisplayName = "Load Lines", Enabled = false, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable AddProjects(PXAdapter adapter)
		{
			AppendAllProjects();

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> refreshLines;
		[PXUIField(DisplayName = "Recalculate", Enabled = false, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable RefreshLines(PXAdapter adapter)
		{
			RefreshAllLines();

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> deleteSelected;
		[PXUIField(DisplayName = "Delete Lines", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Delete)]
		[PXButton]
		public virtual IEnumerable DeleteSelected(PXAdapter adapter)
		{
			DeleteSelectedLines();

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> refreshSelected;
		[PXUIField(DisplayName = "Recalculate Lines", Enabled = false, MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable RefreshSelected(PXAdapter adapter)
		{
			RefreshSelectedLines();

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> removeHold;
		[PXUIField(DisplayName = "Remove Hold", Enabled = false)]
		[PXButton]
		public virtual IEnumerable RemoveHold(PXAdapter adapter)
		{
			Validate(true);

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> hold;
		[PXUIField(DisplayName = "Hold", Enabled = false)]
		[PXButton]
		public virtual IEnumerable Hold(PXAdapter adapter)
		{
			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> release;
		[PXUIField(DisplayName = "Release", Enabled = false)]
		[PXButton]
		public virtual IEnumerable Release(PXAdapter adapter)
		{
			var graph = CreateInstance<ProjectWipAdjustmentEntry>();
			var refNbr = Document.Current.RefNbr;

			PXLongOperation.StartOperation(this, delegate ()
			{
				graph.ReleaseDocument(refNbr);
			});

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> reverse;
		[PXUIField(DisplayName = "Void", Enabled = false)]
		[PXButton]
		public virtual IEnumerable Reverse(PXAdapter adapter)
		{
			var graph = CreateInstance<ProjectWipAdjustmentEntry>();
			var refNbr = Document.Current.RefNbr;

			PXLongOperation.StartOperation(this, delegate ()
			{
				graph.ReverseDocument(refNbr);
			});

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> printWipReport;
		[PXUIField(DisplayName = "Print WIP Report", Enabled = false)]
		[PXButton]
		public virtual IEnumerable PrintWipReport(PXAdapter adapter)
		{
			var parameters = new Dictionary<string, string>();
			parameters["DocumentID"] = Document.Current?.RefNbr;

			ProjectAccountingService.NavigateToReport("PM651800", parameters);

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> printWipAdjustment;
		[PXUIField(DisplayName = "Print WIP Adjustment", Enabled = false)]
		[PXButton]
		public virtual IEnumerable PrintWipAdjustment(PXAdapter adapter)
		{
			var parameters = new Dictionary<string, string>();
			parameters["DocumentID"] = Document.Current?.RefNbr;

			ProjectAccountingService.NavigateToReport("PM651850", parameters);

			return adapter.Get();
		}

		public PXAction<PMWipAdjustment> sendEmail;
		[PXButton, PXUIField(DisplayName = "Send Email", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable SendEmail(PXAdapter adapter)
			=> GetExtension<ProjectWipAdjustmentEntry_ActivityDetailsExt>()?.NewMailActivity.Press(adapter);

		public PXAction<PMWipAdjustmentLine> viewProject;
		[PXUIField(DisplayName = "View Project", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable ViewProject(PXAdapter adapter)
		{
			if (Items.Current?.ProjectID == null)
				return adapter.Get();

			var graph = CreateInstance<ProjectEntry>();
			graph.Project.Current = PMProject.PK.Find(this, Items.Current?.ProjectID);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}

		public PXAction<PMWipAdjustmentLine> viewCostProjection;
		[PXUIField(DisplayName = "View Cost Projection", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton(DisplayOnMainToolbar = false)]
		public IEnumerable ViewCostProjection(PXAdapter adapter)
		{
			if (Items.Current?.ProjectionRefNbr == null)
				return adapter.Get();

			var graph = CreateInstance<ProjectCostProjectionByDateEntry>();
			graph.Document.Current = PMCostProjectionByDate.PK.Find(this, Items.Current?.ProjectionRefNbr);

			ProjectAccountingService.NavigateToScreen(graph);

			return adapter.Get();
		}
		#endregion

		#region Release Document
		class AdjustmentTransaction
		{
			public int ProjectID;
			public int ProjectTaskID;
			public decimal DebitAmount;
			public decimal CreditAmount;
			public int AccountID;
			public int SubID;

			public AdjustmentTransaction() { }

			private AdjustmentTransaction(decimal amount, int? accountId, int? subId, int? projectID, int? taskId)
			{
				DebitAmount = amount >= 0 ? amount : 0M;
				CreditAmount = amount < 0 ? -amount : 0M;
				AccountID = accountId ?? 0;
				SubID = subId ?? 0;
				ProjectID = projectID ?? ProjectDefaultAttribute.NonProject() ?? 0;
				ProjectTaskID = taskId ?? 0;
			}

			public void Normalize()
			{
				if (DebitAmount >= CreditAmount)
				{
					DebitAmount -= CreditAmount;
					CreditAmount = 0M;
				}
				else
				{
					CreditAmount -= DebitAmount;
					DebitAmount = 0M;
				}
			}

			public static AdjustmentTransaction CreateTransaction(decimal amount, int? accountId, int? subId, int? projectID = null, int? taskId = null)
				=> new AdjustmentTransaction(amount, accountId, subId, projectID, taskId);
		}


		protected virtual void ReleaseDocument(string refNbr)
		{
			var document  = PMWipAdjustment.PK.Find(this, refNbr);

			if (document == null)
				return;

			Document.Current = document;

			var transactions = new List<AdjustmentTransaction>();

			void Add(AdjustmentTransaction transaction) { transactions.Add(transaction); }				

			PostingOptions.ParsePostingOptions(document.OverbillingUnderbillingOption, out var useOverbillingUnderbillingLineProjects, out var useOverbillingUnderbillingLineAccounts, out var postTotalOnly);
			PostingOptions.ParsePostingOptions(document.RevenueOption, out var useRevenueLineProjects, out var useRevenueLineAccounts);

			decimal totalRevenueAmount = 0;

			foreach (PMWipAdjustmentLine line in Items.Select())
			{
				decimal overbillingAmount = line.CuryOverbillingAdjustmentAmount.GetValueOrDefault();
				decimal underbillingAmount = line.CuryUnderbillingAdjustmentAmount.GetValueOrDefault();
				decimal revenueAmount = underbillingAmount - overbillingAmount;

				(int? underbillingAccountID, int? underbillingSubID, int? overbillingAccountID, int? overbillingSubID)
					= useOverbillingUnderbillingLineAccounts
					? (line.UnderbillingAccountID, line.UnderbillingSubID, line.OverbillingAccountID, line.OverbillingSubID)
					: (document.UnderbillingAccountID, document.UnderbillingSubID, document.OverbillingAccountID, document.OverbillingSubID);

				(int? revenueAccountID, int? revenueSubID)
					= useRevenueLineAccounts
					? (line.RevenueAccountID, line.RevenueSubID)
					: (document.RevenueAccountID, document.RevenueSubID);

				(int? projectID, int? projectTaskID) = useOverbillingUnderbillingLineProjects ? (line.ProjectID, line.ProjectTaskID) : (null, null);
				(int? revenueProjectID, int? revenueProjectTaskID) = useRevenueLineProjects ? (line.ProjectID, line.ProjectTaskID) : (null, null);

				if (!postTotalOnly)
				{
					Add(AdjustmentTransaction.CreateTransaction(-overbillingAmount, overbillingAccountID, overbillingSubID, projectID, projectTaskID));
					Add(AdjustmentTransaction.CreateTransaction(underbillingAmount, underbillingAccountID, underbillingSubID, projectID, projectTaskID));
				}

				Add(AdjustmentTransaction.CreateTransaction(-revenueAmount, revenueAccountID, revenueSubID, revenueProjectID, revenueProjectTaskID));

				totalRevenueAmount += revenueAmount;
			}

			if (postTotalOnly)
			{
				if (totalRevenueAmount > 0)
					Add(AdjustmentTransaction.CreateTransaction(totalRevenueAmount, document.UnderbillingAccountID, document.UnderbillingSubID));
				else
					Add(AdjustmentTransaction.CreateTransaction(totalRevenueAmount, document.OverbillingAccountID, document.OverbillingSubID));
			}

			transactions = transactions.GroupBy(key => (key.ProjectID, key.ProjectTaskID, key.AccountID, key.SubID))
				.Select(x => new AdjustmentTransaction
				{
					ProjectID = x.Key.ProjectID,
					ProjectTaskID = x.Key.ProjectTaskID,
					AccountID = x.Key.AccountID,
					SubID = x.Key.SubID,
					DebitAmount = x.Sum(_ => _.DebitAmount),
					CreditAmount = x.Sum(_ => _.CreditAmount)
				}).Where(x => x.DebitAmount > 0 || x.CreditAmount > 0).ToList();

			if (!transactions.Any())
				return;

			using (var ts = new PXTransactionScope())
			{
				var je = CreateInstance<JournalEntry>();

				var batch = je.BatchModule.Insert(new Batch
				{
					Module = BatchModule.GL,
					BranchID = document.BranchID,
					CuryID = document.CuryID,
					CuryInfoID = document.CuryInfoID,
					DateEntered = document.ProjectionDate,
					FinPeriodID = document.FinPeriodID,
					AutoReverse = true,
					Description = string.Format(Messages.WipAdjustmentGLBatchDescription, document.ProjectionDate)
				});

				foreach (var transaction in transactions)
				{
					transaction.Normalize();

					var glTran = je.GLTranModuleBatNbr.Insert(new GLTran
					{
						AccountID = transaction.AccountID != 0 ? transaction.AccountID : null,
						SubID = transaction.SubID != 0 ? transaction.SubID : null,
						ProjectID = transaction.ProjectID,
						TaskID = transaction.ProjectTaskID != 0 ? transaction.ProjectTaskID : null,
						CuryInfoID = document.CuryInfoID,
						CuryDebitAmt = transaction.DebitAmount,
						CuryCreditAmt = transaction.CreditAmount,
						TranDesc = string.Format(Messages.WipAdjustmentGLBatchDescription, document.ProjectionDate)
					});
				}

				if (je.BatchModule.Current.Status == BatchStatus.Hold)
					je.releaseFromHold.Press();

				je.Save.Press();
				ReleaseGLBatch(je.BatchModule.Current);

				document.BatchNbr = je.BatchModule.Current.BatchNbr;
				Document.Cache.Update(document);

				Save.Press();
				ts.Complete();
			}
		}

		protected virtual void ReverseDocument(string refNbr)
		{
			var document = PMWipAdjustment.PK.Find(this, refNbr);

			if (document == null)
				return;

			if (document.BatchNbr == null)
				return;

			Document.Current = document;

			using (var ts = new PXTransactionScope())
			{
				var batch = Batch.PK.Find(this, BatchModule.GL, document.BatchNbr);
				if (batch != null)
				{
					var je = CreateInstance<JournalEntry>();
					je.ReverseBatchProc(Batch.PK.Find(this, BatchModule.GL, document.BatchNbr));

					if (je.BatchModule.Current != null)
					{
						if (je.BatchModule.Current.Status == BatchStatus.Hold)
							je.releaseFromHold.Press();

						je.Save.Press();
						ReleaseGLBatch(je.BatchModule.Current);
					}
				}

				document.BatchNbr = null;
				Document.Cache.Update(document);

				Save.Press();
				ts.Complete();
			}
		}

		private void ReleaseGLBatch(Batch batch)
		{
			var batches = new List<Batch> { batch };

			JournalEntry.ReleaseBatch(batches);
		}

		#endregion

		#region Calculations
		protected virtual bool BulkMode { get; set; } = false;
		protected virtual int ChunkSize => 1000;

		protected virtual void AppendAllProjects()
		{
			var projects = SelectFrom<PMProject>
				.Where<PMProject.baseType.IsEqual<CT.CTPRType.project>
					.And<PMProject.nonProject.IsEqual<False>
					.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
						.Or<PMProject.defaultBranchID.IsNull>>
					.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
					.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>
					.And<Match<Current<AccessInfo.userName>>>>>>>
				.View.ReadOnly.Select(this).RowCast<PMProject>().ToArray();

			bool saveInChunks = false;

			if (projects.Length > ChunkSize)
			{
				if (Items.Ask(Messages.Warning, Messages.WipAdjustmentLoadLinesWarning, MessageButtons.YesNo) == WebDialogResult.No)
					return;

				saveInChunks = true;
			}

			if (saveInChunks)
				AppendProjectsInChunks(projects);
			else
				AppendProjects(projects);
		}

		public static void AppendProjectsInChunks(string refNbr, IEnumerable<PMProject> projects, int chunkSize)
		{
			using (var t = new PXTransactionScope())
			{
				foreach (var chunk in GetChunks(projects, chunkSize))
				{
					var graph = CreateInstance<ProjectWipAdjustmentEntry>();
					graph.Document.Current = PMWipAdjustment.PK.Find(graph, refNbr);

					graph.AppendProjects(chunk);
					graph.Save.Press();
				}

				t.Complete();
			}
		}

		public virtual void AppendProjectsInChunks(IEnumerable<PMProject> projects)
		{
			Save.Press();

			var refNbr = Document.Current.RefNbr;
			var chunkSize = ChunkSize;

			PXLongOperation.StartOperation(this, delegate ()
			{
				AppendProjectsInChunks(refNbr, projects, chunkSize);
			});
		}

		public static IEnumerable<IEnumerable<T>> GetChunks<T>(IEnumerable<T> values, int chunkSize)
		{
			while (values.Any())
			{
				yield return values.Take(chunkSize).ToList();
				values = values.Skip(chunkSize).ToList();
			}
		}

		private Dictionary<int?, PMProject> _projectsCache = null;
		private IEnumerable<PMProject> PrepareData(IEnumerable<PMProject> projects)
		{
			return (_projectsCache = projects.ToDictionary(x => x.ProjectID)).Values.OrderBy(p => p.ContractCD);
		}

		public virtual void AppendProjects(IEnumerable<PMProject> projects)
		{
			BulkMode = true;

			foreach (PMProject project in PrepareData(projects))
			{
				AppendProject(project);
			}

			Items.View.RequestRefresh();
		}

		protected virtual void AppendProject(PMProject project)
		{
			var newLine = new PMWipAdjustmentLine
			{
				ProjectID = project.ContractID
			};

			UpdateLineWithProject(newLine, newLine.ProjectID);
			DefaultLineAccounts(newLine, project);

			if (UseBudgetForPlannedCostEstimation)
			{
				UpdateLineWithCostProjection(newLine, null);
			}

			newLine = Items.Cache.Insert(newLine) as PMWipAdjustmentLine;

			if (newLine == null)
				return;

			if (!UseBudgetForPlannedCostEstimation)
			{
				Items.Cache.SetDefaultExt<PMWipAdjustmentLine.projectionRefNbr>(newLine);
				Items.Cache.Update(newLine);
			}
		}

		protected virtual void ClearAllLines()
		{
			foreach (PMWipAdjustmentLine item in Items.Select())
			{
				Items.Delete(item);
			}
		}

		protected virtual void RefreshAllLines()
		{
			BulkMode = true;

			foreach (PMWipAdjustmentLine line in Items.Select())
			{
				RefreshLine(line);
			}

			Items.View.RequestRefresh();
		}

		private IEnumerable<PMWipAdjustmentLine> SelectedItems => Items.Cache.Cached.RowCast<PMWipAdjustmentLine>()
			.Where(x => x.Selected == true && Items.Cache.GetStatus(x) != PXEntryStatus.Deleted && Items.Cache.GetStatus(x) != PXEntryStatus.InsertedDeleted);

		protected virtual void DeleteSelectedLines()
		{
			foreach (PMWipAdjustmentLine line in SelectedItems.ToArray())
			{
				Items.Cache.Delete(line);
			}
		}

		protected virtual void RefreshSelectedLines()
		{
			BulkMode = true;

			foreach (PMWipAdjustmentLine line in SelectedItems)
			{
				RefreshLine(line);
			}

			Items.View.RequestRefresh();
		}

		protected virtual void RefreshLine(PMWipAdjustmentLine line)
		{
			if (line == null)
				return;

			UpdateLineWithProject(line, null);
			UpdateLineWithCostProjection(line, null);

			line = Items.Cache.Update(line) as PMWipAdjustmentLine;

			UpdateLineWithProject(line, line.ProjectID);

			if (UseBudgetForPlannedCostEstimation)
			{
				UpdateLineWithCostProjection(line, null);
			}

			Items.Cache.SetValue<PMWipAdjustmentLine.selected>(line, false);
			line = Items.Cache.Update(line) as PMWipAdjustmentLine;

			if (!UseBudgetForPlannedCostEstimation)
			{
				Items.Cache.SetDefaultExt<PMWipAdjustmentLine.projectionRefNbr>(line);
				Items.Cache.Update(line);
			}
		}

		protected virtual void DefaultLineAccounts(PMWipAdjustmentLine line)
		{
			if (line.ProjectID.HasValue)
			{
				PMProject project = null;

				if (BulkMode && _projectsCache != null)
					_projectsCache.TryGetValue(line.ProjectID, out project);

				if (project == null)
					project = PMProject.PK.Find(this, line.ProjectID);

				DefaultLineAccounts(line, project);
			}
			else
			{
				line.OverbillingAccountID = null;
				line.OverbillingSubID = null;
				line.UnderbillingAccountID = null;
				line.UnderbillingSubID = null;
				line.RevenueAccountID = null;
				line.RevenueSubID = null;
			}
		}

		protected virtual void DefaultLineAccounts(PMWipAdjustmentLine line, PMProject project)
		{
			line.OverbillingAccountID = project?.DefaultOverbillingAccountID;
			line.OverbillingSubID = project?.DefaultOverbillingSubID;
			line.UnderbillingAccountID = project?.DefaultUnderbillingAccountID;
			line.UnderbillingSubID = project?.DefaultUnderbillingSubID;
			line.RevenueAccountID = project?.DefaultSalesAccountID;
			line.RevenueSubID = project?.DefaultSalesSubID;
		}

		protected virtual void UpdateLineWithProject(PMWipAdjustmentLine line, int? projectID)
		{
			if (projectID.HasValue)
			{
				line.CuryOriginalRevenueAmount = GetProjectBudgetOriginalAmount(projectID.Value, AccountType.Income) ?? 0M;
				line.CuryOriginalCostAmount = GetProjectBudgetOriginalAmount(projectID.Value, AccountType.Expense) ?? 0M;
				line.CuryOriginalCommitmentAmount = GetProjectOriginalCommitmentsAmount(projectID.Value) ?? 0M;
				line.CuryApprovedCommitmentAmount = GetProjectApprovedCommitmentsAmount(projectID.Value) ?? 0M;
				line.CuryPeriodCostAmount = GetProjectPeriodCostsAmount(projectID.Value) ?? 0M;
				line.CuryPeriodBillingAmount = -GetProjectPeriodBillingsAmount(projectID.Value) ?? 0M;
			}
			else
			{
				line.CuryOriginalRevenueAmount = null;
				line.CuryOriginalCostAmount = null;
				line.CuryOriginalCommitmentAmount = null;
				line.CuryApprovedCommitmentAmount = null;
				line.CuryPeriodCostAmount = null;
				line.CuryPeriodBillingAmount = null;
			}
		}

		protected virtual void UpdateLineWithCostProjection(PMWipAdjustmentLine line, string projectionRefNbr)
		{
			decimal? overbillingAmount = null;

			if (!string.IsNullOrWhiteSpace(projectionRefNbr))
			{
				PMCostProjectionByDate projection = PMCostProjectionByDate.PK.Find(this, projectionRefNbr);

				line.IncludePendingChangeOrders = projection?.IncludePendingChangeOrders;

				line.CuryPendingRevenueChangeOrderAmount = line.IncludePendingChangeOrders == true ? RoundAmount(projection?.CuryPendingRevenueChangeOrderAmountTotal) : null;
				line.CuryRevisedRevenueBudgetedAmount = RoundAmount(projection?.CuryRevisedRevenueBudgetedAmountTotal);
				line.CuryPendingCostChangeOrderAmount = line.IncludePendingChangeOrders == true ? RoundAmount(projection?.CuryPendingChangeOrderAmountTotal) : null;
				line.CuryRevisedCostBudgetedAmount = RoundAmount(projection?.CuryBudgetedAmountTotal);
				line.CuryPendingCommitmentAmount = line.IncludePendingChangeOrders == true ? RoundAmount(projection?.CuryPendingCommitmentAmountTotal) : null;
				line.CuryProjectedAmount = RoundAmount(projection?.CuryProjectedAmountTotal);
				line.CuryProjectedMarginAmount = RoundAmount(projection?.CuryProjectedMarginTotal);
				line.ProjectedMarginPct = projection?.ProjectedMarginPctTotal;
				line.CuryBilledRevenueAmount = RoundAmount(projection?.CuryBilledRevenueAmountTotal);
				line.CuryActualAmount = RoundAmount(projection?.CuryActualAmountTotal);
				line.CompletedPct = RoundPercent(projection?.CompletedPctTotal);
				line.CuryRevenueExpectedAmount = RoundAmount(projection?.CuryRevenueExpectedAmountTotal);

				overbillingAmount = RoundAmount(projection?.CuryOverbillingAmountTotal);
			}
			else
			{
				var projectID = line.ProjectID;
				if (projectID.HasValue && UseBudgetForPlannedCostEstimation)
				{
					line.CuryPendingRevenueChangeOrderAmount = line.IncludePendingChangeOrders == true ? GetProjectBudgetPendingAmount(projectID.Value, AccountType.Income) ?? 0M : null;
					line.CuryRevisedRevenueBudgetedAmount = GetProjectBudgetChangedAmount(projectID.Value, AccountType.Income).GetValueOrDefault() + line.CuryOriginalRevenueAmount.GetValueOrDefault() + line.CuryPendingRevenueChangeOrderAmount.GetValueOrDefault();
					line.CuryPendingCostChangeOrderAmount = line.IncludePendingChangeOrders == true ? GetProjectBudgetPendingAmount(projectID.Value, AccountType.Expense) ?? 0M : null;
					line.CuryRevisedCostBudgetedAmount = GetProjectBudgetChangedAmount(projectID.Value, AccountType.Expense).GetValueOrDefault() + line.CuryOriginalCostAmount.GetValueOrDefault() + line.CuryPendingCostChangeOrderAmount.GetValueOrDefault();
					line.CuryPendingCommitmentAmount = line.IncludePendingChangeOrders == true ? GetProjectPendingCommitmentsAmount(projectID.Value) ?? 0M : null;
					line.CuryProjectedAmount = line.CuryRevisedCostBudgetedAmount.GetValueOrDefault() - line.CuryPendingCostChangeOrderAmount.GetValueOrDefault();
					line.CuryProjectedMarginAmount = line.CuryRevisedRevenueBudgetedAmount.GetValueOrDefault() - line.CuryRevisedCostBudgetedAmount.GetValueOrDefault();
					line.ProjectedMarginPct = line.CuryRevisedRevenueBudgetedAmount.GetValueOrDefault() != decimal.Zero ? RoundPercent(line.CuryProjectedMarginAmount / line.CuryRevisedRevenueBudgetedAmount.GetValueOrDefault() * 100) : null;
					line.CuryBilledRevenueAmount = -GetProjectBillingsToPeriodAmount(projectID.Value) ?? 0M;
					line.CuryActualAmount = GetProjectActualCostsAmount(projectID.Value) ?? 0M;

					var actualRevisedRatio = line.CuryRevisedCostBudgetedAmount.GetValueOrDefault() != decimal.Zero ? line.CuryActualAmount / line.CuryRevisedCostBudgetedAmount.GetValueOrDefault() : null;
					line.CompletedPct = RoundPercent(actualRevisedRatio * 100);
					line.CuryRevenueExpectedAmount = RoundAmount(actualRevisedRatio * line.CuryRevisedRevenueBudgetedAmount);

					overbillingAmount = line.CuryBilledRevenueAmount - line.CuryRevenueExpectedAmount;
				}
				else
				{
					line.CuryPendingRevenueChangeOrderAmount = null;
					line.CuryRevisedRevenueBudgetedAmount = null;
					line.CuryPendingCostChangeOrderAmount = null;
					line.CuryRevisedCostBudgetedAmount = null;
					line.CuryPendingCommitmentAmount = null;
					line.CuryProjectedAmount = null;
					line.CuryProjectedMarginAmount = null;
					line.ProjectedMarginPct = null;
					line.CompletedPct = null;
					line.CuryRevenueExpectedAmount = null;
					line.CuryBilledRevenueAmount = null;
					line.CuryActualAmount = null;
				}
			}

			line.CuryOverbillingAmount = overbillingAmount >= 0 ? overbillingAmount : 0M;
			line.CuryUnderbillingAmount = overbillingAmount < 0 ? -overbillingAmount : 0M;
			line.CuryOverbillingAdjustmentAmount = line.CuryOverbillingAmount;
			line.CuryUnderbillingAdjustmentAmount = line.CuryUnderbillingAmount;
		}

		decimal? RoundAmount(decimal? amount)
			=> amount.HasValue ? Math.Round(amount.Value, 2, MidpointRounding.AwayFromZero) : null;

		decimal? RoundPercent(decimal? percent)
			=> percent.HasValue ? Math.Round(percent.Value, 2, MidpointRounding.AwayFromZero) : null;

		record ProjectBudgetKey
		{
			public int ProjectID { get; init; }
			public string BudgetType { get; init; }

			internal ProjectBudgetKey(int projectID, string budgetType)
			{
				ProjectID = projectID;
				BudgetType = budgetType;
			}
		}

		private Dictionary<ProjectBudgetKey, decimal?> _projectOriginalBudgetCache = null;
		private decimal? GetProjectBudgetOriginalAmount(int projectID, string budgetType)
		{
			if (!BulkMode)
				return _GetProjectBudgetOriginalAmount(projectID, budgetType);

			if (_projectOriginalBudgetCache == null)
				_projectOriginalBudgetCache = SelectFrom<PMBudget>
					.InnerJoin<PMProject>.On<PMBudget.projectID.IsEqual<PMProject.contractID>>
					.Where<PMProject.baseType.IsEqual<CT.CTPRType.project>
						.And<PMProject.nonProject.IsEqual<False>
						.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
							.Or<PMProject.defaultBranchID.IsNull>>
						.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
						.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>
				.AggregateTo<
					GroupBy<PMBudget.projectID>,
					GroupBy<PMBudget.type>,
					Sum<PMBudget.curyAmount>>
				.View.ReadOnly.Select(this).RowCast<PMBudget>().ToDictionary(key => new ProjectBudgetKey(key.ProjectID.Value, key.Type), value => value.CuryAmount);

			if (_projectOriginalBudgetCache.TryGetValue(new ProjectBudgetKey(projectID, budgetType), out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectBudgetOriginalAmount(int projectID, string budgetType)
		{
			PMBudget result = SelectFrom<PMBudget>
				.InnerJoin<PMProject>.On<PMBudget.projectID.IsEqual<PMProject.contractID>>
					.Where<PMProject.contractID.IsEqual<@P.AsInt>
						.And<PMBudget.type.IsEqual<@P.AsString>>>					
				.AggregateTo<
					GroupBy<PMBudget.projectID>,
					Sum<PMBudget.curyAmount>>
				.View.ReadOnly.Select(this, projectID, budgetType);

			return result?.CuryAmount;
		}

		private Dictionary<int?, decimal?> _projectOriginalCommitmentsCache = null;
		private decimal? GetProjectOriginalCommitmentsAmount(int projectID)
		{
			if (!BulkMode)
				return _GetProjectOriginalCommitmentsAmount(projectID);

			if (_projectOriginalCommitmentsCache == null)
				_projectOriginalCommitmentsCache = SelectFrom<PMCommitment>
						.InnerJoin<POLine>.On<PMCommitment.commitmentID.IsEqual<POLine.commitmentID>>
						.InnerJoin<POOrder>.On<POLine.FK.Order>
						.InnerJoin<PMProject>.On<POLine.FK.Project>
						.Where<POOrder.orderDate.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
							.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
							.And<PMProject.nonProject.IsEqual<False>
							.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
								.Or<PMProject.defaultBranchID.IsNull>>
							.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
							.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>
					.AggregateTo<
							GroupBy<PMCommitment.projectID>,
							Sum<PMCommitment.origAmount>>
					.View.ReadOnly.Select(this).RowCast<PMCommitment>().ToDictionary(key => key.ProjectID, value => value.OrigAmount);

			if (_projectOriginalCommitmentsCache.TryGetValue(projectID, out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectOriginalCommitmentsAmount(int projectID)
		{
			PMCommitment result = SelectFrom<PMCommitment>
						.InnerJoin<POLine>.On<PMCommitment.commitmentID.IsEqual<POLine.commitmentID>>
						.InnerJoin<POOrder>.On<POLine.FK.Order>
						.InnerJoin<PMProject>.On<POLine.FK.Project>
						.Where<POOrder.orderDate.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
							.And<PMProject.contractID.IsEqual<@P.AsInt>>>
					.AggregateTo<
							GroupBy<PMCommitment.projectID>,
							Sum<PMCommitment.origAmount>>
					.View.ReadOnly.Select(this, projectID);

			return result?.OrigAmount;
		}

		private Dictionary<int?, decimal?> _projectApprovedCommitmentsCache = null;
		private decimal? GetProjectApprovedCommitmentsAmount(int projectID)
		{
			if (!BulkMode)
				return _GetProjectApprovedCommitmentsAmount(projectID);

			if (_projectApprovedCommitmentsCache == null)
				_projectApprovedCommitmentsCache = SelectFrom<PMChangeOrder>
				.InnerJoin<PMProject>.On<PMChangeOrder.projectID.IsEqual<PMProject.contractID>>
				.Where<PMChangeOrder.completionDate.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
						.And<PMChangeOrder.status.IsEqual<ChangeOrderStatus.closed>
						.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
						.And<PMProject.nonProject.IsEqual<False>
						.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
							.Or<PMProject.defaultBranchID.IsNull>>
						.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
						.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>>
			.AggregateTo<
					GroupBy<PMChangeOrder.projectID>,
					Sum<PMChangeOrder.commitmentTotal>>
				.View.ReadOnly.Select(this).RowCast<PMChangeOrder>().ToDictionary(key => key.ProjectID, value => value.CommitmentTotal);

			if (_projectApprovedCommitmentsCache.TryGetValue(projectID, out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectApprovedCommitmentsAmount(int projectID)
		{
			PMChangeOrder result = SelectFrom<PMChangeOrder>
				.InnerJoin<PMProject>.On<PMChangeOrder.projectID.IsEqual<PMProject.contractID>>
				.Where<PMChangeOrder.completionDate.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
						.And<PMChangeOrder.status.IsEqual<ChangeOrderStatus.closed>
						.And<PMProject.contractID.IsEqual<@P.AsInt>>>>
			.AggregateTo<
					GroupBy<PMChangeOrder.projectID>,
					Sum<PMChangeOrder.commitmentTotal>>
				.View.ReadOnly.Select(this, projectID);

			return result?.CommitmentTotal;
		}

		private Dictionary<int?, decimal?> _projectPendingCommitmentsCache = null;
		private decimal? GetProjectPendingCommitmentsAmount(int projectID)
		{
			if (!BulkMode)
				return _GetProjectPendingCommitmentsAmount(projectID);

			if (_projectPendingCommitmentsCache == null)
				_projectPendingCommitmentsCache = SelectFrom<PMChangeOrder>
				.InnerJoin<PMProject>.On<PMChangeOrder.projectID.IsEqual<PMProject.contractID>>
				.Where<PMChangeOrder.date.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
						.And<PMChangeOrder.status.IsIn<ChangeOrderStatus.open, ChangeOrderStatus.onHold, ChangeOrderStatus.pendingApproval>
						.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
						.And<PMProject.nonProject.IsEqual<False>
						.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
							.Or<PMProject.defaultBranchID.IsNull>>
						.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
						.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>>
			.AggregateTo<
					GroupBy<PMChangeOrder.projectID>,
					Sum<PMChangeOrder.commitmentTotal>>
				.View.ReadOnly.Select(this).RowCast<PMChangeOrder>().ToDictionary(key => key.ProjectID, value => value.CommitmentTotal);

			if (_projectPendingCommitmentsCache.TryGetValue(projectID, out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectPendingCommitmentsAmount(int projectID)
		{
			PMChangeOrder result = SelectFrom<PMChangeOrder>
				.InnerJoin<PMProject>.On<PMChangeOrder.projectID.IsEqual<PMProject.contractID>>
				.Where<PMChangeOrder.date.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
						.And<PMChangeOrder.status.IsIn<ChangeOrderStatus.open, ChangeOrderStatus.onHold, ChangeOrderStatus.pendingApproval>
						.And<PMProject.contractID.IsEqual<@P.AsInt>>>>
			.AggregateTo<
					GroupBy<PMChangeOrder.projectID>,
					Sum<PMChangeOrder.commitmentTotal>>
				.View.ReadOnly.Select(this, projectID);

			return result?.CommitmentTotal;
		}

		private Dictionary<int?, decimal?> _projectActualCostsCache = null;
		private decimal? GetProjectActualCostsAmount(int projectID)
		{
			if (!BulkMode)
				return _GetProjectActualCostsAmount(projectID);

			if (_projectActualCostsCache == null)
				_projectActualCostsCache = SelectFrom<PMHistoryByDate>
				.InnerJoin<PMAccountGroup>.On<PMHistoryByDate.accountGroupID.IsEqual<PMAccountGroup.groupID>>
				.InnerJoin<PMProject>.On<PMHistoryByDate.projectID.IsEqual<PMProject.contractID>>
				.Where<PMHistoryByDate.date.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
						.And<PMAccountGroup.type.IsEqual<AccountType.expense>
						.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
						.And<PMProject.nonProject.IsEqual<False>
						.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
							.Or<PMProject.defaultBranchID.IsNull>>
						.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
						.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>>
			.AggregateTo<
					GroupBy<PMHistoryByDate.projectID>,
					Sum<PMHistoryByDate.curyActualAmount>>
			.View.ReadOnly.Select(this).RowCast<PMHistoryByDate>().ToDictionary(key => key.ProjectID, value => value.CuryActualAmount);

			if (_projectActualCostsCache.TryGetValue(projectID, out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectActualCostsAmount(int projectID)
		{
			PMHistoryByDate result = SelectFrom<PMHistoryByDate>
				.InnerJoin<PMAccountGroup>.On<PMHistoryByDate.accountGroupID.IsEqual<PMAccountGroup.groupID>>
				.InnerJoin<PMProject>.On<PMHistoryByDate.projectID.IsEqual<PMProject.contractID>>
				.Where<PMHistoryByDate.date.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
						.And<PMAccountGroup.type.IsEqual<AccountType.expense>
						.And<PMProject.contractID.IsEqual<@P.AsInt>>>>
			.AggregateTo<
					GroupBy<PMHistoryByDate.projectID>,
					Sum<PMHistoryByDate.curyActualAmount>>
			.View.ReadOnly.Select(this, projectID);

			return result?.CuryActualAmount;
		}

		private Dictionary<int?, decimal?> _projectPeriodCostsCache = null;
		private decimal? GetProjectPeriodCostsAmount(int projectID)
		{
			if (!BulkMode)
				return _GetProjectPeriodCostsAmount(projectID);

			if (_projectPeriodCostsCache == null)
				_projectPeriodCostsCache = SelectFrom<PMTran>
				.InnerJoin<PMAccountGroup>.On<PMTran.accountGroupID.IsEqual<PMAccountGroup.groupID>>
				.InnerJoin<PMProject>.On<PMTran.projectID.IsEqual<PMProject.contractID>>
				.Where<PMTran.finPeriodID.IsEqual<PMWipAdjustment.finPeriodID.FromCurrent>
						.And<PMAccountGroup.type.IsEqual<AccountType.expense>
						.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
						.And<PMProject.nonProject.IsEqual<False>
						.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
							.Or<PMProject.defaultBranchID.IsNull>>
						.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
						.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>>
			.AggregateTo<
					GroupBy<PMTran.projectID>,
					Sum<PMTran.projectCuryAmount>>
			.View.ReadOnly.Select(this).RowCast<PMTran>().ToDictionary(key => key.ProjectID, value => value.ProjectCuryAmount);

			if (_projectPeriodCostsCache.TryGetValue(projectID, out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectPeriodCostsAmount(int projectID)
		{
			PMTran result = SelectFrom<PMTran>
				.InnerJoin<PMAccountGroup>.On<PMTran.accountGroupID.IsEqual<PMAccountGroup.groupID>>
				.InnerJoin<PMProject>.On<PMTran.projectID.IsEqual<PMProject.contractID>>
				.Where<PMTran.finPeriodID.IsEqual<PMWipAdjustment.finPeriodID.FromCurrent>
						.And<PMAccountGroup.type.IsEqual<AccountType.expense>
						.And<PMProject.contractID.IsEqual<@P.AsInt>>>>
			.AggregateTo<
					GroupBy<PMTran.projectID>,
					Sum<PMTran.projectCuryAmount>>
			.View.ReadOnly.Select(this, projectID);

			return result?.ProjectCuryAmount;
		}

		private Dictionary<int?, decimal?> _projectPeriodBillingsCache = null;
		private decimal? GetProjectPeriodBillingsAmount(int projectID)
		{
			if (!BulkMode)
				return _GetProjectPeriodBillingsAmount(projectID);

			if (_projectPeriodBillingsCache == null)
				_projectPeriodBillingsCache = SelectFrom<PMTran>
				.InnerJoin<PMProject>.On<PMTran.projectID.IsEqual<PMProject.contractID>>
				.Where<PMTran.finPeriodID.IsEqual<PMWipAdjustment.finPeriodID.FromCurrent>
						.And<PMTran.tranType.IsEqual<BatchModule.moduleAR>
						.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
						.And<PMProject.nonProject.IsEqual<False>
						.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
							.Or<PMProject.defaultBranchID.IsNull>>
						.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
						.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>>
			.AggregateTo<
					GroupBy<PMTran.projectID>,
					Sum<PMTran.projectCuryAmount>>
			.View.ReadOnly.Select(this).RowCast<PMTran>().ToDictionary(key => key.ProjectID, value => value.ProjectCuryAmount);

			if (_projectPeriodBillingsCache.TryGetValue(projectID, out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectPeriodBillingsAmount(int projectID)
		{
			PMTran result = SelectFrom<PMTran>
				.InnerJoin<PMProject>.On<PMTran.projectID.IsEqual<PMProject.contractID>>
				.Where<PMTran.finPeriodID.IsEqual<PMWipAdjustment.finPeriodID.FromCurrent>
						.And<PMTran.tranType.IsEqual<BatchModule.moduleAR>
						.And<PMProject.contractID.IsEqual<@P.AsInt>>>>
			.AggregateTo<
					GroupBy<PMTran.projectID>,
					Sum<PMTran.projectCuryAmount>>
			.View.ReadOnly.Select(this, projectID);

			return result?.ProjectCuryAmount;
		}

		private Dictionary<int?, decimal?> _projectBillingsToPeriodCache = null;
		private decimal? GetProjectBillingsToPeriodAmount(int projectID)
		{
			if (!BulkMode)
				return _GetProjectBillingsToPeriodAmount(projectID);

			if (_projectBillingsToPeriodCache == null)
				_projectBillingsToPeriodCache = SelectFrom<PMTran>
				.InnerJoin<PMProject>.On<PMTran.projectID.IsEqual<PMProject.contractID>>
				.Where<PMTran.date.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
						.And<PMTran.tranType.IsEqual<BatchModule.moduleAR>
						.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
						.And<PMProject.nonProject.IsEqual<False>
						.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
							.Or<PMProject.defaultBranchID.IsNull>>
						.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
						.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>>
			.AggregateTo<
					GroupBy<PMTran.projectID>,
					Sum<PMTran.projectCuryAmount>>
			.View.ReadOnly.Select(this).RowCast<PMTran>().ToDictionary(key => key.ProjectID, value => value.ProjectCuryAmount);

			if (_projectBillingsToPeriodCache.TryGetValue(projectID, out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectBillingsToPeriodAmount(int projectID)
		{
			PMTran result = SelectFrom<PMTran>
				.InnerJoin<PMProject>.On<PMTran.projectID.IsEqual<PMProject.contractID>>
				.Where<PMTran.date.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
						.And<PMTran.tranType.IsEqual<BatchModule.moduleAR>
						.And<PMProject.contractID.IsEqual<@P.AsInt>>>>
			.AggregateTo<
					GroupBy<PMTran.projectID>,
					Sum<PMTran.projectCuryAmount>>
			.View.ReadOnly.Select(this, projectID);

			return result?.ProjectCuryAmount;
		}

		private Dictionary<ProjectBudgetKey, decimal?> _projectBudgetPendingAmountCache = null;
		private decimal? GetProjectBudgetPendingAmount(int projectID, string budgetType)
		{
			if (!BulkMode)
				return _GetProjectBudgetPendingAmount(projectID, budgetType);

			if (_projectBudgetPendingAmountCache == null)
				_projectBudgetPendingAmountCache = SelectFrom<PMChangeOrderBudget>
						.InnerJoin<PMChangeOrder>.On<PMChangeOrderBudget.refNbr.IsEqual<PMChangeOrder.refNbr>>
						.InnerJoin<PMProject>.On<PMChangeOrder.FK.Project>
						.Where<PMChangeOrder.date.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
							.And<PMChangeOrder.released.IsEqual<False>>
							.And<PMChangeOrder.status.IsIn<ChangeOrderStatus.open, ChangeOrderStatus.onHold, ChangeOrderStatus.pendingApproval>>
							.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
							.And<PMProject.nonProject.IsEqual<False>
							.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
								.Or<PMProject.defaultBranchID.IsNull>>
							.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
							.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>
					.AggregateTo<
							GroupBy<PMChangeOrderBudget.projectID>,
							GroupBy<PMChangeOrderBudget.type>,
							Sum<PMChangeOrderBudget.amount>>
					.View.ReadOnly.Select(this).RowCast<PMChangeOrderBudget>().ToDictionary(key => new ProjectBudgetKey(key.ProjectID.Value, key.Type), value => value.Amount);

			if (_projectBudgetPendingAmountCache.TryGetValue(new ProjectBudgetKey(projectID, budgetType), out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectBudgetPendingAmount(int projectID, string budgetType)
		{
			PMChangeOrderBudget result = SelectFrom<PMChangeOrderBudget>
						.InnerJoin<PMChangeOrder>.On<PMChangeOrderBudget.refNbr.IsEqual<PMChangeOrder.refNbr>>
						.InnerJoin<PMProject>.On<PMChangeOrder.FK.Project>
						.Where<PMChangeOrder.date.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
							.And<PMChangeOrder.released.IsEqual<False>
							.And<PMChangeOrder.status.IsIn<ChangeOrderStatus.open, ChangeOrderStatus.onHold, ChangeOrderStatus.pendingApproval>
							.And<PMChangeOrderBudget.type.IsEqual<@P.AsString>
							.And<PMProject.contractID.IsEqual<@P.AsInt>>>>>>
					.AggregateTo<
							GroupBy<PMChangeOrderBudget.projectID>,
							Sum<PMChangeOrderBudget.amount>>
					.View.ReadOnly.Select(this, budgetType, projectID);

			return result?.Amount;
		}

		private Dictionary<ProjectBudgetKey, decimal?> _projectBudgetChangedAmountCache = null;
		private decimal? GetProjectBudgetChangedAmount(int projectID, string budgetType)
		{
			if (!BulkMode)
				return _GetProjectBudgetChangedAmount(projectID, budgetType);

			if (_projectBudgetChangedAmountCache == null)
				_projectBudgetChangedAmountCache = SelectFrom<PMChangeOrderBudget>
						.InnerJoin<PMChangeOrder>.On<PMChangeOrderBudget.refNbr.IsEqual<PMChangeOrder.refNbr>>
						.InnerJoin<PMProject>.On<PMChangeOrder.FK.Project>
						.Where<PMChangeOrder.completionDate.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
							.And<PMChangeOrder.released.IsEqual<True>>
							.And<PMChangeOrder.status.IsEqual<ChangeOrderStatus.closed>>
							.And<PMProject.baseType.IsEqual<CT.CTPRType.project>
							.And<PMProject.nonProject.IsEqual<False>
							.And<PMProject.defaultBranchID.IsEqual<PMWipAdjustment.branchID.FromCurrent>
								.Or<PMProject.defaultBranchID.IsNull>>
							.And<PMProject.curyID.IsEqual<PMWipAdjustment.curyID.FromCurrent>
							.And<PMWipAdjustment.projectStatus.FromCurrent.Contains<PMProject.status>>>>>>
					.AggregateTo<
							GroupBy<PMChangeOrderBudget.projectID>,
							GroupBy<PMChangeOrderBudget.type>,
							Sum<PMChangeOrderBudget.amount>>
					.View.ReadOnly.Select(this).RowCast<PMChangeOrderBudget>().ToDictionary(key => new ProjectBudgetKey(key.ProjectID.Value, key.Type), value => value.Amount);

			if (_projectBudgetChangedAmountCache.TryGetValue(new ProjectBudgetKey(projectID, budgetType), out var result))
				return result;

			return null;
		}

		private decimal? _GetProjectBudgetChangedAmount(int projectID, string budgetType)
		{
			PMChangeOrderBudget result = SelectFrom<PMChangeOrderBudget>
						.InnerJoin<PMChangeOrder>.On<PMChangeOrderBudget.refNbr.IsEqual<PMChangeOrder.refNbr>>
						.InnerJoin<PMProject>.On<PMChangeOrder.FK.Project>
						.Where<PMChangeOrder.completionDate.IsLessEqual<PMWipAdjustment.projectionDate.FromCurrent>
							.And<PMChangeOrder.released.IsEqual<True>
							.And<PMChangeOrder.status.IsEqual<ChangeOrderStatus.closed>
							.And<PMChangeOrderBudget.type.IsEqual<@P.AsString>
							.And<PMProject.contractID.IsEqual<@P.AsInt>>>>>>
					.AggregateTo<
							GroupBy<PMChangeOrderBudget.projectID>,
							Sum<PMChangeOrderBudget.amount>>
					.View.ReadOnly.Select(this, budgetType, projectID);

			return result?.Amount;
		}
		#endregion
	}
}
