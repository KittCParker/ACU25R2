using PX.Common;
using PX.Data;
using PX.Data.Api.Export;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.Common;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Payroll.Data;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PR
{
	[NonOptimizable(IgnoreOptimizationBehavior = true)]
	public class PRPayBatchEntry : PXGraph<PRPayBatchEntry, PRBatch>, PXImportAttribute.IPXPrepareItems
	{
		public PRPayBatchEntry()
		{
			AddEmployees.SetEnabled(false);
			ImportTimeActivities.SetEnabled(false);
			ViewEarningDetails.SetEnabled(false);

			Employees.AllowInsert = false;
			Employees.AllowDelete = false;
			Employees.Cache.Adjust<PXUIFieldAttribute>().
				ForAllFields(field => field.Enabled = false).
				For<EPEmployee.selected>(field => field.Enabled = true);

			TimeActivities.AllowInsert = false;
			TimeActivities.AllowDelete = false;
			TimeActivities.Cache.Adjust<PXUIFieldAttribute>().
				ForAllFields(field => field.Enabled = false).
				For<PMTimeActivity.selected>(field => field.Enabled = true);

			Deductions.AllowInsert = false;
			Deductions.AllowDelete = false;
			BatchOvertimeRules.AllowInsert = false;
			BatchOvertimeRules.AllowDelete = false;

			PXImportAttribute import = EarningDetails.GetAttribute<PXImportAttribute>();
			if (import != null)
			{
				import.RowImporting += RowImporting;
			}

			if (this.IsContractBasedAPI)
			{
				this.RowSelected.AddHandler<PRBatch>(FetchTransactionsFromCBAPIRowSelected);
			}
		}

		public override bool IsDirty
		{
			get
			{
				Employees.Cache.IsDirty = false;
				return base.IsDirty;
			}
		}

		public override bool CanClipboardCopyPaste() => false;

		#region Views
		//The three "Dummy" views below are needed to avoid "Invalid column name" error with a list of existing fields of the PREmployee table/DAC.
		[PXHidden]
		[PXCopyPasteHiddenView]
		public PXSelect<BAccount> DummyBAccountView;
		[PXHidden]
		[PXCopyPasteHiddenView]
		public PXSelect<Vendor> DummyVendorView;
		[PXHidden]
		[PXCopyPasteHiddenView]
		public PXSelect<EPEmployee> DummyEmployeeView;

		public SelectFrom<PRBatch>.Where<MatchWithPayGroup<PRBatch.payGroupID>>.View Document;
		public SelectFrom<PRBatch>.Where<PRBatch.batchNbr.IsEqual<PRBatch.batchNbr.AsOptional>>.View CurrentDocument;

		public SelectFrom<PRBatchEmployee>.
			Where<MatchWithBranch<PRBatchEmployee.branchID>.
				And<MatchWithPayGroup<PRBatchEmployee.payGroupID>.
				And<PRBatchEmployee.batchNbr.IsEqual<PRBatch.batchNbr.FromCurrent>>>>.View Transactions;

		public SelectFrom<PRBatchEmployee>.
			Where<PRBatchEmployee.batchNbr.IsEqual<PRBatchEmployee.batchNbr.AsOptional>.
				And<PRBatchEmployee.employeeID.IsEqual<PRBatchEmployee.employeeID.AsOptional>>>.View CurrentTransaction;

		public SelectFrom<PREarningDetail>
			.LeftJoin<PRLocation>.On<PREarningDetail.FK.Location>
			.LeftJoin<Address>.On<PRLocation.FK.Address>
			.Where<PREarningDetail.batchNbr.IsEqual<PRBatch.batchNbr.FromCurrent>
				.And<PREarningDetail.employeeID.IsEqual<PRBatchEmployee.employeeID.AsOptional>>
				.And<PREarningDetail.isFringeRateEarning.IsEqual<False>>
				.And<PREarningDetail.paymentDocType.IsNull
					.Or<PREarningDetail.paymentDocType.IsNotEqual<PayrollType.voidCheck>>>>
			.OrderBy<PREarningDetail.date.Asc, PREarningDetail.sortingRecordID.Asc, PREarningDetail.rate.Asc>.View EmployeeEarningDetails;

		[PXImport(typeof(PRBatch))]
		public PXSelect<PREarningDetail,
			Where<PREarningDetail.batchNbr, Equal<Current<PRBatch.batchNbr>>,
				And<PREarningDetail.isFringeRateEarning, Equal<False>,
				And<Where<PREarningDetail.paymentDocType, IsNull, Or<PREarningDetail.paymentDocType, NotEqual<PayrollType.voidCheck>>>>>>,
			OrderBy<Asc<PREarningDetail.employeeAcctCD, Asc<PREarningDetail.date, Asc<PREarningDetail.sortingRecordID, Asc<PREarningDetail.rate>>>>>>
			EarningDetails;

		public PXSelect<PREarningDetail,
			Where<PREarningDetail.batchNbr, Equal<Current<PRBatchEmployee.batchNbr>>,
				And<PREarningDetail.isFringeRateEarning, Equal<False>,
				And<Where<PREarningDetail.paymentDocType, IsNull,
					Or<PREarningDetail.paymentDocType, NotEqual<PayrollType.voidCheck>>>>>>,
			OrderBy<Asc<PREarningDetail.date, Asc<PREarningDetail.sortingRecordID, Asc<PREarningDetail.rate>>>>> AllEarningDetails;

		public SelectFrom<PMTimeActivityExt>
			.InnerJoin<PREmployee>
				.On<PMTimeActivity.ownerID.IsEqual<PREmployee.defContactID>>
			.InnerJoin<GL.Branch>
				.On<PREmployee.parentBAccountID.IsEqual<GL.Branch.bAccountID>>
			.LeftJoin<PREarningDetail>
				.On<PREarningDetail.sourceType.IsEqual<EarningDetailSourceType.timeActivity>
					.And<PMTimeActivity.noteID.IsEqual<PREarningDetail.sourceNoteID>>>
			.LeftJoin<PRBatch>
				.On<PREarningDetail.FK.PayrollBatch
					.And<PRBatch.status.IsEqual<BatchStatus.hold>
						.Or<PRBatch.status.IsEqual<BatchStatus.balanced>>>>
			.LeftJoin<PRPayment>
				.On<PREarningDetail.FK.Payment
					.And<PRPayment.voided.IsNotEqual<True>>
					.And<PRPayment.docType.IsNotEqual<PayrollType.voidCheck>>>
			.Where<PREmployee.payGroupID.IsEqual<PRBatch.payGroupID.FromCurrent>
				.And<PREmployee.activeInPayroll.IsEqual<True>>
				.And<PREmployee.vStatus.IsEqual<VendorStatus.active>>
				.And<MatchWithBranch<GL.Branch.branchID>>
				.And<PMTimeActivity.trackTime.IsEqual<True>>
				.And<PMTimeActivity.isCorrected.IsEqual<False>>
				.And<Where<DateDiff<PMTimeActivityExt.date, PRBatch.startDate.FromCurrent, DateDiff.day>, LessEqual<int2>>>
				.And<Where<DateDiff<PRBatch.endDate.FromCurrent, PMTimeActivityExt.date, DateDiff.day>, LessEqual<int2>>>>
			.OrderBy<PREarningDetail.sourceNoteID.Asc, PREmployee.acctCD.Asc, PMTimeActivity.date.Asc>.View TimeActivities;

		public SelectFrom<PRBatchDeduct>
			.InnerJoin<PRDeductCode>.On<PRDeductCode.codeID.IsEqual<PRBatchDeduct.codeID>>
			.Where<PRBatchDeduct.batchNbr.IsEqual<PRBatch.batchNbr.FromCurrent>>.View Deductions;

		public SelectFrom<PRBatchOvertimeRule>.InnerJoin<PROvertimeRule>.
			On<PRBatchOvertimeRule.overtimeRuleID.IsEqual<PROvertimeRule.overtimeRuleID>>.
			Where<PRBatchOvertimeRule.batchNbr.IsEqual<PRBatch.batchNbr.FromCurrent>>.View BatchOvertimeRules;

		public SelectFrom<PRPayment>.Where<PRPayment.released.IsEqual<False>.
			And<PRPayment.payBatchNbr.IsEqual<P.AsString>>>.View NonReleasedPayBatchPayments;

		public PXFilter<TaxUpdateHelpers.UpdateTaxesWarning> UpdateTaxesPopupView;
		public SelectFrom<PRTaxUpdateHistory>.View UpdateHistory;

		public PXFilter<ImportTimeActivitiesFilter> ImportTimeActivitiesFilter;

		#region Populate Earning Details Dataviews
		[PXHidden]
		public PXSelect<PREarningDetail, Where<PREarningDetail.batchNbr, Equal<Current<PRBatch.batchNbr>>>> TransactionDetails;

		public PXSelectJoin<
			ARSPCommnHistory,
			InnerJoin<ARSPCommissionPeriod,
				On<ARSPCommissionPeriod.commnPeriodID, Equal<ARSPCommnHistory.commnPeriod>>>,
			Where<ARSPCommnHistory.pRProcessedDate, IsNull,
				And<ARSPCommissionPeriod.status, Equal<Required<ARSPCommissionPeriod.status>>,
				And<ARSPCommnHistory.salesPersonID, Equal<Required<ARSPCommnHistory.salesPersonID>>>>>>
			CommissionHistory;
		#endregion

		#region  Employees Lookup
		public PXFilter<AddEmployeeFilter> AddEmployeeFilter;
		public PXFilter<PRBatchTotalsFilter> PRBatchTotalsFilter;
		public SelectFrom<NonSelectableEmployee>.View NonSelectableEmployees;

		[PXFilterable]
		[PXCopyPasteHiddenView]
		public SelectFrom<PREmployee>.
			InnerJoin<GL.Branch>.On<PREmployee.parentBAccountID.IsEqual<GL.Branch.bAccountID>>.
			Where<MatchWithBranch<GL.Branch.branchID>.
				And<MatchWithPayGroup<PREmployee.payGroupID>>.
				And<MatchPRCountry<PREmployee.countryID>>.
				And<EPEmployee.vStatus.IsEqual<VendorStatus.active>>.
				And<PREmployee.activeInPayroll.IsEqual<True>.
				And<PREmployee.payGroupID.IsEqual<PRBatch.payGroupID.FromCurrent>>.
				And<AddEmployeeFilter.employeeClassID.FromCurrent.IsNull.
					Or<PREmployee.employeeClassID.IsEqual<AddEmployeeFilter.employeeClassID.FromCurrent>>>.
				And<AddEmployeeFilter.employeeType.FromCurrent.IsNull.
					Or<PREmployee.empType.IsEqual<AddEmployeeFilter.employeeType.FromCurrent>>>>>.View
			Employees;

		#endregion
		#endregion

		#region Data View Delegates

		protected virtual IEnumerable transactions()
		{
			if (Document.Current == null)
			{
				return null;
			}

			PXView negativeHoursEarningsView = new PXView(this, false, EarningDetails.View.BqlSelect);
			negativeHoursEarningsView.WhereAnd(typeof(Where<PREarningDetail.hours.IsLess<decimal0>>));
			HashSet<int?> employeesWithNegativeHoursEarnings = negativeHoursEarningsView.SelectMulti().Select(x => ((PREarningDetail)x).EmployeeID).ToHashSet();

			PXView query = new PXView(this, false, Transactions.View.BqlSelect);
			List<PRBatchEmployee> result = new List<PRBatchEmployee>();
			bool voidPayCheckExist = false;

			int totalRows = 0;
			int startRow = PXView.StartRow;
			foreach (PRBatchEmployee batchEmployee in query.Select(PXView.Currents, PXView.Parameters, PXView.Searches, PXView.SortColumns,
				PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows))
			{
				if (Document.Current.Status != BatchStatus.Hold && Document.Current.Status != BatchStatus.Balanced)
				{
					IEnumerable<PRPayment> payments = SelectFrom<PRPayment>.
						Where<PRPayment.payBatchNbr.IsEqual<PRBatch.batchNbr.FromCurrent>.
							And<PRPayment.employeeID.IsEqual<P.AsInt>>>.View.Select(this, batchEmployee.EmployeeID).FirstTableItems;

					foreach (PRPayment payment in payments)
					{
						batchEmployee.PaymentRefNbr = payment.RefNbr;

						if (payment.DocType == Document.Current.PayrollType)
							batchEmployee.PaymentDocAndRef = payment.PaymentDocAndRef;

						if (payment.DocType == PayrollType.VoidCheck)
						{
							batchEmployee.VoidPaymentDocAndRef = payment.PaymentDocAndRef;
							voidPayCheckExist = true;
						}
					}
				}

				batchEmployee.HasNegativeHoursEarnings = employeesWithNegativeHoursEarnings.Contains(batchEmployee.EmployeeID);
				result.Add(batchEmployee);
			}

			PXUIFieldAttribute.SetVisible<PRBatchEmployee.voidPaymentDocAndRef>(Transactions.Cache, null, voidPayCheckExist);

			PXView.StartRow = 0;
			return result;
		}

		protected virtual IEnumerable employees()
		{
			int startRow = PXView.StartRow;
			int totalRows = 0;

			PXView query = new PXView(this, false, Employees.View.BqlSelect);
			List<PXView.PXSearchColumn> searchColumns = Employees.View.GetContextualExternalSearchColumns();
			PXFilterRow[] externalFilters = Employees.View.GetExternalFilters();

			IEnumerable<PXResult<PREmployee, GL.Branch>> filteredEmployees = query.Select(PXView.Currents, PXView.Parameters,
				searchColumns.GetSearches(), searchColumns.GetSortColumns(), searchColumns.GetDescendings(),
				externalFilters, ref startRow, PXView.MaximumRows, ref totalRows).
				Select(x => (PXResult<PREmployee, GL.Branch>)x);

			PXView.StartRow = 0;

			bool selectedEmployeesExist =
				filteredEmployees.Any(item => ((PREmployee)item)?.Selected == true);

			AddEmployeeFilter.Current.SelectedEmployeesExist = selectedEmployeesExist;
			AddSelectedEmployees.SetEnabled(selectedEmployeesExist);
			AddSelectedEmployeesAndClose.SetEnabled(selectedEmployeesExist);

			return filteredEmployees;
		}

		protected virtual IEnumerable timeActivities()
		{
			IEnumerable result =
				ImportTimeActivitiesHelper.TimeActivitiesDelegate(this, TimeActivities.View, EarningDetails.Cache, ImportTimeActivitiesFilter.Current, Document.Current?.StartDate, Document.Current?.EndDate, out bool selectedTimeActivitiesExist);

			AddSelectedTimeActivities.SetEnabled(selectedTimeActivitiesExist);
			AddSelectedTimeActivitiesAndClose.SetEnabled(selectedTimeActivitiesExist);

			return result;
		}

		#endregion

		#region Preferences
		public PXSetup<PRSetup> Preferences;
		public class SetupValidation : PRSetupValidation<PRPayBatchEntry> { }
		#endregion

		#region CacheAttached
		[EmployeeActiveInPayrollBatch]
		[PXDBDefault(typeof(PRBatchEmployee.employeeID))]
		[PXParent(typeof(Select<
			PRBatchEmployee,
			Where<PRBatchEmployee.batchNbr, Equal<Current<PREarningDetail.batchNbr>>,
				And<PRBatchEmployee.employeeID, Equal<Current<PREarningDetail.employeeID>>,
				And<Where<Current<PREarningDetail.paymentDocType>, IsNull,
					Or<Current<PREarningDetail.paymentDocType>, NotEqual<PayrollType.voidCheck>>>>>>>))]
		protected virtual void _(Events.CacheAttached<PREarningDetail.employeeID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Employee", Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<PREmployee.acctCD> e) { }

		[PXDBString(3)]
		[PXUIField(DisplayName = "Deduction Calculation Method")]
		[DedCntCalculationMethod.List]
		protected void _(Events.CacheAttached<PRDeductCode.dedCalcType> e) { }

		[PRCurrency]
		[PXUIField(DisplayName = "Deduction Amount")]
		protected void _(Events.CacheAttached<PRDeductCode.dedAmount> e) { }

		[PXDBDecimal]
		[PXUIField(DisplayName = "Deduction Percent")]
		protected void _(Events.CacheAttached<PRDeductCode.dedPercent> e) { }

		[PXDBString(3)]
		[PXUIField(DisplayName = "Benefit Calculation Method")]
		[DedCntCalculationMethod.List]
		protected void _(Events.CacheAttached<PRDeductCode.cntCalcType> e) { }

		[PRCurrency]
		[PXUIField(DisplayName = "Benefit Amount")]
		protected void _(Events.CacheAttached<PRDeductCode.cntAmount> e) { }

		[PXDBDecimal]
		[PXUIField(DisplayName = "Benefit Percent")]
		protected void _(Events.CacheAttached<PRDeductCode.cntPercent> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDBDateAttribute))]
		[DateInPeriod(typeof(PRBatch), typeof(PRBatch.startDate), typeof(PRBatch.endDate), nameof(EmployeeEarningDetails))]
		protected virtual void _(Events.CacheAttached<PREarningDetail.date> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(EarningsAccountAttribute), nameof(EarningsAccountAttribute.PayGroupField), typeof(PRBatch.payGroupID))]
		protected virtual void _(Events.CacheAttached<PREarningDetail.accountID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(EarningSubAccountAttribute), nameof(EarningSubAccountAttribute.PayGroupIDField), typeof(PRBatch.payGroupID))]
		protected virtual void _(Events.CacheAttached<PREarningDetail.subID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[Branch(
			typeof(Parent<PRBatchEmployee.branchID>),
			typeof(SearchFor<BranchWithAddress.branchID>),
			IsDetail = false)]
		[PXRestrictor(typeof(Where<PRBatchEmployee.employeeCountryID.FromCurrent.IsNull.Or<BranchWithAddress.addressCountryID.IsEqual<PRBatchEmployee.employeeCountryID.FromCurrent>>>),
			Messages.PaymentBranchCountryNotMatching, new[] { typeof(PRPayment.countryID), typeof(BranchWithAddress.addressCountryID) })]
		protected virtual void _(Events.CacheAttached<PREarningDetail.branchID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(
			typeof(Where<PRLocation.isActive.IsEqual<True>
						.Or<PRBatch.payrollType.FromCurrent.IsNotEqual<PayrollType.regular>>>), Messages.LocationIsInactive, typeof(PRLocation.locationID))]
		protected virtual void _(Events.CacheAttached<PREarningDetail.locationID> e) { }
		#endregion

		#region Event Handlers

		protected virtual void _(Events.RowSelected<PRBatch> e)
		{
			PRBatch currentBatch = Document.Current;

			bool fullBatchVisible = PRBatchTotalsFilter.Current.HideTotals != true;

			bool addEmployeeActionEnabled =
				currentBatch != null &&
				!string.IsNullOrWhiteSpace(currentBatch.PayrollType) &&
				!string.IsNullOrWhiteSpace(currentBatch.PayGroupID) &&
				!string.IsNullOrWhiteSpace(currentBatch.PayPeriodID) &&
				currentBatch.StartDate != null &&
				currentBatch.EndDate != null &&
				currentBatch.Status != BatchStatus.Open &&
				currentBatch.Status != BatchStatus.Closed;
			AddEmployees.SetEnabled(addEmployeeActionEnabled);
			ImportTimeActivities.SetEnabled(addEmployeeActionEnabled);

			bool releaseButtonEnabled =
				currentBatch != null &&
				currentBatch.Status == BatchStatus.Balanced &&
				currentBatch.NumberOfEmployees > 0 &&
				fullBatchVisible;

			bool allowBatchModification =
				currentBatch != null &&
				(currentBatch.Status == BatchStatus.Hold ||
				 currentBatch.Status == BatchStatus.Balanced);

			Delete.SetEnabled(allowBatchModification && fullBatchVisible);
			Document.AllowDelete = allowBatchModification && fullBatchVisible;
			Document.AllowUpdate = allowBatchModification;

			Transactions.AllowDelete = allowBatchModification;

			EarningDetails.AllowInsert = addEmployeeActionEnabled;
			EarningDetails.AllowUpdate = allowBatchModification;
			EarningDetails.AllowDelete = allowBatchModification;

			EmployeeEarningDetails.AllowInsert = allowBatchModification;
			EmployeeEarningDetails.AllowUpdate = allowBatchModification;
			EmployeeEarningDetails.AllowDelete = allowBatchModification;

			CopySelectedEarningDetailLine.SetEnabled(allowBatchModification);
			CopySelectedEmployeeEarningDetailLine.SetEnabled(allowBatchModification);

			BatchOvertimeRules.AllowUpdate = allowBatchModification;

			Release.SetEnabled(releaseButtonEnabled);
			CheckTaxUpdateTimestamp.SetEnabled(true);
			RedirectTaxMaintenance.SetEnabled(true);
		}

		protected virtual void FetchTransactionsFromCBAPIRowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			this.RowSelected.RemoveHandler<PRBatch>(FetchTransactionsFromCBAPIRowSelected);
			Transactions.Select();
			this.RowSelected.AddHandler<PRBatch>(FetchTransactionsFromCBAPIRowSelected);
		}

		protected virtual void _(Events.RowSelected<PRBatchEmployee> e)
		{
			PRBatchEmployee row = e.Row;
			PXCache cache = e.Cache;
			ViewEarningDetails.SetEnabled(row != null);

			if (row?.HasNegativeHoursEarnings == true)
			{
				string error = string.Format(Messages.NegativeHoursEarnings, row.AcctCD);
				PXUIFieldAttribute.SetWarning<PRBatchEmployee.hourQty>(cache, row, error);
			}
			else
			{
				PXUIFieldAttribute.SetWarning<PRBatchEmployee.hourQty>(cache, row, null);
			}

			if (Preferences.Current?.EnablePieceworkEarningType == false && row?.HourQty > 0m && row?.Rate == 0m)
			{
				PXUIFieldAttribute.SetWarning<PRBatchEmployee.rate>(cache, row, Messages.PayRateNotFound);
			}
			else
			{
				PXUIFieldAttribute.SetWarning<PRBatchEmployee.rate>(cache, row, null);
			}
		}

		protected virtual void _(Events.RowSelected<PRBatchOvertimeRule> e)
		{
			if (e.Row == null || !BatchOvertimeRules.AllowUpdate)
				return;

			bool overtimeRuleEnabled = Document.Current.IsWeeklyOrBiWeeklyPeriod == true || e.Row.RuleType == PROvertimeRuleType.Daily;
			PXUIFieldAttribute.SetEnabled(BatchOvertimeRules.Cache, e.Row, overtimeRuleEnabled);
			if (!overtimeRuleEnabled)
				PXUIFieldAttribute.SetWarning<PROvertimeRule.overtimeRuleID>(BatchOvertimeRules.Cache, e.Row, Messages.WeeklyOvertimeRulesApplyToWeeklyPeriods);
		}

		protected virtual void _(Events.RowSelected<PREmployee> e)
		{
			PREmployee currentEmployee = e.Row;
			if (currentEmployee?.BAccountID == null)
				return;

			NonSelectableEmployee nonSelectableEmployee =
				NonSelectableEmployees.Cache.Cached.Cast<NonSelectableEmployee>().FirstOrDefault(item => item.EmployeeID == currentEmployee.BAccountID);

			if (!string.IsNullOrWhiteSpace(nonSelectableEmployee?.ErrorMessage))
			{
				PXUIFieldAttribute.SetEnabled(Employees.Cache, currentEmployee, false);
				PXUIFieldAttribute.SetWarning<PREmployee.acctName>(Employees.Cache, currentEmployee, nonSelectableEmployee.ErrorMessage);
			}
		}

		protected virtual void _(Events.RowSelected<AddEmployeeFilter> e)
		{
			bool isRegularHoursTypeSetUp = !string.IsNullOrWhiteSpace(PRSetupMaint.GetEarningTypeFromSetup<PRSetup.regularHoursType>(this));
			bool isHolidaysTypeSetUp = !string.IsNullOrWhiteSpace(PRSetupMaint.GetEarningTypeFromSetup<PRSetup.holidaysType>(this));
			bool useQuickPayEnabled = isRegularHoursTypeSetUp && isHolidaysTypeSetUp;
			bool useSalesCommissionsEnabled = !string.IsNullOrWhiteSpace(PRSetupMaint.GetEarningTypeFromSetup<PRSetup.commissionType>(this));

			PXUIFieldAttribute.SetEnabled<AddEmployeeFilter.useQuickPay>(e.Cache, e.Row, useQuickPayEnabled);
			if (!isRegularHoursTypeSetUp && !isHolidaysTypeSetUp)
				PXUIFieldAttribute.SetWarning<AddEmployeeFilter.useQuickPay>(e.Cache, e.Row, Messages.RegularAndHolidaysTypesAreNotSetUp);
			else if (!isRegularHoursTypeSetUp)
				PXUIFieldAttribute.SetWarning<AddEmployeeFilter.useQuickPay>(e.Cache, e.Row, Messages.RegularHoursTypeIsNotSetUp);
			else if (!isHolidaysTypeSetUp)
				PXUIFieldAttribute.SetWarning<AddEmployeeFilter.useQuickPay>(e.Cache, e.Row, Messages.HolidaysTypeIsNotSetUp);

			PXUIFieldAttribute.SetEnabled<AddEmployeeFilter.useSalesComm>(e.Cache, e.Row, useSalesCommissionsEnabled);
			if (!useSalesCommissionsEnabled)
				PXUIFieldAttribute.SetWarning<AddEmployeeFilter.useSalesComm>(e.Cache, e.Row, Messages.CommissionTypeIsNotSetUp);
		}

		protected virtual void _(Events.RowSelected<PREarningDetail> e)
		{
			string salariedExemptError = null;
			if (EmployeeType.IsOvertimeEarningForSalariedExempt<PRBatchEmployee>(e.Cache, e.Row))
			{
				salariedExemptError = Messages.SalariedExemptWithOT;
			}

			PXUIFieldAttribute.SetWarning<PREarningDetail.typeCD>(e.Cache, e.Row, salariedExemptError);
			PXUIFieldAttribute.SetEnabled<PREarningDetail.excelRecordID>(e.Cache, e.Row, false);
			ImportTimeActivitiesHelper.EarningDetailSelected(e.Cache, e.Row, true, out bool warningOnHoursField);
		}

		protected virtual void _(Events.RowSelected<PMTimeActivityExt> e)
		{
			ImportTimeActivitiesHelper.TimeActivitySelected(e, TimeActivities.Cache);
		}

		protected virtual void _(Events.FieldUpdated<EPEmployee.selected> e)
		{
			if (!e.ExternalCall)
			{
				return;
			}

			AddEmployeeFilter.Current.SelectedEmployeesExist =
				e.NewValue as bool? == true ||
				Employees.Select().FirstTableItems.Any(item => item.Selected == true);
		}

		protected virtual void _(Events.FieldUpdated<PRBatch.applyOvertimeRules> e)
		{
			bool applyOvertimeRules = e.NewValue as bool? ?? false;

			if (applyOvertimeRules)
				ReinsertBatchOvertimeRules();
			else
				DeleteBatchOvertimeRules();
		}

		protected virtual void _(Events.FieldUpdated<PRBatch.payPeriodID> e)
		{
			var row = e.Row as PRBatch;
			if (row == null)
			{
				return;
			}

			ReinsertBatchDeductions();
			if (row.ApplyOvertimeRules == true)
			{
				ReinsertBatchOvertimeRules();
			}
		}

		protected virtual void _(Events.FieldUpdated<PRBatch.payGroupID> e)
		{
			var row = e.Row as PRBatch;
			if (row == null)
				return;

			e.Cache.SetDefaultExt<PRBatch.payPeriodID>(row);
		}

		protected virtual void _(Events.RowUpdated<PRBatchEmployee> e)
		{
			if (Document.Cache.Deleted.OfType<PRBatch>().Any(payrollBatch => payrollBatch.BatchNbr == e.Row?.BatchNbr))
				return;

			PRBatch batch = Document.Current;

			if (e.ExternalCall)
			{
				PXFormulaAttribute.CalcAggregate<PRBatchEmployee.amount>(Transactions.Cache, batch);
				Document.Update(batch);
			}
		}

		protected virtual void _(Events.FieldVerifying<PREarningDetail.employeeID> e)
		{
			if (!e.ExternalCall || TrySelectPayrollBatchEmployee(e.NewValue as int?, out string errorMessage))
				return;

			e.Cancel = true;
			e.NewValue = null;
			e.Cache.RaiseExceptionHandling<PREarningDetail.employeeID>(e.Row, e.NewValue, new PXSetPropertyException(errorMessage, PXErrorLevel.Error));
		}

		protected virtual void _(Events.FieldUpdated<PREarningDetail.employeeID> e)
		{
			if (!IsImportFromExcel)
			{
				e.Cache.SetValue<PREarningDetail.locationID>(e.Row, value: null);
				e.Cache.SetDefaultExt<PREarningDetail.locationID>(e.Row);
			}

			if (e.ExternalCall)
			{
				bool payrollBatchEmployeeRecordCreated = CreatePayrollBatchEmployee(e.NewValue as int?);

				if (payrollBatchEmployeeRecordCreated)
				{
					e.Cache.SetDefaultExt<PREarningDetail.branchID>(e.Row);
				}
				else if (!IsContractBasedAPI)
				{
					e.Cache.SetValue<PREarningDetail.branchID>(e.Row, value: null);
					e.Cache.SetDefaultExt<PREarningDetail.branchID>(e.Row);
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<PREarningDetail.projectID> e)
		{
			if (!IsImportFromExcel)
				e.Cache.SetDefaultExt<PREarningDetail.locationID>(e.Row);
		}

		protected virtual void _(Events.FieldUpdating<PRBatchEmployee.employeeID> e)
		{
			if (IsImport && e.NewValue != null && e.NewValue is string acctCD)
			{
				int? employeeID = SelectFrom<PREmployee>.Where<PREmployee.acctCD.IsEqual<P.AsString>>.View.Select(this, acctCD).TopFirst?.BAccountID;

				CreatePayrollBatchEmployee(employeeID);
				if (employeeID != null)
					e.NewValue = employeeID;
			}
		}

		protected virtual void _(Events.FieldUpdated<PRBatchEmployee.employeeID> e)
		{
			if (IsImport && e.NewValue is int employeeID && (Transactions.Current == null || Transactions.Current.EmployeeID != employeeID))
			{
				Transactions.Current = Transactions.Search<PRBatchEmployee.employeeID>(employeeID).TopFirst;
			}
		}

		public void _(Events.FieldVerifying<PREarningDetail.amount> e)
		{
			PREarningType earningType = (PXSelectorAttribute.Select(e.Cache, e.Row, nameof(PREarningDetail.typeCD)) as EPEarningType)?.GetExtension<PREarningType>();
			if (earningType?.IsAmountBased == true)
			{
				CheckForNegative<PREarningDetail.amount>(e.NewValue as decimal?);
			}
		}

		public void _(Events.FieldVerifying<PREarningDetail.units> e)
		{
			CheckForNegative<PREarningDetail.units>(e.NewValue as decimal?);
		}

		public void _(Events.FieldVerifying<PREarningDetail.rate> e)
		{
			CheckForNegative<PREarningDetail.rate>(e.NewValue as decimal?);
		}

		public void _(Events.FieldSelecting<PRDeductCode.dedCalcType> e)
		{
			PRDeductCode row = e.Row as PRDeductCode;
			if (row == null || row.ContribType != ContributionType.EmployerContribution)
			{
				return;
			}

			e.ReturnValue = null;
		}

		public void _(Events.FieldSelecting<PRDeductCode.cntCalcType> e)
		{
			PRDeductCode row = e.Row as PRDeductCode;
			if (row == null || row.ContribType != ContributionType.EmployeeDeduction)
			{
				return;
			}

			e.ReturnValue = null;
		}

		protected virtual void _(Events.FieldSelecting<PREarningDetail, PREarningDetail.excelRecordID> e)
		{
			e.ReturnValue = GetExcelRecordID(e.Row);
		}

		protected virtual void _(Events.FieldDefaulting<PREarningDetail, PREarningDetail.excelRecordID> e)
		{
			e.NewValue = GetExcelRecordID(e.Row);
		}

		protected virtual void _(Events.FieldSelecting<PRBatchTotalsFilter.totalEarnings> e)
		{
			if (e.Row == null || Document.Current.BatchNbr == null)
			{
				return;
			}

			if (PRBatchTotalsFilter.Current.TotalEarnings != Document.Current.TotalEarnings)
			{
				UpdateFilterAmount<PRBatchTotalsFilter.totalEarnings>(Document.Current.TotalEarnings.GetValueOrDefault(), e.Args);
			}
		}

		protected virtual void _(Events.FieldSelecting<PRBatchTotalsFilter.totalHourQty> e)
		{
			if (e.Row == null || Document.Current.BatchNbr == null)
			{
				return;
			}

			if (PRBatchTotalsFilter.Current.TotalHourQty != Document.Current.TotalHourQty)
			{
				UpdateFilterAmount<PRBatchTotalsFilter.totalHourQty>(Document.Current.TotalHourQty.GetValueOrDefault(), e.Args);
			}
		}

		protected virtual void _(Events.RowDeleted<PRBatchEmployee> e)
		{
			if (e.Row == null)
			{
				return;
			}

			if (PRBatchTotalsFilter.Current.HideTotals == false)
			{
				PRBatchTotalsFilter.Current.TotalHourQty = Document.Current.TotalHourQty;
				PRBatchTotalsFilter.Current.TotalEarnings = Document.Current.TotalEarnings;
			}
			else
			{
				PRBatchTotalsFilter.Current.TotalEarnings = null;
				PRBatchTotalsFilter.Current.TotalHourQty = null;
			}
		}

		protected virtual string GetExcelRecordID(PREarningDetail earningDetail)
		{
			return earningDetail?.RecordID > 0 ? earningDetail.RecordID.ToString() : Messages.NewKey;
		}

		protected virtual void RowImporting(object sender, PXImportAttribute.RowImportingEventArgs e)
		{
			string recordIDName = nameof(PREarningDetail.RecordID);
			string excelRecordIDName = nameof(PREarningDetail.ExcelRecordID);

			if (e.Values.Contains(excelRecordIDName))
			{
				e.Keys[recordIDName] = e.Values[excelRecordIDName];
				e.Values[recordIDName] = e.Values[excelRecordIDName];
				e.Values.Remove(excelRecordIDName);
			}

			if (e.Keys.Contains(recordIDName))
			{
				if (e.Mode == PXImportAttribute.ImportMode.Value.InsertAllRecords ||
					int.TryParse(e.Keys[recordIDName] as string, out int recordID) && EarningDetails.Search<PREarningDetail.recordID>(recordID).TopFirst == null)
				{
					e.Keys.Remove(recordIDName);
					e.Values.Remove(recordIDName);
				}
			}
		}

		#region PXImportAttribute.IPXPrepareItems
		public virtual bool PrepareImportRow(string viewName, IDictionary keys, IDictionary values)
		{
			if (viewName == nameof(EarningDetails))
				return PrepareEarningDetailImport(values);

			return true;
		}

		public virtual bool RowImporting(string viewName, object row)
		{
			// row is always null
			return true;
		}

		public virtual bool RowImported(string viewName, object row, object oldRow)
		{
			return true;
		}

		public virtual void PrepareItems(string viewName, IEnumerable items)
		{
			// https://asiablog.acumatica.com/2016/12/enabling-upload-from-excel-for-the-grid.html
			// "PrepareItems – Used to review items before import, but right now does not execute for performance optimizations."
		}
		#endregion PXImportAttribute.IPXPrepareItems

		#region Event Handler Helpers
		private void ReinsertBatchDeductions()
		{
			Deductions.Select().ForEach(x => Deductions.Delete(x));
			foreach (PRDeductCode deductCode in SelectFrom<PRDeductCode>.Where<PRDeductCode.isActive.IsEqual<True>
				.And<PRDeductCode.isWorkersCompensation.IsEqual<False>>
				.And<PRDeductCode.isCertifiedProject.IsEqual<False>>
				.And<PRDeductCode.isUnion.IsEqual<False>>
				.And<MatchPRCountry<PRDeductCode.countryID>>>
				.View.Select(this))
			{
				var batchDeduct = new PRBatchDeduct()
				{
					CodeID = deductCode.CodeID
				};
				Deductions.Insert(batchDeduct);
			}
		}

		private void ReinsertBatchOvertimeRules()
		{
			PXResultset<PROvertimeRule> activeOvertimeRules =
				SelectFrom<PROvertimeRule>.
				Where<PROvertimeRule.isActive.IsEqual<True>
					.And<MatchPRCountry<PROvertimeRule.countryID>>>.View.Select(this);

			bool weeklyOvertimeRulesAllowed = Document.Current.IsWeeklyOrBiWeeklyPeriod == true;
			DeleteBatchOvertimeRules();
			foreach (PROvertimeRule overtimeRule in activeOvertimeRules)
			{
				PRBatchOvertimeRule batchOvertimeRule = new PRBatchOvertimeRule
				{
					OvertimeRuleID = overtimeRule.OvertimeRuleID,
					IsActive = weeklyOvertimeRulesAllowed || overtimeRule.RuleType == PROvertimeRuleType.Daily
				};
				BatchOvertimeRules.Update(batchOvertimeRule);
			}
		}

		private void DeleteBatchOvertimeRules()
		{
			BatchOvertimeRules.Select().ForEach(batchOvertimeRule => BatchOvertimeRules.Delete(batchOvertimeRule));
		}

		public virtual void CheckForNegative<TField>(decimal? newValue, string message = Messages.InvalidNegative) where TField : IBqlField
		{
			if (newValue < 0)
			{
				throw new PXSetPropertyException<TField>(message, PXErrorLevel.Error);
			}
		}

		protected virtual bool PrepareEarningDetailImport(IDictionary values)
		{
			string acctCD = values[nameof(PREarningDetail.EmployeeID)] as string;

			if (!CheckEmployeeForImport(acctCD, out string errorMessage))
			{
				PXTrace.WriteError(errorMessage);
				return false;
			}

			if (values.Contains(nameof(PREarningDetail.ManualRate)))
			{
				values.Remove(nameof(PREarningDetail.ManualRate));
			}

			return true;
		}

		protected virtual bool CheckEmployeeForImport(string acctCD, out string errorMessage)
		{
			errorMessage = null;
			if (string.IsNullOrEmpty(acctCD))
			{
				errorMessage = Messages.EmployeeIDCannotBeNull;
				return false;
			}

			PREmployee payrollEmployee = Employees.Search<PREmployee.acctCD>(acctCD);

			if (payrollEmployee == null)
			{
				errorMessage = string.Format(Messages.EmployeeCannotBeAddedToPayrollBatch, acctCD);
				return false;
			}

			if (!TrySelectPayrollBatchEmployee(payrollEmployee.BAccountID, out errorMessage))
				return false;

			CreatePayrollBatchEmployee(payrollEmployee.BAccountID);
			return true;
		}

		[Obsolete(Common.Messages.MethodIsObsoleteRemoveInLaterAcumaticaVersions)]
		protected virtual void AddPayrollBatchEmployeeIfNotExists(int? employeeID)
		{
			CreatePayrollBatchEmployee(employeeID);
		}

		protected virtual bool CreatePayrollBatchEmployee(int? employeeID)
		{
			if (employeeID == null)
				return false;

			var existingPRBatchEmployeeRecord = Transactions.Search<PRBatchEmployee.employeeID>(employeeID).TopFirst;
			if (existingPRBatchEmployeeRecord != null)
			{
				Transactions.Current = existingPRBatchEmployeeRecord;
				return false;
			}

			Transactions.Current = null;

			PRBatchEmployee newPRBatchEmployeeRecord = new PRBatchEmployee();
			newPRBatchEmployeeRecord.EmployeeID = employeeID;
			newPRBatchEmployeeRecord = Transactions.Insert(newPRBatchEmployeeRecord);

			Transactions.Current = newPRBatchEmployeeRecord;

			return true;
		}

		protected virtual bool TrySelectPayrollBatchEmployee(int? employeeID, out string errorMessage)
		{
			errorMessage = null;
			if (employeeID == null)
				return true;

			PRBatchEmployee existingPRBatch = GetPayrollBatchesForCurrentPeriod(new[] { employeeID.Value }).Values.FirstOrDefault();
			if (existingPRBatch != null)
			{
				//ToDo: AC-338207 the error message does not match the triggering condition
				errorMessage = Messages.EmployeeAlreadyAddedToAnotherBatch;
				return false;
			}

			PRPayment existingPRPayment = GetPaymentsForCurrentPeriod(new[] { employeeID.Value }).Values.FirstOrDefault();
			if (existingPRPayment != null)
			{
				//ToDo: AC-338207 the error message does not match the triggering condition
				errorMessage = GetExistingPRPaymentErrorMessage(existingPRPayment);
				return false;
			}

			return true;
		}

		protected virtual void SetRegularAmountWarning(PXCache cache, PRBatchEmployee row, PRBatch batch, string regularHoursType)
		{
			PREmployee employee = PREmployee.PK.Find(this, row.EmployeeID);

			EmploymentDates employmentDates = EmploymentHistoryHelper.GetEmploymentDates(this, row.EmployeeID, batch.EndDate);
			if (employmentDates.ContinuousHireDate > batch.StartDate)
			{
				PXUIFieldAttribute.SetWarning<PRBatchEmployee.amount>(cache, row, PXMessages.LocalizeFormatNoPrefix(Messages.BatchEmployeeIsHiredAfterPeriodStart, employee.AcctCD));
				return;
			}
			if (employmentDates.TerminationDate < batch.EndDate)
			{
				PXUIFieldAttribute.SetWarning<PRBatchEmployee.amount>(cache, row, PXMessages.LocalizeFormatNoPrefix(Messages.BatchEmployeeIsTerminatedBeforePeriodEnd, employee.AcctCD));
				return;
			}

			List<PREmployeeEarning> employeeEarnings = RegularAmountAttribute.GetEmployeeBaseEarningsForPeriod(this, row.EmployeeID, regularHoursType, batch.StartDate, batch.EndDate);
			if (RegularAmountAttribute.EarningsOverlap(employeeEarnings))
			{
				PXUIFieldAttribute.SetWarning<PRBatchEmployee.amount>(cache, row, PXMessages.LocalizeFormatNoPrefix(Messages.BatchEmployeeCompensationIsChanged, employee.AcctCD));
				return;
			}

			PXUIFieldAttribute.SetWarning<PRBatchEmployee.amount>(cache, row, null);
		}

		protected virtual void UpdateFilterAmount<TField>(decimal amount, PXFieldSelectingEventArgs e)
			where TField : IBqlField
		{
			if (Transactions.Select().Count != Document.Current.NumberOfEmployees.GetValueOrDefault())
			{
				PRBatchTotalsFilter.Current.HideTotals = true;
				e.ReturnValue = null;

				PXUIFieldAttribute.SetWarning<TField>(PRBatchTotalsFilter.View.Cache, PRBatchTotalsFilter.Current, Messages.NoAccessToAllEmployeesInPRBatch);
			}
			else
			{
				PRBatchTotalsFilter.Current.HideTotals = false;
				e.ReturnValue = amount;
			}
		}

		#endregion
		#endregion

		#region Actions
		public PXAction<PRBatch> Release;
		[PXUIField(DisplayName = "Release", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton()]
		public virtual IEnumerable release(PXAdapter adapter)
		{
			Actions.PressSave();
			PRBatch currentBatch = Document.Current;
			if (currentBatch.Status != BatchStatus.Balanced)
				yield break;

			foreach (PREarningDetail earning in EarningDetails.Select())
			{
				CheckForNegative<PREarningDetail.hours>(earning.Hours, Messages.CantReleaseWithNegativeHours);
				if (EmployeeType.IsOvertimeEarningForSalariedExempt<PRBatchEmployee>(EarningDetails.Cache, earning))
				{
					throw new PXException(Messages.SalariedExemptWithOTCheckEarnings);
				}
			}

			PXLongOperation.StartOperation(this, () =>
			{
				using (PXTransactionScope transactionScope = new PXTransactionScope())
				{
					PRPayBatchEntry graph = PXGraph.CreateInstance<PRPayBatchEntry>();
					graph.Document.Current = currentBatch;
					graph.CreatePayments(currentBatch);

					currentBatch.Open = true;
					graph.Document.Update(currentBatch);
					if (graph.Caches[typeof(PRPayment)] != null)
					{
						graph.Caches[typeof(PRPayment)].Clear();
						graph.Caches[typeof(PRPayment)].ClearQueryCache();
					}
					graph.Actions.PressSave();
					transactionScope.Complete(graph);
				}
			});

			yield return Document.Current;
		}

		private void CreatePayments(PRBatch currentBatch)
		{
			List<PRBatchEmployee> employeesInCurrent = Transactions.Select().FirstTableItems.ToList();
			Dictionary<int, PRPayment> existingPayments = GetPaymentsForCurrentPeriod(employeesInCurrent.Select(x => x.EmployeeID.GetValueOrDefault()).ToArray());
			foreach (PRBatchEmployee batchEmployee in employeesInCurrent)
			{
				if (!MatchPRCountry<PRBatchEmployee.employeeCountryID>.Verify(Transactions.Cache, batchEmployee))
				{
					continue;
				}

				if (existingPayments.TryGetValue(batchEmployee.EmployeeID.GetValueOrDefault(), out PRPayment existingPayment))
				{
					EPEmployee currentEmployee =
						SelectFrom<EPEmployee>.Where<EPEmployee.bAccountID.IsEqual<P.AsInt>>.View.
						SelectSingleBound(this, null, batchEmployee.EmployeeID);

					//ToDo: AC-338207 the error message does not match the triggering condition
					throw new PXException(Messages.EmployeeAlreadyAddedToPaycheckBatchRelease,
						existingPayment.PaymentDocAndRef, string.Format("{0}:{1}", currentEmployee.AcctCD, currentEmployee.AcctName));
				}

				PRPayment payment = new PRPayment();

				payment.PayBatchNbr = currentBatch.BatchNbr;
				payment.DocType = currentBatch.PayrollType;
				payment.Hold = Preferences.Current.HoldEntry;
				payment.Released = false;
				payment.PayGroupID = currentBatch.PayGroupID;
				payment.PayPeriodID = currentBatch.PayPeriodID;
				payment.StartDate = currentBatch.StartDate;
				payment.TransactionDate = currentBatch.TransactionDate;

				payment.EmployeeID = batchEmployee.EmployeeID;
				payment.EmpType = batchEmployee.EmpType;
				payment.RegularAmount = batchEmployee.RegularAmount;
				payment.ManualRegularAmount = batchEmployee.ManualRegularAmount;

				PRPayChecksAndAdjustments payCheckGraph = PXGraph.CreateInstance<PRPayChecksAndAdjustments>();
				payment = payCheckGraph.InsertNewPayment(payment);

				PayRateAttribute.StopRateCalculation(EmployeeEarningDetails.Cache);
				PayRateAttribute.StopRateCalculation(payCheckGraph.Earnings.Cache);

				AttachEarningDetailsToPayment(batchEmployee, payment, payCheckGraph);
				payCheckGraph.Actions.PressSave();

				var employeeEarningDetails = new Dictionary<(string TypeCD, int? LocationID), PREarningDetail[]>();

				foreach (IGrouping<(string TypeCD, int? LocationID), PREarningDetail> groupItem in 
					EmployeeEarningDetails.Select(batchEmployee.EmployeeID).FirstTableItems.GroupBy(item => (item.TypeCD, item.LocationID)).ToArray())
				{
					employeeEarningDetails[groupItem.Key] = groupItem.Select(item => item).ToArray();
				}

				foreach (PRPaymentEarning paymentEarning in payCheckGraph.SummaryEarnings.Select().FirstTableItems)
				{
					if (employeeEarningDetails.TryGetValue((paymentEarning.TypeCD, paymentEarning.LocationID), out PREarningDetail[] childrenEarningDetails))
					{
						paymentEarning.Rate = PaymentEarningRateAttribute.GetPaymentEarningRate(paymentEarning, childrenEarningDetails);
						payCheckGraph.SummaryEarnings.Update(paymentEarning);
					}
				}
				payCheckGraph.Actions.PressSave();
			}
		}

		private Dictionary<int, PRPayment> GetPaymentsForCurrentPeriod(int[] employeeIDs)
		{
			PXView query = new SelectFrom<PRPayment>.
				Where<PRPayment.payGroupID.IsEqual<PRBatch.payGroupID.FromCurrent>.
					And<PRPayment.payPeriodID.IsEqual<PRBatch.payPeriodID.FromCurrent>>.
					And<PRPayment.voided.IsNotEqual<True>>.
					And<PRPayment.employeeID.IsIn<P.AsInt>>>.View(this).View;

			if (Document.Current.PayrollType == PayrollType.Regular)
			{
				query.WhereAnd<Where<PRPayment.docType.IsEqual<PayrollType.regular>.Or<PRPayment.docType.IsNotEqual<PayrollType.voidCheck>.And<PRPayment.released.IsEqual<False>>>>>();
			}
			else
			{
				query.WhereAnd<Where<PRPayment.docType.IsNotEqual<PayrollType.voidCheck>.And<PRPayment.released.IsEqual<False>>>>();
			}

			return query
				.SelectMulti(employeeIDs)
				.RowCast<PRPayment>()
				.ToDictionary(item => item.EmployeeID.GetValueOrDefault());
		}

		private Dictionary<int, PRBatchEmployee> GetPayrollBatchesForCurrentPeriod(int[] employeeIDsInPayGroup)
		{
			PXView query = new SelectFrom<PRBatchEmployee>.
				InnerJoin<PRBatch>.On<PRBatch.batchNbr.IsEqual<PRBatchEmployee.batchNbr>>.
				Where<Brackets<PRBatch.batchNbr.IsNotEqual<PRBatch.batchNbr.FromCurrent>.
						Or<PRBatch.batchNbr.FromCurrent.IsNull>>.
								And<PRBatch.open.IsEqual<False>>.
					And<PRBatch.closed.IsEqual<False>>.
					And<PRBatch.payPeriodID.IsEqual<PRBatch.payPeriodID.FromCurrent>>.
					And<PRBatch.payGroupID.IsEqual<PRBatch.payGroupID.FromCurrent>>.
					And<PRBatchEmployee.employeeID.IsIn<P.AsInt>>>.View(this).View;

			if (Document.Current.PayrollType == PayrollType.Regular)
			{
				query.WhereAnd<Where<PRBatch.payrollType.IsEqual<PayrollType.regular>>>();
			}

			return query
				.SelectMulti(employeeIDsInPayGroup)
				.RowCast<PRBatchEmployee>()
				.ToDictionary(item => item.EmployeeID.GetValueOrDefault());
		}

		private void AttachEarningDetailsToPayment(PRBatchEmployee batchEmployee, PRPayment payment, PRPayChecksAndAdjustments payCheckGraph)
		{
			foreach (PREarningDetail earningDetail in EmployeeEarningDetails.Select(batchEmployee.EmployeeID))
			{
				earningDetail.PaymentDocType = payment.DocType;
				earningDetail.PaymentRefNbr = payment.RefNbr;

				PREarningDetail copy = (PREarningDetail)EmployeeEarningDetails.Cache.CreateCopy(earningDetail);
				payCheckGraph.Earnings.Cache.RaiseRowInserted(earningDetail);
				EmployeeEarningDetails.Cache.RestoreCopy(earningDetail, copy);
				EmployeeEarningDetails.Update(earningDetail);
			}
		}

		public PXAction<PRBatch> ViewEarningDetails;
		[PXUIField(DisplayName = "Employee Earning Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable viewEarningDetails(PXAdapter adapter)
		{
			if (EmployeeEarningDetails.AskExt() == WebDialogResult.OK)
			{
				return adapter.Get();
			}

			EmployeeEarningDetails.Cache.Clear();
			return adapter.Get();
		}

		public PXAction<PRBatch> ViewPayCheck;
		[PXUIField(DisplayName = "View Paycheck", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton()]
		protected virtual void viewPayCheck()
		{
			ViewEmployeePaycheck(false);
		}

		public PXAction<PRBatch> ViewVoidPayCheck;
		[PXUIField(DisplayName = "View Void Paycheck", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton()]
		protected virtual void viewVoidPayCheck()
		{
			ViewEmployeePaycheck(true);
		}
		
		public PXAction<PRBatch> ViewTimeActivity;
		[PXUIField(DisplayName = "View Time Activity", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		protected virtual void viewTimeActivity()
		{
			ImportTimeActivitiesHelper.ViewTimeActivity(this, EarningDetails.Current);
		}

		public PXAction<PRBatch> CopySelectedEarningDetailLine;
		[PXUIField(DisplayName = "Copy Selected Entry", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable copySelectedEarningDetailLine(PXAdapter adapter)
		{
			return CopySelectedEarningDetailRecord(adapter, EarningDetails.Cache);
		}

		public PXAction<PRBatch> CopySelectedEmployeeEarningDetailLine;
		[PXUIField(DisplayName = "Copy Selected Entry", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable copySelectedEmployeeEarningDetailLine(PXAdapter adapter)
		{
			return CopySelectedEarningDetailRecord(adapter, EmployeeEarningDetails.Cache);
		}

		protected virtual IEnumerable CopySelectedEarningDetailRecord(PXAdapter adapter, PXCache earningDetailsCache)
		{
			RegularAmountAttribute.EnforceEarningDetailUpdate<PRBatchEmployee.regularAmount>(Transactions.Cache, Transactions.Current, false);
			EarningDetailHelper.CopySelectedEarningDetailRecord(earningDetailsCache);
			RegularAmountAttribute.EnforceEarningDetailUpdate<PRBatchEmployee.regularAmount>(Transactions.Cache, Transactions.Current, true);
			return adapter.Get();
		}

		public PXAction<PRBatch> ImportTimeActivities;
		[PXUIField(DisplayName = "Import Time Activities", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable importTimeActivities(PXAdapter adapter)
		{
			PrepareTimeActivitiesPanel(false);

			TimeActivities.AskExt();

			TimeActivities.Cache.Clear();
			return adapter.Get();
		}

		public PXAction<PRBatch> ToggleSelectedTimeActivities;
		[PXUIField(DisplayName = "Toggle Selected")]
		[PXProcessButton]
		public virtual IEnumerable toggleSelectedTimeActivities(PXAdapter adapter)
		{
			ImportTimeActivitiesHelper.ToggleSelectedTimeActivities(TimeActivities.Select(), TimeActivities.Cache, ImportTimeActivitiesFilter.Current);

			return adapter.Get();
		}

		public PXAction<PRBatch> AddSelectedTimeActivities;
		[PXUIField(DisplayName = "Add", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable addSelectedTimeActivities(PXAdapter adapter)
		{
			try
			{
				AddTimeActivities();
			}
			finally
			{
				PrepareTimeActivitiesPanel(true);
			}
			return adapter.Get();
		}

		public PXAction<PRBatch> AddSelectedTimeActivitiesAndClose;
		[PXUIField(DisplayName = "Add & Close", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable addSelectedTimeActivitiesAndClose(PXAdapter adapter)
		{
			AddTimeActivities();
			return adapter.Get();
		}

		public PXAction<PRBatch> AddEmployees;
		[PXUIField(DisplayName = "Add Employees", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable addEmployees(PXAdapter adapter)
		{
			//Employees.ClearDialog();
			PrepareEmployeesPanel(false, true);

			Employees.AskExt();

			Employees.Cache.Clear();
			NonSelectableEmployees.Cache.Clear();
			return adapter.Get();
		}

		public PXAction<PRBatch> ToggleSelected;
		[PXUIField(DisplayName = "Toggle Selected")]
		[PXProcessButton]
		public virtual IEnumerable toggleSelected(PXAdapter adapter)
		{
			ToggleSelectedEmployees();
			return adapter.Get();
		}

		public PXAction<PRBatch> AddSelectedEmployees;
		[PXUIField(DisplayName = "Add", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable addSelectedEmployees(PXAdapter adapter)
		{
			List<PRBatch> list = adapter.Get<PRBatch>().ToList();
			if (list.Count == 0)
			{
				throw new PXException(Messages.Document_Status_Invalid);
			}

			AddSelectedEmployeesProc(list.First(), true);
			return list;
		}

		public PXAction<PRBatch> AddSelectedEmployeesAndClose;
		[PXUIField(DisplayName = "Add & Close", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXLookupButton]
		public virtual IEnumerable addSelectedEmployeesAndClose(PXAdapter adapter)
		{
			List<PRBatch> list = adapter.Get<PRBatch>().ToList();
			if (list.Count == 0)
			{
				throw new PXException(Messages.Document_Status_Invalid);
			}

			AddSelectedEmployeesProc(list.First(), false);
			return list;
		}

		public CatchRightsErrorAction<PRPayment> CheckTaxUpdateTimestamp;
		[PXButton]
		[PXUIField(Visible = false)]
		public virtual void checkTaxUpdateTimestamp()
		{
			if (!TaxUpdateHelpers.CheckTaxUpdateTimestamp(UpdateHistory.View))
			{
				UpdateTaxesPopupView.Current.Message = PXMessages.LocalizeNoPrefix(Messages.TaxUpdateNeeded);
				UpdateTaxesPopupView.AskExt();
			}
		}

		public PXAction<PRPayment> RedirectTaxMaintenance;
		[PXButton]
		[PXUIField(DisplayName = "Tax Maintenance")]
		protected virtual IEnumerable redirectTaxMaintenance(PXAdapter adapter)
		{
			PXRedirectHelper.TryRedirect(CreateInstance<PRTaxMaintenance>(), PXRedirectHelper.WindowMode.Same);
			return adapter.Get();
		}
		#endregion

		public void UpdatePayrollBatch(string batchNumber, int? employeeID, bool checkReleasedPayments)
		{
			if (string.IsNullOrWhiteSpace(batchNumber))
				return;

			PRBatch batch = CurrentDocument.Select(batchNumber);
			Document.Current = batch;
			PRBatchEmployee batchEmployee = CurrentTransaction.Select(batchNumber, employeeID);

			PXFormulaAttribute.CalcAggregate<PREarningDetail.amount>(EmployeeEarningDetails.Cache, batchEmployee);
			PXFormulaAttribute.CalcAggregate<PREarningDetail.hours>(EmployeeEarningDetails.Cache, batchEmployee);
			PXFormulaAttribute.CalcAggregate<PREarningDetail.rate>(EmployeeEarningDetails.Cache, batchEmployee);
			CurrentTransaction.Update(batchEmployee);

			PXFormulaAttribute.CalcAggregate<PRBatchEmployee.amount>(CurrentTransaction.Cache, batch);
			PXFormulaAttribute.CalcAggregate<PRBatchEmployee.hourQty>(CurrentTransaction.Cache, batch);
			PXFormulaAttribute.CalcAggregate<PREarningDetail.employeeID>(CurrentTransaction.Cache, batch);
			CurrentDocument.Update(batch);

			if (checkReleasedPayments)
				ClosePayBatchIfAllPaymentsAreReleased(batchNumber);

			Actions.PressSave();
		}

		private void ClosePayBatchIfAllPaymentsAreReleased(string payBatchNumber)
		{
			if (string.IsNullOrWhiteSpace(payBatchNumber))
				return;

			PRPayment nonReleasedPaymentInBatch = NonReleasedPayBatchPayments.SelectSingle(payBatchNumber);
			if (nonReleasedPaymentInBatch != null)
				return;

			PRBatch batch = CurrentDocument.Select(payBatchNumber);
			batch.Closed = true;
			CurrentDocument.Update(batch);
		}

		private void ViewEmployeePaycheck(bool voidPaycheck)
		{
			PRBatchEmployee batchEmployeeExt = Transactions.Current;
			if (batchEmployeeExt == null)
				return;

			string paymentDocType = voidPaycheck ? PayrollType.VoidCheck : Document.Current.PayrollType;

			PRPayment payment = SelectFrom<PRPayment>.
				Where<PRPayment.refNbr.IsEqual<P.AsString>.And<PRPayment.docType.IsEqual<P.AsString>>>.View.
				SelectSingleBound(this, null, batchEmployeeExt.PaymentRefNbr, paymentDocType);

			PRPayChecksAndAdjustments graph = PXGraph.CreateInstance<PRPayChecksAndAdjustments>();
			graph.Document.Current = payment;
			throw new PXRedirectRequiredException(graph, true, "Pay Checks and Adjustments");
		}

		private void PrepareEmployeesPanel(bool retainClassAndTypeFilters, bool allowSelection, AddEmployeeFilter addEmployeeFilter = null)
		{
			Employees.Cache.Clear();
			AddEmployeeFilter.Cache.Clear();
			NonSelectableEmployees.Cache.Clear();

			if (retainClassAndTypeFilters)
			{
				AddEmployeeFilter.Current = addEmployeeFilter;
			}
			else
			{
				Employees.View.RequestFiltersReset();
			}

			List<PREmployee> employeesInPayGroup = Employees.Select().FirstTableItems.ToList();
			List<PRBatchEmployee> employeesInCurrent = Transactions.Select().FirstTableItems.ToList();
			int[] employeeIDsInPayGroupAndNotInBatch = employeesInPayGroup
				.Select(x => x.BAccountID.GetValueOrDefault())
				.Except(employeesInCurrent.Select(x => x.EmployeeID.GetValueOrDefault()))
				.ToArray();
			Dictionary<int, PRBatchEmployee> existingBatchesWithSamePayPeriodForEmployeesNotInBatch = GetPayrollBatchesForCurrentPeriod(employeeIDsInPayGroupAndNotInBatch);
			Dictionary<int, PRPayment> existingPaymentsWithSamePayPeriodForEmployeesNotInBatch = GetPaymentsForCurrentPeriod(employeeIDsInPayGroupAndNotInBatch);
			foreach (PREmployee employee in employeesInPayGroup)
			{
				int employeeID = employee.BAccountID.Value;
				bool allowEmployeeSelection = true;
				string message = null;
				if (employeesInCurrent.Any(x => x.EmployeeID == employeeID))
				{
					allowEmployeeSelection = false;
					message = Messages.EmployeeAlreadyAddedToThisBatch;
				}

				if (allowEmployeeSelection)
				{
					if (existingBatchesWithSamePayPeriodForEmployeesNotInBatch.TryGetValue(employeeID, out PRBatchEmployee existingPRBatch))
					{
						allowEmployeeSelection = false;
						//ToDo: AC-338207 the error message does not match the triggering condition
						message = Messages.EmployeeAlreadyAddedToAnotherBatch;
					}

					if (allowEmployeeSelection)
					{
						if (existingPaymentsWithSamePayPeriodForEmployeesNotInBatch.TryGetValue(employeeID, out PRPayment existingPayment))
						{
							allowEmployeeSelection = false;
							//ToDo: AC-338207 the error message does not match the triggering condition
							message = GetExistingPRPaymentErrorMessage(existingPayment);
						}
					}
				}

				if (allowSelection)
				{
					if (allowEmployeeSelection)
						AddEmployeeFilter.Current.SelectedEmployeesExist = true;

					employee.Selected = allowEmployeeSelection;
					Employees.Cache.Update(employee);
				}

				if (!allowEmployeeSelection)
				{
					var nonSelectableEmployee = new NonSelectableEmployee
					{
						EmployeeID = employeeID,
						ErrorMessage = message
					};
					NonSelectableEmployees.Cache.SetStatus(nonSelectableEmployee, PXEntryStatus.Held);
				}
			}
			foreach (PRBatchEmployee employee in employeesInCurrent)
			{
				string regularEarningType = PRSetupMaint.GetEarningTypeFromSetup<PRSetup.regularHoursType>(this);
				if (string.IsNullOrEmpty(regularEarningType))
				{
					return;
				}

				SetRegularAmountWarning(this.Caches[typeof(PRBatchEmployee)], employee, Document.Current, regularEarningType);
			}
		}

		protected string GetExistingPRPaymentErrorMessage(PRPayment payment)
		{
			return payment.DocType == PayrollType.Regular ?
				string.Format(Messages.EmployeeAlreadyAddedToRegularPaycheck, payment.PaymentDocAndRef)
					: string.Format(Messages.EmployeeAlreadyAddedToNonRegularPaycheck, payment.PaymentDocAndRef);
		}

		private void ToggleSelectedEmployees()
		{
			bool employeeSelected = !(AddEmployeeFilter.Current.SelectedEmployeesExist == true);
			bool selectedEmployeesExist = false;

			foreach (EPEmployee employee in Employees.Select())
			{
				NonSelectableEmployee nonSelectableEmployee =
					NonSelectableEmployees.Cache.Cached.Cast<NonSelectableEmployee>().FirstOrDefault(item => item.EmployeeID == employee.BAccountID);

				if (nonSelectableEmployee != null)
					continue;

				employee.Selected = employeeSelected;
				if (employeeSelected)
					selectedEmployeesExist = true;
				Employees.Cache.Update(employee);
			}

			AddEmployeeFilter.Current.SelectedEmployeesExist = selectedEmployeesExist;
		}

		protected virtual void AddSelectedEmployeesProc(PRBatch current, bool retainEmployeePanelFilters)
		{
			Actions.PressSave();
			List<PREmployee> selectedEmployees = Employees.Select().FirstTableItems.Where(x => x.Selected == true).ToList();
			AddEmployeeFilter addEmployeeFilter = AddEmployeeFilter.Current;
			string employeeClassIDFilter = AddEmployeeFilter.Current.EmployeeClassID;
			string employeeTypeFilter = AddEmployeeFilter.Current.EmployeeType;
			PXLongOperation.StartOperation(this, () =>
			{
				PXLongOperation.SetCustomInfo(new AddSelectedEmployeesOperation(retainEmployeePanelFilters, addEmployeeFilter));
				PRPayBatchEntry payBatchGraph = CreateInstance<PRPayBatchEntry>();
				payBatchGraph.Document.Current = current;
				payBatchGraph.AddEmployeeFilter.Current = addEmployeeFilter;
				payBatchGraph.AddEarningDetailsForSelectedEmployees(selectedEmployees);
				payBatchGraph.Actions.PressSave();
			});
		}

		public void AddEarningDetailsForSelectedEmployees(List<PREmployee> selectedEmployees)
		{
			bool hasErrors = false;
			Transactions.Cache.ForceExceptionHandling = true;

			PRPayGroupYearSetup payGroupYearSetup = SelectFrom<PRPayGroupYearSetup>.
				Where<PRPayGroupYearSetup.payGroupID.IsEqual<PRBatch.payGroupID.FromCurrent>>.View.
				SelectSingleBound(this, new object[] { Document.Current });
			short numberOfPayPeriods = payGroupYearSetup?.FinPeriods ?? 0;

			foreach (PREmployee employee in selectedEmployees)
			{
				PRBatchEmployee newPRBatchEmployeeRecord = null;

				try
				{
					newPRBatchEmployeeRecord = new PRBatchEmployee();
					RegularAmountAttribute.EnforceEarningDetailUpdate<PRBatchEmployee.regularAmount>(Transactions.Cache, newPRBatchEmployeeRecord, false);
					newPRBatchEmployeeRecord.EmployeeID = employee.BAccountID;
					Transactions.Current = newPRBatchEmployeeRecord;
					newPRBatchEmployeeRecord = Transactions.Insert(newPRBatchEmployeeRecord);
					CreateTransactionDetails(employee, numberOfPayPeriods);
					RegularAmountAttribute.EnforceEarningDetailUpdate<PRBatchEmployee.regularAmount>(Transactions.Cache, newPRBatchEmployeeRecord, true);
				}
				catch (PXException exception)
				{
					hasErrors = true;
					PXTrace.WriteError(Messages.EmployeeEarningDetailsCreationFailed,
						$"{employee.AcctCD},{employee.AcctName}", exception.Message);

					if (newPRBatchEmployeeRecord != null)
						Transactions.Delete(newPRBatchEmployeeRecord);

					if (exception.MessageNoPrefix == Messages.ActivityNotReleased)
						throw new PXException(Messages.EarningDetailsCreationFailedBecauseOfTimeActivity);

					if (exception.MessageNoPrefix == Messages.EmployeeWasNotEmployed)
						throw new PXException(Messages.EarningDetailsCreationFailedBecauseOfDates);
				}
			}

			if (hasErrors)
				throw new PXException(Messages.EarningDetailsCreationFailedForSomeEmployees);
		}

		private void CreateTransactionDetails(PREmployee currentEmployee, short numberOfPayPeriods)
		{
			if (AddEmployeeFilter.Current.UseQuickPay != true &&
				AddEmployeeFilter.Current.UseTimeSheets != true &&
				AddEmployeeFilter.Current.UseSalesComm != true)
			{
				return;
			}

			int? currentEmployeeID = currentEmployee.BAccountID;
			if (currentEmployeeID == null)
				throw new PXException(Messages.EmployeeIDCannotBeNull);
			if (Document.Current.StartDate == null)
				throw new PXException(Messages.BatchStartDateCannotBeNull);
			if (Document.Current.EndDate == null)
				throw new PXException(Messages.BatchEndDateCannotBeNull);

			DateTime batchStartDate = Document.Current.StartDate.Value;
			DateTime batchEndDate = Document.Current.EndDate.Value;
			EmploymentPeriods employmentPeriods = GetEmploymentPeriods(currentEmployeeID, batchStartDate, batchEndDate);

			if (!employmentPeriods.EmployedForEntireBatchPeriod && !employmentPeriods.EmploymentDates.Any())
				throw new PXException(Messages.EmployeeWasNotEmployed);

			EarningDetailUpdateParameters updateParameters = new EarningDetailUpdateParameters(
				currentEmployee, currentEmployee.CalendarID, currentEmployee.HoursPerYear ?? 0m,
				batchStartDate, batchEndDate,
				employmentPeriods,
				PRSetupMaint.GetEarningTypeFromSetup<PRSetup.regularHoursType>(this),
				PRSetupMaint.GetEarningTypeFromSetup<PRSetup.holidaysType>(this),
				PRSetupMaint.GetEarningTypeFromSetup<PRSetup.commissionType>(this),
				Document.Current.TransactionDate.Value,
				numberOfPayPeriods);

			if (AddEmployeeFilter.Current.UseTimeSheets == true)
				UpdateUsingTimeActivities(updateParameters);

			if (AddEmployeeFilter.Current.UseQuickPay == true)
				UpdateUsingQuickPay(updateParameters);

			if (AddEmployeeFilter.Current.UseSalesComm == true)
			{
				UpdateUsingSalesCommissions(updateParameters);
			}
		}

		protected virtual EmploymentPeriods GetEmploymentPeriods(int? currentEmployeeID, DateTime batchStartDate, DateTime batchEndDate)
		{
			return EmploymentPeriods.GetEmploymentPeriods(this, currentEmployeeID, batchStartDate, batchEndDate);
		}

		private void UpdateUsingTimeActivities(EarningDetailUpdateParameters parameters)
		{
			//Get Activity records for the current employee within the batch start and end dates
			var timeActivities = PXSelectJoin<
				PMTimeActivity,
				InnerJoin<EPEmployee,
					On<PMTimeActivity.ownerID, Equal<EPEmployee.defContactID>>>,
				Where<EPEmployee.bAccountID, Equal<Required<EPEmployee.bAccountID>>,
					And<PMTimeActivity.trackTime, Equal<boolTrue>,
					And<PMTimeActivity.isCorrected, Equal<boolFalse>,
					And<PMTimeActivity.approvalStatus, NotEqual<ActivityStatusAttribute.rejected>,
					And<PMTimeActivity.approvalStatus, NotEqual<ActivityStatusAttribute.canceled>,
					And<DateDiff<PMTimeActivity.date, Current<PRBatch.startDate>, DateDiff.day>, LessEqual<int2>,
					And<DateDiff<Current<PRBatch.endDate>, PMTimeActivity.date, DateDiff.day>, LessEqual<int2>>>>>>>>,
				OrderBy<
					Asc<PMTimeActivity.date>>>
				.Select(this, parameters.CurrentEmployeeID);

			foreach (PMTimeActivity item in timeActivities)
			{
				DateTime activityDate = ImportTimeActivitiesHelper.GetTimeZoneAdjustedActivityDate(item);

				if (activityDate < Document.Current.StartDate.Value || activityDate.Date > Document.Current.EndDate.Value)
					continue;

				if (item.ApprovalStatus == ActivityStatusListAttribute.Open)
					throw new PXException(Messages.ActivityOnHold);

				if (item.ApprovalStatus == ApprovalStatusListAttribute.PendingApproval)
					throw new PXException(Messages.ActivityPendingApproval);

				if (item.ApprovalStatus != ActivityStatusListAttribute.Released)
					throw new PXException(Messages.ActivityNotReleased);
				
				if (!parameters.EmploymentPeriods.IsEmployedOnDate(activityDate))
					throw new PXException(Messages.ActivityWhenNotEmployed);

				AddTimeActivity(item, activityDate, false);
			}
		}

		protected virtual void AddTimeActivity(PMTimeActivity timeActivity, DateTime timeZoneAdjustedDate, bool allowZeroTimeSpent)
		{
			if (timeActivity.TimeSpent == null || !allowZeroTimeSpent && timeActivity.TimeSpent == 0 || timeActivity.Date == null)
			{
				return;
			}

			PREarningDetail earningDetail = FillEarningDetails(
				date: timeZoneAdjustedDate,
				earningTypeID: timeActivity.EarningTypeID,
				hours: Math.Round((decimal)timeActivity.TimeSpent / 60, 2),
				costCodeID: timeActivity.CostCodeID,
				certifiedJob: timeActivity.CertifiedJob,
				labourItemID: timeActivity.LabourItemID,
				projectID: timeActivity.ProjectID,
				projectTaskID: timeActivity.ProjectTaskID,
				unionID: timeActivity.UnionID,
				earningDetailSourceType: EarningDetailSourceType.TimeActivity,
				sourceNoteID: timeActivity.NoteID);
			earningDetail.WorkCodeID = timeActivity.WorkCodeID;
			earningDetail.ShiftID = timeActivity.ShiftID;
			earningDetail.UnionID = timeActivity.UnionID;
			TransactionDetails.Update(earningDetail);
		}
		
		private void UpdateUsingQuickPayForSalaried(EarningDetailUpdateParameters parameters)
		{
			if (parameters.RegularHoursEarningType == null && parameters.HolidaysEarningType == null)
				throw new PXException(Messages.RegularAndHolidaysTypesAreNotSetUp);

			if (parameters.RegularHoursEarningType == null)
				throw new PXException(Messages.RegularHoursTypeIsNotSetUp);

			if (parameters.HolidaysEarningType == null)
				throw new PXException(Messages.HolidaysTypeIsNotSetUp);

			if (parameters.NumberOfPayPeriods < 1)
				throw new PXException(Messages.IncorrectNumberOfPayPeriods);

			AddQuickPayHolidayEarningDetails(parameters, out decimal totalHolidayHours);

			decimal regularHoursForPayPeriod = parameters.WorkingHoursPerYear / parameters.NumberOfPayPeriods;
			if (regularHoursForPayPeriod >= totalHolidayHours)
				regularHoursForPayPeriod -= totalHolidayHours;
			else
				regularHoursForPayPeriod = 0;

			FillEarningDetails(
				date: parameters.BatchEndDate,
				earningTypeID: parameters.RegularHoursEarningType,
				hours: regularHoursForPayPeriod,
				earningDetailSourceType: EarningDetailSourceType.QuickPay,
				labourItemID: parameters.EPEmployeeInfo.LabourItemID);
		}

		private void UpdateUsingQuickPay(EarningDetailUpdateParameters parameters)
		{
			if (parameters.RegularHoursEarningType == null && parameters.HolidaysEarningType == null)
				throw new PXException(Messages.RegularAndHolidaysTypesAreNotSetUp);

			if (parameters.RegularHoursEarningType == null)
				throw new PXException(Messages.RegularHoursTypeIsNotSetUp);

			if (parameters.HolidaysEarningType == null)
				throw new PXException(Messages.HolidaysTypeIsNotSetUp);

			AddQuickPayRegularEarningDetails(parameters);
			AddQuickPayHolidayEarningDetails(parameters, out decimal totalHolidayHours);
		}

		private void AddQuickPayRegularEarningDetails(EarningDetailUpdateParameters parameters)
		{
			Dictionary<DateTime, decimal> importedHours = GetDailyHoursFromTimeActivities(parameters.CurrentEmployeeID);
			decimal totalImportedHours = importedHours.Values.Sum();

			Dictionary<DateTime, decimal> standardWorkingHours = GetStandardWorkingHours(parameters);
			decimal expectedWorkingHours = standardWorkingHours.Values.Sum();

			decimal totalQuickPayHours = expectedWorkingHours - totalImportedHours;

			if (totalQuickPayHours <= 0)
				return;

			Dictionary<DateTime, decimal> quickPayHours = new Dictionary<DateTime, decimal>();

			foreach (KeyValuePair<DateTime, decimal> dailyWorkingHours in standardWorkingHours)
			{
				if (!importedHours.TryGetValue(dailyWorkingHours.Key, out decimal importedDailyHours))
					importedDailyHours = 0;

				if (importedDailyHours >= dailyWorkingHours.Value)
					continue;

				decimal currentDayQuickPayHours = dailyWorkingHours.Value - importedDailyHours;
				if (currentDayQuickPayHours > totalQuickPayHours)
					currentDayQuickPayHours = totalQuickPayHours;

				totalQuickPayHours -= currentDayQuickPayHours;
				quickPayHours[dailyWorkingHours.Key] = currentDayQuickPayHours;

				if (totalQuickPayHours == 0)
					break;
			}

			foreach (KeyValuePair<DateTime, decimal> quickPayDailyHours in quickPayHours)
			{
				FillEarningDetails(
					date: quickPayDailyHours.Key,
					earningTypeID: parameters.RegularHoursEarningType,
					hours: quickPayDailyHours.Value,
					earningDetailSourceType: EarningDetailSourceType.QuickPay,
					labourItemID: parameters.EPEmployeeInfo.LabourItemID);
			}
		}

		private void AddQuickPayHolidayEarningDetails(EarningDetailUpdateParameters parameters, out decimal totalHolidayHours)
		{
			PXResultset<CSCalendarExceptions> calendarExceptions = SelectFrom<CSCalendarExceptions>.
				Where<CSCalendarExceptions.calendarID.IsEqual<P.AsString>.
					And<CSCalendarExceptions.date.IsGreaterEqual<P.AsDateTime.UTC>>.
					And<CSCalendarExceptions.date.IsLessEqual<P.AsDateTime.UTC>>>.View.
				Select(this, parameters.CalendarID, parameters.BatchStartDate, parameters.BatchEndDate);

			totalHolidayHours = 0;

			foreach (CSCalendarExceptions holiday in calendarExceptions)
			{
				if (holiday.StartTime == null || holiday.EndTime == null || holiday.Date == null)
					continue;

				DateTime holidayDate = holiday.Date.Value.Date;
				if (!parameters.EmploymentPeriods.IsEmployedOnDate(holidayDate))
					continue;

				decimal holidayHours = ((decimal)(holiday.EndTime.Value - holiday.StartTime.Value).TotalHours) - ((decimal)holiday.UnpaidTime.GetValueOrDefault() / 60);
				FillEarningDetails(
					date: holiday.Date,
					earningDetailSourceType: EarningDetailSourceType.QuickPay,
					earningTypeID: holiday.WorkDay == true ? parameters.RegularHoursEarningType : parameters.HolidaysEarningType,
					hours: holidayHours,
					labourItemID: parameters.EPEmployeeInfo.LabourItemID);

				totalHolidayHours += holidayHours;
			}
		}

		private Dictionary<DateTime, decimal> GetDailyHoursFromTimeActivities(int? currentEmployeeID)
		{
			var result = new Dictionary<DateTime, decimal>();
			foreach (PREarningDetail earningDetail in EmployeeEarningDetails.Select(currentEmployeeID))
			{
				if (earningDetail.SourceType == EarningDetailSourceType.TimeActivity &&
					earningDetail.UnitType == UnitType.Hour &&
					earningDetail.Hours != null &&
					earningDetail.Date != null)
				{
					DateTime date = earningDetail.Date.Value.Date;
					decimal hours = earningDetail.Hours.Value;

					if (result.ContainsKey(date))
						result[date] += hours;
					else
						result[date] = hours;
				}
			}

			return result;
		}

		private Dictionary<DateTime, decimal> GetStandardWorkingHours(EarningDetailUpdateParameters parameters)
		{
			var result = new Dictionary<DateTime, decimal>();
			if (string.IsNullOrWhiteSpace(parameters.CalendarID))
				return result;

			DateTime dateToCheck = parameters.BatchStartDate.Date;
			while (dateToCheck <= parameters.BatchEndDate.Date)
			{
				if (!parameters.EmploymentPeriods.IsEmployedOnDate(dateToCheck))
				{
					dateToCheck = dateToCheck.AddDays(1);
					continue;
				}

				decimal workingHours = 0;

				//Check if the current day is a holiday
				CSCalendarExceptions holidayCheck = SelectFrom<CSCalendarExceptions>.
					Where<CSCalendarExceptions.calendarID.IsEqual<P.AsString>.
						And<CSCalendarExceptions.date.IsEqual<P.AsDateTime.UTC>>>.View.ReadOnly.
					Select(this, parameters.CalendarID, dateToCheck);

				//If the current day is not a holiday day, add the hours
				if (holidayCheck == null)
					workingHours = GetCalendarDayWorkHours(dateToCheck, parameters.CalendarID);

				result[dateToCheck] = workingHours;
				dateToCheck = dateToCheck.AddDays(1);
			}

			return result;
		}

		private decimal GetCalendarDayWorkHours(DateTime date, string calendarID)
		{
			DayOfWeek dayOfWeek = date.DayOfWeek;

			if (!string.IsNullOrWhiteSpace(calendarID))
			{
				CSCalendar calendar = SelectFrom<CSCalendar>.
					Where<CSCalendar.calendarID.IsEqual<P.AsString>>.View.ReadOnly.
					Select(this, calendarID);

				if (calendar != null)
					return CalendarHelper.GetHoursWorkedOnDay(calendar, dayOfWeek);
			}

			return 0;
		}

		private void UpdateUsingSalesCommissions(EarningDetailUpdateParameters parameters)
		{
			if (parameters.EPEmployeeInfo.SalesPersonID == null)
				return;

			if (parameters.CommissionEarningType == null)
				throw new PXException(Messages.CommissionTypeIsNotSetUp);

			decimal commissionAmount = 0;

			ARSPCommnHistory commissionHistory = null;
			foreach (PXResult<ARSPCommnHistory, ARSPCommissionPeriod> employeeCommission in
				CommissionHistory.Select(ARSPCommissionPeriodStatus.Closed, parameters.EPEmployeeInfo.SalesPersonID))
			{
				commissionHistory = employeeCommission;
				commissionAmount += commissionHistory.CommnAmt ?? 0;
				commissionHistory.PRProcessedDate = parameters.TransactionDate;
				CommissionHistory.Update(commissionHistory);
			}

			if (commissionAmount <= 0)
				return;

			FillEarningDetails(
				date: parameters.BatchEndDate,
				earningDetailSourceType: EarningDetailSourceType.SalesCommission,
				earningTypeID: parameters.CommissionEarningType,
				hours: null,
				commissionAmount: commissionAmount,
				sourceCommnPeriod: commissionHistory.CommnPeriod,
				labourItemID: parameters.EPEmployeeInfo.LabourItemID);
		}

		protected virtual void PrepareTimeActivitiesPanel(bool retainFilter)
		{
			bool? showImportedActivities = ImportTimeActivitiesFilter.Current.ShowImportedActivities;

			TimeActivities.Cache.Clear();
			ImportTimeActivitiesFilter.Cache.Clear();

			if (retainFilter)
			{
				ImportTimeActivitiesFilter.Current.ShowImportedActivities = showImportedActivities;
			}
			else
			{
				TimeActivities.View.RequestFiltersReset();
			}

			var timeActivities = TimeActivities.Select().ToList();

			HashSet<int> uniqueEmployeeIDs = new HashSet<int>();

			foreach (PXResult<PMTimeActivityExt, PREmployee, GL.Branch, PREarningDetail, PRBatch, PRPayment> record in timeActivities)
			{
				PMTimeActivityExt timeActivity = record;
				uniqueEmployeeIDs.Add(timeActivity.EmployeeID.GetValueOrDefault());
			}

			int[] uniqueEmployeeIDsArray = uniqueEmployeeIDs.ToArray();
			Dictionary<int, PRBatchEmployee> existingBatchesByEmployee = GetPayrollBatchesForCurrentPeriod(uniqueEmployeeIDsArray);
			Dictionary<int, PRPayment> existingPaychecksByEmployee = GetPaymentsForCurrentPeriod(uniqueEmployeeIDsArray);
			Dictionary<int, EmploymentPeriods> employeeEmploymentDates = new Dictionary<int, EmploymentPeriods>();

			foreach (PXResult<PMTimeActivityExt, PREmployee, GL.Branch, PREarningDetail, PRBatch, PRPayment> record in timeActivities)
			{
				bool allowTimeActivitySelection = AllowTimeActivitySelection(record, existingBatchesByEmployee, existingPaychecksByEmployee, employeeEmploymentDates, out string errorMessage);

				PMTimeActivityExt timeActivity = record;
				timeActivity.Selected = allowTimeActivitySelection;
				timeActivity.ErrorMessage = errorMessage;

				TimeActivities.Cache.Update(timeActivity);
			}
		}

		protected virtual bool AllowTimeActivitySelection(
			PXResult<PMTimeActivityExt, PREmployee, GL.Branch, PREarningDetail, PRBatch, PRPayment> record,
			Dictionary<int, PRBatchEmployee> existingBatchesByEmployee,
			Dictionary<int, PRPayment> existingPaychecksByEmployee,
			Dictionary<int, EmploymentPeriods> employeeEmploymentDates,
			out string errorMessage)
		{
			PMTimeActivityExt timeActivity = record;
			PREmployee employee = record;
			PREarningDetail earningDetail = record;
			PRPayment payment = record;
			PRBatch payrollBatch = record;

			int employeeID = employee.BAccountID.Value;

			DateTime batchStartDate = Document.Current.StartDate.Value;
			DateTime batchEndDate = Document.Current.EndDate.Value;

			if (existingBatchesByEmployee.TryGetValue(employeeID, out PRBatchEmployee existingPRBatch))
			{
				//ToDo: AC-338207 the error message does not match the triggering condition
				errorMessage = Messages.EmployeeAlreadyAddedToAnotherBatch;
				return false;
			}

			if (existingPaychecksByEmployee.TryGetValue(employeeID, out PRPayment existingPRPayment))
			{
				//ToDo: AC-338207 the error message does not match the triggering condition
				errorMessage = GetExistingPRPaymentErrorMessage(existingPRPayment);
				return false;
			}

			if (!employeeEmploymentDates.TryGetValue(employeeID, out EmploymentPeriods employmentPeriods))
			{
				employmentPeriods = GetEmploymentPeriods(employee.BAccountID, batchStartDate, batchEndDate);
				employeeEmploymentDates[employeeID] = employmentPeriods;
			}

			if (!employmentPeriods.IsEmployedOnDate(timeActivity.ActivityDate.Value))
			{
				errorMessage = Messages.EmployeeWasNotEmployed;
				return false;
			}

			if (!ImportTimeActivitiesHelper.CheckTimeActivityForImport(timeActivity, out errorMessage))
			{
				return false;
			}

			if (earningDetail?.BatchNbr == Document.Current.BatchNbr && Document.Current.BatchNbr != null ||
				EarningDetails.Cache.Cached.Cast<PREarningDetail>().FirstOrDefault(x => 
					x.SourceType == EarningDetailSourceType.TimeActivity && 
					x.SourceNoteID == timeActivity.NoteID &&
					EarningDetails.Cache.GetStatus(x) != PXEntryStatus.Deleted) != null)
			{
				errorMessage = Messages.TimeActivityAlreadyAddedToThisBatch;
				return false;
			}
			else if (!string.IsNullOrWhiteSpace(payment?.PaymentDocAndRef))
			{
				errorMessage = string.Format(Messages.TimeActivityAlreadyAddedToPaycheck, payment.PaymentDocAndRef);
				return false;
			}
			else if (!string.IsNullOrWhiteSpace(payrollBatch?.BatchNbr))
			{
				errorMessage = string.Format(Messages.TimeActivityAlreadyAddedToBatch, payrollBatch.BatchNbr);
				return false;
			}

				return true;
			}

		protected virtual void AddTimeActivities()
		{
			foreach (PMTimeActivityExt timeActivity in TimeActivities.Select().FirstTableItems.Where(item => item.Selected == true))
			{
				CreatePayrollBatchEmployee(timeActivity.EmployeeID);
				AddTimeActivity(timeActivity, timeActivity.ActivityDate.Value, true);
			}
		}

		PREarningDetail FillEarningDetails(
			DateTime? date,
			string earningDetailSourceType,
			string earningTypeID,
			decimal? hours,
			decimal? commissionAmount = null,
			int? costCodeID = null,
			bool? certifiedJob = null,
			int? labourItemID = null,
			int? projectID = null,
			int? projectTaskID = null,
			string unionID = null,
			Guid? sourceNoteID = null,
			string sourceCommnPeriod = null)
		{
			PREarningDetail earningDetails = new PREarningDetail();

			earningDetails.Date = date;
			earningDetails.TypeCD = earningTypeID;

			if (commissionAmount == null)
				earningDetails.Hours = hours;
			else
				earningDetails.Amount = commissionAmount;

			earningDetails.CostCodeID = costCodeID;
			earningDetails.CertifiedJob = certifiedJob;
			earningDetails.LabourItemID = labourItemID;

			earningDetails.ProjectID = projectID;
			earningDetails.ProjectTaskID = projectTaskID;
			earningDetails.UnionID = unionID;

			earningDetails.SourceType = earningDetailSourceType;
			earningDetails.SourceNoteID = sourceNoteID;
			earningDetails.SourceCommnPeriod = sourceCommnPeriod;

			return TransactionDetails.Insert(earningDetails);
		}

		private class EarningDetailUpdateParameters
		{
			public EarningDetailUpdateParameters(EPEmployee employeeInfo, string calendarID, decimal hoursPerYear, DateTime batchStartDate, DateTime batchEndDate, EmploymentPeriods employmentPeriods, string regularHoursEarningType, string holidaysEarningType, string commissionEarningType, DateTime transactionDate, short numberOfPayPeriods)
			{
				CurrentEmployeeID = employeeInfo.BAccountID;
				EPEmployeeInfo = employeeInfo;
				CalendarID = calendarID;
				WorkingHoursPerYear = hoursPerYear;
				BatchStartDate = batchStartDate;
				BatchEndDate = batchEndDate;
				EmploymentPeriods = employmentPeriods;
				RegularHoursEarningType = regularHoursEarningType;
				HolidaysEarningType = holidaysEarningType;
				CommissionEarningType = commissionEarningType;
				TransactionDate = transactionDate;
				NumberOfPayPeriods = numberOfPayPeriods;
			}

			public int? CurrentEmployeeID { get; }
			public EPEmployee EPEmployeeInfo { get; }
			public string CalendarID { get; }
			public decimal WorkingHoursPerYear { get; }
			public DateTime BatchStartDate { get; }
			public DateTime BatchEndDate { get; }
			public EmploymentPeriods EmploymentPeriods;
			public string RegularHoursEarningType { get; }
			public string HolidaysEarningType { get; }
			public string CommissionEarningType { get; }
			public DateTime TransactionDate { get; }
			public short NumberOfPayPeriods { get; }
		}

		public class AddSelectedEmployeesOperation : IPXCustomInfo
		{
			private bool _Handled = false;
			private bool _RetainClassAndTypeFilters;
			private AddEmployeeFilter _AddEmployeeFilter;

			public AddSelectedEmployeesOperation(bool retainClassAndTypeFilters, AddEmployeeFilter addEmployeeFilter)
			{
				_RetainClassAndTypeFilters = retainClassAndTypeFilters;
				_AddEmployeeFilter = addEmployeeFilter;
			}

			public void Complete(PXLongRunStatus status, PXGraph graph)
			{
				if (graph is PRPayBatchEntry payBatchGraph)
				{
					graph.RowSelected.AddHandler<PRBatch>((cache, e) =>
					{
						if (!_Handled)
						{
							_Handled = true;
							((PRPayBatchEntry)cache.Graph).PrepareEmployeesPanel(_RetainClassAndTypeFilters, false, _AddEmployeeFilter);
						}
					});
				}
			}
		}

		#region Avoid breaking changes in 2023R1
		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2023R1)]
		public void UpdatePayrollBatch(string batchNumber, int? employeeID)
		{
			UpdatePayrollBatch(batchNumber, employeeID, true);
		}

		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2023R1)]
		private List<PRBatchEmployee> GetExistingPayrollBatches(int?[] employeeIDsInPayGroup)
		{
			return GetPayrollBatchesForCurrentPeriod(employeeIDsInPayGroup.Select(item => item.GetValueOrDefault()).ToArray()).Values.ToList();
		}

		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2023R1)]
		private List<PRPayment> GetExistingPayments(int?[] employeeIDs)
		{
			return GetPaymentsForCurrentPeriod(employeeIDs.Select(item => item.GetValueOrDefault()).ToArray()).Values.ToList();
		}

		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		protected virtual void _(Events.FieldUpdated<PMTimeActivity.selected> e)
		{
		}

		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		protected virtual bool AllowTimeActivitySelection(
			PXResult<PMTimeActivityExt, PREmployee, GL.Branch, PREarningDetail, PRBatch, PRPayment> record,
			Dictionary<int, EmploymentPeriods> employeeEmploymentDates,
			Dictionary<int, string> employeePaychecksAndBatches,
			out string errorMessage)
		{
			PMTimeActivityExt timeActivity = record;
			PREmployee employee = record;
			PREarningDetail earningDetail = record;
			PRPayment payment = record;
			PRBatch payrollBatch = record;

			int employeeID = employee.BAccountID.Value;

			DateTime batchStartDate = Document.Current.StartDate.Value;
			DateTime batchEndDate = Document.Current.EndDate.Value;

			if (!TrySelectPayrollBatchEmployee(employeeID, out errorMessage))
			{
				return false;
			}

			if (!employeeEmploymentDates.TryGetValue(employeeID, out EmploymentPeriods employmentPeriods))
			{
				employmentPeriods = GetEmploymentPeriods(employee.BAccountID, batchStartDate, batchEndDate);
				employeeEmploymentDates[employeeID] = employmentPeriods;
			}

			if (!employmentPeriods.IsEmployedOnDate(timeActivity.Date.Value))
			{
				errorMessage = Messages.EmployeeWasNotEmployed;
				return false;
			}

			if (!ImportTimeActivitiesHelper.CheckTimeActivityForImport(timeActivity, out errorMessage))
			{
				return false;
			}

			if (earningDetail?.BatchNbr == Document.Current.BatchNbr && Document.Current.BatchNbr != null ||
				EarningDetails.Cache.Cached.Cast<PREarningDetail>().FirstOrDefault(x =>
					x.SourceType == EarningDetailSourceType.TimeActivity &&
					x.SourceNoteID == timeActivity.NoteID &&
					EarningDetails.Cache.GetStatus(x) != PXEntryStatus.Deleted) != null)
			{
				errorMessage = Messages.TimeActivityAlreadyAddedToThisBatch;
				return false;
			}
			else if (!string.IsNullOrWhiteSpace(payment?.PaymentDocAndRef))
			{
				errorMessage = string.Format(Messages.TimeActivityAlreadyAddedToPaycheck, payment.PaymentDocAndRef);
				return false;
			}
			else if (!string.IsNullOrWhiteSpace(payrollBatch?.BatchNbr))
			{
				errorMessage = string.Format(Messages.TimeActivityAlreadyAddedToBatch, payrollBatch.BatchNbr);
				return false;
			}

			if (Document.Current.PayrollType != PayrollType.Regular)
			{
				return true;
			}

			if (employeePaychecksAndBatches.TryGetValue(employeeID, out errorMessage))
			{
				return errorMessage == null;
			}

			bool allowTimeActivitySelection = true;
			PRBatchEmployee existingPRBatch = GetPayrollBatchesForCurrentPeriod(new[] { employeeID }).Values.FirstOrDefault();
			if (existingPRBatch != null)
			{
				errorMessage = Messages.EmployeeAlreadyAddedToAnotherBatch;
				allowTimeActivitySelection = false;
			}

			PRPayment existingPRPayment = GetPaymentsForCurrentPeriod(new[] { employeeID }).Values.FirstOrDefault();
			if (existingPRPayment != null)
			{
				errorMessage = GetExistingPRPaymentErrorMessage(existingPRPayment);
				allowTimeActivitySelection = false;
			}

			employeePaychecksAndBatches[employeeID] = errorMessage;
			return allowTimeActivitySelection;
		}
		#endregion
	}

	[Serializable]
	[PXHidden]
	[Obsolete(Common.Messages.MethodIsObsoleteRemoveInLaterAcumaticaVersions)]
	public sealed class PRBatchEmployeeExt : PRBatchEmployee
	{
		#region PaymentRefNbr
		public new class paymentRefNbr : BqlString.Field<paymentRefNbr> { }
		[PXString]
		public new string PaymentRefNbr { get; set; }
		#endregion

		#region PaymentDocAndRef
		public new abstract class paymentDocAndRef : BqlString.Field<paymentDocAndRef> { }
		[PXString]
		[PXUIField(DisplayName = "Paycheck Ref", Enabled = false)]
		public new string PaymentDocAndRef { get; set; }
		#endregion

		#region VoidPaymentDocAndRef
		public new abstract class voidPaymentDocAndRef : BqlString.Field<voidPaymentDocAndRef> { }
		[PXString]
		[PXUIField(DisplayName = "Void Paycheck Ref", Visible = false)]
		public new string VoidPaymentDocAndRef { get; set; }
		#endregion

		#region HasNegativeHoursEarnings
		[PXBool]
		[PXUnboundDefault(false)]
		public new bool? HasNegativeHoursEarnings { get; set; }
		public new abstract class hasNegativeHoursEarnings : BqlBool.Field<hasNegativeHoursEarnings> { }
		#endregion
	}

	[Serializable]
	[PXHidden]
	public class AddEmployeeFilter : PXBqlTable, IBqlTable
	{
		#region EmployeeClassID
		public abstract class employeeClassID : BqlString.Field<employeeClassID> { }
		[PXString(10, IsUnicode = true)]
		[PXUIField(DisplayName = "Employee Class")]
		[PXSelector(
			typeof(SearchFor<PREmployeeClass.employeeClassID>.Where<MatchPRCountry<PREmployeeClass.countryID>>),
			DescriptionField = typeof(PREmployeeClass.descr))]
		public virtual string EmployeeClassID { get; set; }
		#endregion
		#region EmployeeType
		public abstract class employeeType : BqlString.Field<employeeType> { }
		[PXString(3, IsFixed = true)]
		[PXUIField(DisplayName = "Employee Type")]
		[EmployeeType.List]
		public virtual string EmployeeType { get; set; }
		#endregion
		#region UseQuickPay
		public abstract class useQuickPay : BqlBool.Field<useQuickPay> { }
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Pre-Populate with Employee Defaults (Quick Pay)")]
		public bool? UseQuickPay { get; set; }
		#endregion
		#region UseTimeSheets
		public abstract class useTimeSheets : BqlBool.Field<useTimeSheets> { }
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Time Activities (will override defaults as applicable)")]
		public bool? UseTimeSheets { get; set; }
		#endregion
		#region UseSalesComm
		public abstract class useSalesComm : BqlBool.Field<useSalesComm> { }
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Sales Commissions")]
		public bool? UseSalesComm { get; set; }
		#endregion
		#region SelectedEmployeesExist
		public abstract class selectedEmployeesExist : BqlBool.Field<selectedEmployeesExist> { }
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(Visible = false)]
		public virtual bool? SelectedEmployeesExist { get; set; }
		#endregion
	}

	[Serializable]
	[PXHidden]
	public class PRBatchTotalsFilter : PXBqlTable, IBqlTable
	{
		#region HideTotals
		public abstract class hideTotals : PX.Data.BQL.BqlDecimal.Field<hideTotals> { }
		[PXBool]
		public virtual bool? HideTotals { get; set; }
		#endregion
		#region TotalEarnings
		public abstract class totalEarnings : PX.Data.BQL.BqlDecimal.Field<totalEarnings> { }
		[PXDecimal]
		[PXUIField(DisplayName = "Total Earnings", Visibility = PXUIVisibility.Visible, Enabled = false)]
		public virtual decimal? TotalEarnings { get; set; }
		#endregion
		#region TotalHourQty
		public abstract class totalHourQty : BqlInt.Field<totalHourQty> { }
		[PXDecimal]
		[PXUIField(DisplayName = "Total Hour Qty", Visibility = PXUIVisibility.Visible, Enabled = false)]
		public virtual decimal? TotalHourQty { set; get; }
		#endregion
	}

	[Serializable]
	[PXHidden]
	public class NonSelectableEmployee : PXBqlTable, IBqlTable
	{
		#region EmployeeID
		public abstract class employeeID : BqlInt.Field<employeeID> { }
		[PXInt(IsKey = true)]
		public int? EmployeeID { get; set; }
		#endregion
		#region ErrorMessage
		public abstract class errorMessage : BqlString.Field<errorMessage> { }
		[PXString(IsUnicode = true)]
		public virtual string ErrorMessage { get; set; }
		#endregion
	}
}
