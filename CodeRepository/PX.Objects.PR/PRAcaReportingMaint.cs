using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.EP;
using PX.Objects.GL;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PX.Objects.PR
{
	public class PRAcaReportingMaint : PXGraph<PRAcaReportingMaint>
	{
		public PRAcaReportingMaint()
		{
			SelectedEmployeeRows = new PXView(this, false, FilteredEmployeeInformation.View.BqlSelect);
			SelectedEmployeeRows.WhereAnd(typeof(Where<PRAcaEmployeeMonthlyInformation.selected.IsEqual<True>>));

			CompanyMonthlyInformationPerMonth = new PXView(this, false, CompanyMonthlyInformation.View.BqlSelect);
			CompanyMonthlyInformationPerMonth.WhereAnd(typeof(Where<PRAcaCompanyMonthlyInformation.month.IsEqual<P.AsInt>>));

			SelectedCompanyRows = new PXView(this, false, CompanyMonthlyInformation.View.BqlSelect);
			SelectedCompanyRows.WhereAnd(typeof(Where<PRAcaCompanyMonthlyInformation.selected.IsEqual<True>>));
		}

		#region Views
		public SelectFrom<PRAcaCompanyYearlyInformation>.View CompanyYearlyInformation;

		public PXFilter<MonthFilter> EmployeeMonthFilter;

		public SelectFrom<PRAcaEmployeeMonthlyInformation>
			.InnerJoin<PREmployee>.On<PREmployee.bAccountID.IsEqual<PRAcaEmployeeMonthlyInformation.employeeID>>
			.InnerJoin<Branch>.On<Branch.bAccountID.IsEqual<PREmployee.parentBAccountID>>
			.Where<MatchWithPayGroup<PREmployee.payGroupID>
				.And<Branch.branchID.Is<Inside<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>>>
				.And<PRAcaEmployeeMonthlyInformation.orgBAccountID.IsEqual<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>>
				.And<PRAcaEmployeeMonthlyInformation.year.IsEqual<PRAcaCompanyYearlyInformation.year.FromCurrent>>
				.And<MonthFilter.month.FromCurrent.IsNull
					.Or<PRAcaEmployeeMonthlyInformation.month.IsEqual<MonthFilter.month.FromCurrent>>>>
			.OrderBy<PRAcaEmployeeMonthlyInformation.month.Asc, PREmployee.acctCD.Asc>.View FilteredEmployeeInformation;

		public SelectFrom<PRAcaCompanyMonthlyInformation>
			.Where<PRAcaCompanyMonthlyInformation.orgBAccountID.IsEqual<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>
				.And<PRAcaCompanyMonthlyInformation.year.IsEqual<PRAcaCompanyYearlyInformation.year.FromCurrent>>>
			.OrderBy<PRAcaCompanyMonthlyInformation.month.Asc>.View CompanyMonthlyInformation;

		public SelectFrom<PRAcaAggregateGroupMember>
			.Where<PRAcaAggregateGroupMember.orgBAccountID.IsEqual<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>
				.And<PRAcaAggregateGroupMember.year.IsEqual<PRAcaCompanyYearlyInformation.year.FromCurrent>>>.View AggregateGroupInformation;

		public SelectFrom<PREmployee>
			.LeftJoin<PRPayment>.On<PRPayment.employeeID.IsEqual<PREmployee.bAccountID>
				.And<PRPayment.released.IsEqual<True>>
				.And<PRPayment.branchID.Is<Inside<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>>>>
			.LeftJoin<PREarningDetail>.On<PREarningDetail.paymentDocType.IsEqual<PRPayment.docType>
				.And<PREarningDetail.paymentRefNbr.IsEqual<PRPayment.refNbr>>
				.And<PREarningDetail.date.IsBetween<P.AsDateTime.UTC, P.AsDateTime.UTC>>>
			.InnerJoin<Branch>.On<Branch.bAccountID.IsEqual<PREmployee.parentBAccountID>>
			.Where<Branch.branchID.Is<Inside<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>>
				.And<PREarningDetail.recordID.IsNotNull>
				.And<PREmployee.bAccountID.IsIn<P.AsInt>>>
			.AggregateTo<GroupBy<PREmployee.bAccountID>,
				GroupBy<DatePart<PREarningDetail.date>.Year>,
				GroupBy<DatePart<PREarningDetail.date>.Month>,
					Sum<PREarningDetail.hours>>.View EmployeeHoursByMonth;

		public SelectFrom<EPEmployeePosition>
			.Where<EPEmployeePosition.employeeID.IsEqual<P.AsInt>
				.And<Brackets<EPEmployeePosition.endDate.IsGreaterEqual<P.AsDateTime.UTC>>
					.Or<EPEmployeePosition.endDate.IsNull>>
				.And<EPEmployeePosition.startDate.IsLessEqual<P.AsDateTime.UTC>>>.View EmployeeActivePositions;

		public SelectFrom<PREmployeeDeduct>
			.InnerJoin<PRDeductCode>.On<PRDeductCode.codeID.IsEqual<PREmployeeDeduct.codeID>>
			.LeftJoin<PRAcaDeductCoverageInfo>.On<PRAcaDeductCoverageInfo.deductCodeID.IsEqual<PRDeductCode.codeID>>
			.Where<PREmployeeDeduct.bAccountID.IsEqual<P.AsInt>
				.And<PREmployeeDeduct.startDate.IsLessEqual<P.AsDateTime.UTC>>
				.And<Brackets<PREmployeeDeduct.endDate.IsGreaterEqual<P.AsDateTime.UTC>
					.Or<PREmployeeDeduct.endDate.IsNull>>>
				.And<PREmployeeDeduct.isActive.IsEqual<True>>
				.And<PRDeductCode.isActive.IsEqual<True>>
				.And<PRAcaDeductCode.acaApplicable.IsEqual<True>>>.View EmployeeAcaDeductions;

		public SelectFrom<PREarningDetail>
			.InnerJoin<PRPayment>.On<PRPayment.docType.IsEqual<PREarningDetail.paymentDocType>
				.And<PRPayment.refNbr.IsEqual<PREarningDetail.paymentRefNbr>>>
			.Where<PRPayment.employeeID.IsEqual<P.AsInt>
				.And<PREarningDetail.date.IsGreaterEqual<P.AsDateTime.UTC>>
				.And<PREarningDetail.date.IsLessEqual<P.AsDateTime.UTC>>
				.And<Where<PRPayment.branchID, Inside<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>>>
				.And<PRPayment.released.IsEqual<True>>
				.And<PREarningDetail.isFringeRateEarning.IsEqual<False>>>.View EmployeeMonthlyEarnings;

		public SelectFrom<PREarningDetail>
			.InnerJoin<PRPayment>.On<PRPayment.docType.IsEqual<PREarningDetail.paymentDocType>
				.And<PRPayment.refNbr.IsEqual<PREarningDetail.paymentRefNbr>>>
			.Where<PREarningDetail.employeeID.IsEqual<P.AsInt>
				.And<PREarningDetail.date.IsGreaterEqual<P.AsDateTime.UTC>>
				.And<PREarningDetail.date.IsLessEqual<P.AsDateTime.UTC>>
				.And<Where<PRPayment.branchID, Inside<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>>>
				.And<PRPayment.released.IsEqual<True>>
				.And<PREarningDetail.isFringeRateEarning.IsEqual<False>>>
			.AggregateTo<GroupBy<PREarningDetail.employeeID>, Sum<PREarningDetail.hours>>.View EmployeeMonthlyHours;

		public SelectFrom<PREarningDetail>
			.InnerJoin<PRPayment>.On<PRPayment.docType.IsEqual<PREarningDetail.paymentDocType>
				.And<PRPayment.refNbr.IsEqual<PREarningDetail.paymentRefNbr>>>
			.Where<PREarningDetail.date.IsGreaterEqual<P.AsDateTime.UTC>
				.And<PREarningDetail.date.IsLessEqual<P.AsDateTime.UTC>>
				.And<Where<PRPayment.branchID, Inside<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>>>
				.And<PRPayment.released.IsEqual<True>>
				.And<PREarningDetail.isFringeRateEarning.IsEqual<False>>>
			.AggregateTo<GroupBy<PREarningDetail.employeeID>, Sum<PREarningDetail.hours>>.View AllEmployeeMonthlyHours;

		public PXFilter<PRAcaUpdateEmployeeFilter> EmployeeUpdate;
		public PXFilter<PRAcaUpdateCompanyMonthFilter> CompanyUpdate;
		public PXFilter<ExecutionStateData> ExecutionState;

		private PXView SelectedEmployeeRows;
		private PXView CompanyMonthlyInformationPerMonth;
		private PXView SelectedCompanyRows;

		public SelectFrom<PRAcaCompanyYearlyInformation>
			.Where<PRAcaCompanyYearlyInformation.orgBAccountID.IsEqual<P.AsInt>
				.And<PRAcaCompanyYearlyInformation.year.IsEqual<P.AsString>>>.View CompanyYearlyInformationQuery;

		public SelectFrom<PRAcaAggregateGroupMember>
			.Where<PRAcaAggregateGroupMember.orgBAccountID.IsEqual<P.AsInt>
				.And<PRAcaAggregateGroupMember.year.IsEqual<P.AsString>>>.View AggregateGroupInformationQuery;
		#endregion Views

		#region View delegates
		private bool _processingEmployeeMonthlyInfo = false;
		protected IEnumerable filteredEmployeeInformation()
		{
			if (PXSelectorAttribute.Select<PRAcaCompanyYearlyInformation.year>(CompanyYearlyInformation.Cache, CompanyYearlyInformation.Current) == null)
				return null;

			if (!string.IsNullOrEmpty(CompanyYearlyInformation.Current?.Year) && !FilteredEmployeeInformation.Cache.Inserted.Any_())
			{
				if (_processingEmployeeMonthlyInfo)
				{
					return null;
				}
				try
				{
					_processingEmployeeMonthlyInfo = true;

					if (!(ExecutionState.Current.MissingEmployeesCheckCompleted ?? false))
					{
						RefreshEmployeeMonthlyInformation();
					}
				}
				finally
				{
					_processingEmployeeMonthlyInfo = false;
				}
			}

			return null;
		}

		protected IEnumerable companyMonthlyInformation()
		{
			if (!string.IsNullOrEmpty(CompanyYearlyInformation.Current?.Year) && !CompanyMonthlyInformation.Cache.Inserted.Any_())
			{
				if (!(ExecutionState.Current.CalculateCompanyDataCompleted ?? false))
				{
					RefreshCompanyMonthlyInformation();
				}
			}

			return null;
		}
		#endregion View delegates

		#region Actions
		public PXSave<PRAcaCompanyYearlyInformation> Save;
		public PXCancel<PRAcaCompanyYearlyInformation> Cancel;
		public PXInsert<PRAcaCompanyYearlyInformation> Insert;
		public PXFirst<PRAcaCompanyYearlyInformation> First;
		public PXPrevious<PRAcaCompanyYearlyInformation> Prev;
		public PXNext<PRAcaCompanyYearlyInformation> Next;
		public PXLast<PRAcaCompanyYearlyInformation> Last;

		public PXAction<PRAcaCompanyYearlyInformation> UpdateSelectedEmployees;
		[PXButton]
		[PXUIField(DisplayName = "Update")]
		protected virtual void updateSelectedEmployees()
		{
			IEnumerable recordsToUpdate = SelectedEmployeeRows.SelectMulti();
			if (recordsToUpdate.Any_())
			{
				UpdateEmployees(recordsToUpdate);
			}
		}

		public PXAction<PRAcaCompanyYearlyInformation> UpdateAllEmployees;
		[PXButton]
		[PXUIField(DisplayName = "Update All")]
		protected virtual void updateAllEmployees()
		{
			UpdateEmployees(FilteredEmployeeInformation.Select());
		}

		private void UpdateEmployees(IEnumerable recordsToUpdate)
		{
			if (EmployeeUpdate.View.Answer == WebDialogResult.None)
			{
				EmployeeUpdate.Cache.Clear();
				EmployeeUpdate.Cache.Insert();
			}

			if (EmployeeUpdate.AskExt() == WebDialogResult.Yes)
			{
				HashSet<int> updatedMonths = new HashSet<int>();

				foreach (PRAcaEmployeeMonthlyInformation record in recordsToUpdate.Cast<PXResult<PRAcaEmployeeMonthlyInformation>>())
				{
					if (EmployeeUpdate.Current.UpdateAcaFTStatus == true)
					{
						record.FTStatus = EmployeeUpdate.Current.AcaFTStatus;
					}

					if (EmployeeUpdate.Current.UpdateOfferOfCoverage == true)
					{
						record.OfferOfCoverage = EmployeeUpdate.Current.OfferOfCoverage;
					}

					if (EmployeeUpdate.Current.UpdateSection4980H == true)
					{
						record.Section4980H = EmployeeUpdate.Current.Section4980H;
					}

					if (EmployeeUpdate.Current.UpdateMinimumIndividualContribution == true)
					{
						record.MinimumIndividualContribution = EmployeeUpdate.Current.MinimumIndividualContribution;
					}

					CalculateEmployeeRow(record, null, EmployeeUpdate.Current);
					updatedMonths.Add(record.Month.Value);
					FilteredEmployeeInformation.Update(record);
				}

				// Update company records that correspond to the months for which at least one employee record was updated
				foreach (PRAcaCompanyMonthlyInformation companyRecord in CompanyMonthlyInformation.Select())
				{
					if (updatedMonths.Contains(companyRecord.Month.Value))
					{
						CalculateCompanyRow(companyRecord);
						CompanyMonthlyInformation.Update(companyRecord);
					}
				}
			}
		}

		public PXAction<PRAcaCompanyYearlyInformation> UpdateSelectedCompanyMonths;
		[PXButton]
		[PXUIField(DisplayName = "Update")]
		protected virtual void updateSelectedCompanyMonths()
		{
			IEnumerable<PRAcaCompanyMonthlyInformation> recordsToUpdate = SelectedCompanyRows.SelectMulti().Select(x => (PRAcaCompanyMonthlyInformation)x);
			if (recordsToUpdate.Any())
			{
				UpdateCompanyMonths(recordsToUpdate);
			}
		}

		public PXAction<PRAcaCompanyYearlyInformation> UpdateAllCompanyMonths;
		[PXButton]
		[PXUIField(DisplayName = "Update All")]
		protected virtual void updateAllCompanyMonths()
		{
			UpdateCompanyMonths(CompanyMonthlyInformation.Select().Select(x => (PRAcaCompanyMonthlyInformation)x));
		}

		private void UpdateCompanyMonths(IEnumerable<PRAcaCompanyMonthlyInformation> recordsToUpdate)
		{
			if (CompanyUpdate.View.Answer == WebDialogResult.None)
			{
				CompanyUpdate.Cache.Clear();
				CompanyUpdate.Cache.Insert();
			}

			if (CompanyUpdate.AskExt() == WebDialogResult.Yes)
			{
				foreach (PRAcaCompanyMonthlyInformation record in recordsToUpdate)
				{
					if (CompanyUpdate.Current.UpdateCertificationOfEligibility == true)
					{
						record.CertificationOfEligibility = CompanyUpdate.Current.CertificationOfEligibility;
					}

					if (CompanyUpdate.Current.UpdateSelfInsured == true)
					{
						record.SelfInsured = CompanyUpdate.Current.SelfInsured;
					}

					CalculateCompanyRow(record);
					CompanyMonthlyInformation.Update(record);
				}
			}
		}
		#endregion Actions

		#region Events
		protected virtual void _(Events.RowUpdated<PRAcaEmployeeMonthlyInformation> e)
		{
			if (e.OldRow == null || e.Row == null)
			{
				return;
			}

			if (e.ExternalCall)
			{
				// If only the selected checkbox is modified, don't dirty the cache
				bool onlySelectedModified = true;
				foreach (string field in e.Cache.Fields.Except(e.Cache.GetField(typeof(PRAcaEmployeeMonthlyInformation.selected)))
					.Except(e.Cache.GetField(typeof(PRAcaEmployeeMonthlyInformation.lastModifiedByID))))
				{
					object newValue = e.Cache.GetValue(e.Row, field);
					object oldValue = e.Cache.GetValue(e.OldRow, field);
					if ((newValue == null) != (oldValue == null) ||
						newValue != null && !newValue.Equals(oldValue))
					{
						onlySelectedModified = false;
						break;
					}
				}

				if (onlySelectedModified)
				{
					e.Cache.IsDirty = false;
					return;
				}
			}

			// Code 1G (self-insured coverage was offered to the employee who is not full time at any point in the year)
			// can't be used if employee us Full Time
			if (e.Row.FTStatus == AcaFTStatus.FullTime && e.Row.OfferOfCoverage == AcaOfferOfCoverage.Code1G)
			{
				e.Cache.SetValue<PRAcaEmployeeMonthlyInformation.offerOfCoverage>(e.Row, AcaOfferOfCoverage.Code1H);
			}

			if (e.ExternalCall)
			{
				PRAcaCompanyMonthlyInformation companyRow = CompanyMonthlyInformationPerMonth.SelectSingle(e.Row.Month) as PRAcaCompanyMonthlyInformation;
				if (companyRow != null)
				{
					CalculateCompanyRow(companyRow);
					Caches[typeof(PRAcaCompanyMonthlyInformation)].Update(companyRow);
				}
			}
		}

		protected virtual void _(Events.RowUpdated<PRAcaCompanyMonthlyInformation> e)
		{
			if (e.OldRow == null || e.Row == null)
			{
				return;
			}

			// If only the selected checkbox is modified, don't dirty the cache
			foreach (string field in e.Cache.Fields.Except(e.Cache.GetField(typeof(PRAcaCompanyMonthlyInformation.selected)))
				.Except(e.Cache.GetField(typeof(PRAcaEmployeeMonthlyInformation.lastModifiedByID))))
			{
				object newValue = e.Cache.GetValue(e.Row, field);
				object oldValue = e.Cache.GetValue(e.OldRow, field);
				if ((newValue == null) != (oldValue == null) ||
					newValue != null && !newValue.Equals(oldValue))
				{
					return;
				}
			}

			e.Cache.IsDirty = false;
		}

		protected virtual void _(Events.RowSelected<PRAcaCompanyYearlyInformation> e)
		{
			PRAcaCompanyYearlyInformation row = e.Row as PRAcaCompanyYearlyInformation;
			if (row == null)
			{
				return;
			}

			if (row.OrgBAccountID != null)
			{
				if (string.IsNullOrEmpty(row.Ein))
				{
					e.Cache.RaiseExceptionHandling<PRAcaCompanyYearlyInformation.ein>(
						row,
						null,
						new PXSetPropertyException(Messages.AcaEinMissing, PXErrorLevel.Warning));
				}
				else if (Regex.IsMatch(row.Ein, @"^\d{2}[ -]\d{7}$"))
				{
					// EIN is already formatted, remove input mask
					PXStringAttribute.SetInputMask<PRAcaCompanyYearlyInformation.ein>(e.Cache, "");
				}
			}
		}

		protected virtual void _(Events.RowInserting<PRAcaCompanyYearlyInformation> e)
		{
			PRAcaCompanyYearlyInformation row = e.Row as PRAcaCompanyYearlyInformation;
			if (row == null)
			{
				return;
			}

			if (row.OrgBAccountID != null && !string.IsNullOrEmpty(row.Year))
			{
				string previousYear = (int.Parse(row.Year) - 1).ToString();
				PRAcaCompanyYearlyInformation previousYearRecord = CompanyYearlyInformationQuery.SelectSingle(row.OrgBAccountID, previousYear);
				if (previousYearRecord != null)
				{
					row.IsPartOfAggregateGroup = previousYearRecord.IsPartOfAggregateGroup;
					row.IsAuthoritativeTransmittal = previousYearRecord.IsAuthoritativeTransmittal;

					foreach (PRAcaAggregateGroupMember previousYearMember in AggregateGroupInformationQuery.Select(row.OrgBAccountID, previousYear))
					{
						AggregateGroupInformation.Insert(new PRAcaAggregateGroupMember()
						{
							OrgBAccountID = row.OrgBAccountID,
							Year = row.Year,
							MemberCompanyName = previousYearMember.MemberCompanyName,
							MemberEin = previousYearMember.MemberEin
						});
					}
				}
			}
		}

		protected virtual void _(Events.FieldSelecting<PRAcaEmployeeMonthlyInformation.hoursWorked> e)
		{
			PXDBDecimalAttribute.SetPrecision(e.Cache, e.Cache.GetField(typeof(PRAcaEmployeeMonthlyInformation.hoursWorked)), 0);
		}

		protected virtual void _(Events.FieldUpdating<PRAcaEmployeeMonthlyInformation.hoursWorked> e)
		{
			PXDBDecimalAttribute.SetPrecision(e.Cache, e.Cache.GetField(typeof(PRAcaEmployeeMonthlyInformation.hoursWorked)), null);
		}

		protected virtual void _(Events.FieldVerifying<PRAcaCompanyYearlyInformation.year> e)
		{
			PRAcaCompanyYearlyInformation row = e.Row as PRAcaCompanyYearlyInformation;
			if (row == null || string.IsNullOrEmpty(e.NewValue?.ToString()))
			{
				return;
			}

			if (!SelectFrom<PRPayGroupYear>.Where<PRPayGroupYear.year.IsEqual<P.AsString>>.View.Select(this, e.NewValue).Any_())
			{
				e.Cache.RaiseExceptionHandling<PRAcaCompanyYearlyInformation.year>(
					row,
					e.NewValue,
					new PXSetPropertyException(Messages.YearNotSetUp, e.NewValue.ToString()));
			}
		}
		#endregion Events

		#region Helpers
		private void RefreshEmployeeMonthlyInformation()
		{
			var currentRecord = CompanyYearlyInformation.Cache.Current as PRAcaCompanyYearlyInformation;

			if (currentRecord == null || currentRecord.Year == null)
			{
				return;
			}

			int year = int.Parse(CompanyYearlyInformation.Current.Year);
			DateTime currentYearFirstDay = new DateTime(year, 1, 1);
			DateTime currentYearLastDay = new DateTime(year, 12, 31);

			var payrollEmployeeIds = SelectFrom<PREmployee>.View.Select(this).FirstTableItems.Select(x => x.BAccountID).ToArray();

			var employeePositions = SelectFrom<EPEmployeePosition>.Where<EPEmployeePosition.employeeID.IsIn<P.AsInt>>.View.Select(this, payrollEmployeeIds)
									.Cast<EPEmployeePosition>()
									.GroupBy(ep => ep.EmployeeID)
									.ToDictionary(g => g.Key, g => g.ToList());

			var employeeHoursByMonth = EmployeeHoursByMonth.View.SelectMulti(currentYearFirstDay, currentYearLastDay, payrollEmployeeIds)
									.Select(x => (PXResult<PREmployee, PRPayment, PREarningDetail>)x)
									.Select(x => (((PREmployee)x).BAccountID, ((PREarningDetail)x).Date?.Year, ((PREarningDetail)x).Date?.Month, ((PREarningDetail)x).Hours))
									.GroupBy(x => (x.BAccountID, x.Year, x.Month))
									.ToDictionary(g => g.Key, g => g.Sum(x => x.Hours));

			// Get all employee positions and group them by EmployeeID
			var allEmployeeIDForYear = employeePositions
					.Where(x => x.Value.Any(ep => ep.StartDate <= currentYearLastDay && (!ep.EndDate.HasValue || ep.EndDate >= currentYearFirstDay)))
					.Select(y => y.Key).ToList();

			// Get existing ACA records for year and month
			var acaRecords = SelectFrom<PRAcaEmployeeMonthlyInformation>
				.Where<PRAcaEmployeeMonthlyInformation.orgBAccountID.IsEqual<PRAcaCompanyYearlyInformation.orgBAccountID.FromCurrent>
					.And<PRAcaEmployeeMonthlyInformation.year.IsEqual<P.AsString>>>.View
				.Select(this, CompanyYearlyInformation.Current.Year)
				.Cast<PRAcaEmployeeMonthlyInformation>()
				.ToDictionary(x => (x.EmployeeID, x.Year, x.Month));

			var employeeMonthlyInfoCache = Caches[typeof(PRAcaEmployeeMonthlyInformation)];
			var companyMonthlyInfoCache = Caches[typeof(PRAcaCompanyMonthlyInformation)];

			var insertedMonths = new HashSet<int>();
			// Process each month
			foreach (int month in Enumerable.Range(1, 12))
			{
				DateTime monthStart = new DateTime(year, month, 1);
				DateTime monthEnd = monthStart.AddMonths(1).AddDays(-1);

				var employeeHours = employeeHoursByMonth.Where(x => x.Key.Year == year && x.Key.Month == month)
									.ToDictionary(x => x.Key.BAccountID.GetValueOrDefault(), x => x.Value.GetValueOrDefault());

				// Filter employee records for the current month and check for active employee positions
				var allEmployeeIDForMonth = employeePositions
					.Where(x => x.Value.Any(ep => ep.StartDate <= monthEnd && (!ep.EndDate.HasValue || ep.EndDate >= monthStart)))
					.Select(y => y.Key).ToList();

				// Extract EmployeeIDs which dont belong to this month
				var employeeIdsToRemove = allEmployeeIDForYear.Except(allEmployeeIDForMonth);
				employeeIdsToRemove.ForEach(bAccountID =>
				{
					if (acaRecords.TryGetValue((bAccountID, year.ToString(), month), out var existingRecord))
					{
						employeeMonthlyInfoCache.SetStatus(existingRecord, PXEntryStatus.Deleted);
					}
				});

				foreach (var bAccountID in allEmployeeIDForMonth)
				{
					if (!acaRecords.ContainsKey((bAccountID, year.ToString(), month)))
					{
						var employeeMonthlyInfo = new PRAcaEmployeeMonthlyInformation
						{
							OrgBAccountID = CompanyYearlyInformation.Current.OrgBAccountID,
							EmployeeID = bAccountID,
							Year = CompanyYearlyInformation.Current.Year,
							Month = month
						};

						CalculateEmployeeRow(employeeMonthlyInfo, employeeHours);
						employeeMonthlyInfoCache.Insert(employeeMonthlyInfo);
						insertedMonths.Add(month);
					}
				}
			}

			// Calculate company data and update it if necessary
			foreach (int month in insertedMonths)
			{
				PRAcaCompanyMonthlyInformation companyRecord = CompanyMonthlyInformationPerMonth.SelectSingle(month) as PRAcaCompanyMonthlyInformation;
				if (companyRecord != null)
				{
					CalculateCompanyRow(companyRecord);
					companyMonthlyInfoCache.SetStatus(companyRecord, PXEntryStatus.Updated);
				}
			}

			ExecutionState.Current.MissingEmployeesCheckCompleted = true;
		}

		protected void RefreshCompanyMonthlyInformation()
		{
			if (PXSelectorAttribute.Select<PRAcaCompanyYearlyInformation.year>(CompanyYearlyInformation.Cache, CompanyYearlyInformation.Current) != null)
			{
				IEnumerable<int> monthsToProcess = Enumerable.Range(1, 12);
				foreach (int month in monthsToProcess)
				{
					PRAcaCompanyMonthlyInformation record = CompanyMonthlyInformationPerMonth.SelectSingle(month) as PRAcaCompanyMonthlyInformation;
					if (record == null)
					{
						record = new PRAcaCompanyMonthlyInformation()
						{
							OrgBAccountID = CompanyYearlyInformation.Current.OrgBAccountID,
							Year = CompanyYearlyInformation.Current.Year,
							Month = month
						};

						CalculateCompanyRow(record);
						CompanyMonthlyInformation.Insert(record);
					}
				}

				ExecutionState.Current.CalculateCompanyDataCompleted = true;
			}
		}

		private void CalculateEmployeeRow(PRAcaEmployeeMonthlyInformation row,
			Dictionary<int, decimal> employeeHours = null,
			PRAcaUpdateEmployeeFilter updateFilter = null)
		{
			if (row == null || string.IsNullOrEmpty(row.Year))
			{
				return;
			}

			(DateTime monthStart, DateTime monthEnd) = GetMonthStartEndDates(row.Year, row.Month.Value);
			row.HoursWorked = 0m;
			if (employeeHours == null)
			{
				PREarningDetail employeeMonthlyHours = EmployeeMonthlyHours.SelectSingle(row.EmployeeID.Value, monthStart, monthEnd);
				row.HoursWorked = employeeMonthlyHours?.Hours ?? 0m;
			}
			else if (employeeHours.TryGetValue(row.EmployeeID.Value, out decimal hours))
			{
				row.HoursWorked = hours;
			}

			string bestOfferOfCoverage = AcaOfferOfCoverage.GetDefault();
			PRAcaDeductCode bestMatchingDeduction = null;
			foreach (IGrouping<int, PXResult<PREmployeeDeduct, PRDeductCode, PRAcaDeductCoverageInfo>> deduction in EmployeeAcaDeductions
				.Select(row.EmployeeID, monthStart, monthEnd)
				.Select(x => (PXResult<PREmployeeDeduct, PRDeductCode, PRAcaDeductCoverageInfo>)x)
				.ToArray()
				.GroupBy(x => ((PRDeductCode)x).CodeID.Value))
			{
				string offerOfCoverage = GetDeductionOfferOfCoverage(deduction.Select(x => (PRAcaDeductCoverageInfo)x).ToArray(), row.HoursWorked.Value, monthStart.Year);
				if (AcaOfferOfCoverage.Compare(bestOfferOfCoverage, offerOfCoverage) < 0)
				{
					bestOfferOfCoverage = offerOfCoverage;
					bestMatchingDeduction = ((PRDeductCode)deduction.First()).GetExtension<PRAcaDeductCode>();
				}
				else if (AcaOfferOfCoverage.Compare(bestOfferOfCoverage, offerOfCoverage) == 0)
				{
					PRAcaDeductCode currentDeduction = ((PRDeductCode)deduction.First()).GetExtension<PRAcaDeductCode>();
					if (bestMatchingDeduction == null || currentDeduction.MinimumIndividualContribution < bestMatchingDeduction.MinimumIndividualContribution)
					{
						bestOfferOfCoverage = offerOfCoverage;
						bestMatchingDeduction = ((PRDeductCode)deduction.First()).GetExtension<PRAcaDeductCode>();
					}
				}
			}

			if (updateFilter == null || updateFilter.UpdateAcaFTStatus != true)
			{
				row.FTStatus = GetFTStatus(row.HoursWorked.Value, monthStart.Year, row.Month.Value);
			}

			if (updateFilter == null || updateFilter.UpdateOfferOfCoverage != true)
			{
				row.OfferOfCoverage = bestOfferOfCoverage;
			}

			if (updateFilter == null || updateFilter.UpdateMinimumIndividualContribution != true)
			{
				row.MinimumIndividualContribution = bestMatchingDeduction?.MinimumIndividualContribution;
			}
		}

		private void CalculateCompanyRow(PRAcaCompanyMonthlyInformation row)
		{
			decimal partTimeHours = 0m;
			int mecEmployees = 0;
			int fullTimeRecords = 0;
			int ptesWithAcaDeduction = 0;
			(DateTime monthStart, DateTime monthEnd) = GetMonthStartEndDates(row.Year, row.Month.Value);

			MonthFilter oldFilter = EmployeeMonthFilter.Current;
			EmployeeMonthFilter.Current = new MonthFilter() { Month = row.Month };

			var empMonthlyInfo = FilteredEmployeeInformation.Select().Cast<PRAcaEmployeeMonthlyInformation>().ToArray();

			row.NumberOfEmployees = empMonthlyInfo.Select(x => x.EmployeeID).Distinct().Count();

			foreach (PRAcaEmployeeMonthlyInformation employeeRecord in empMonthlyInfo)
			{
				decimal employeeHours = employeeRecord.HoursWorked ?? 0m;
				if (employeeRecord.FTStatus == AcaFTStatus.FullTime)
				{
					fullTimeRecords++;
					if (AcaOfferOfCoverage.MeetsMinimumCoverageRequirement(employeeRecord.OfferOfCoverage))
					{
						mecEmployees++;
					}
				}
				else
				{
					partTimeHours += Math.Min(AcaFTStatus.PartTimeMaxHoursImputed, employeeHours);
					if (EmployeeAcaDeductions.SelectSingle(employeeRecord.EmployeeID, monthStart, monthEnd) != null)
					{
						ptesWithAcaDeduction++;
					}
				}
			}

			row.NumberOfFte = fullTimeRecords + (int)Math.Round(partTimeHours / AcaFTStatus.FteHours);
			row.PctEmployeesCoveredByMec = fullTimeRecords == 0 ? 0 : (decimal)mecEmployees / fullTimeRecords * 100;
			row.Numberof1095C = fullTimeRecords + ptesWithAcaDeduction;

			EmployeeMonthFilter.Current = oldFilter;
		}

		private string GetDeductionOfferOfCoverage(IEnumerable<PRAcaDeductCoverageInfo> healthPlanTypes, decimal totalHours, int year)
		{
			AcaOfferOfCoverage.EmployeeAlwaysPartTimeDelegate partTimeDelegate = () =>
			{
				for (int i = 1; i <= 12; i++)
				{
					if (GetFTStatus(totalHours, year, i) == AcaFTStatus.FullTime)
					{
						return false;
					}
				}

				return true;
			};

			return AcaOfferOfCoverage.GetDeductionOfferOfCoverage(healthPlanTypes, partTimeDelegate);
		}

		private string GetFTStatus(decimal totalHours, int year, int month)
		{
			decimal weeklyAverage = totalHours / ((decimal)DateTime.DaysInMonth(year, month) / 7);
			if (totalHours >= AcaFTStatus.FullTimeMonthlyHourThreshold || weeklyAverage >= AcaFTStatus.FullTimeWeeklyHourThreshold)
			{
				return AcaFTStatus.FullTime;
			}
			return AcaFTStatus.PartTime;
		}

		private (DateTime startDate, DateTime endDate) GetMonthStartEndDates(string year, int month)
		{
			if (!int.TryParse(year, out int yearAsInt))
			{
				throw new PXException(Messages.CantParseYear, year);
			}

			DateTime monthStart = new DateTime(yearAsInt, month, 1);
			DateTime monthEnd = monthStart.AddMonths(1).AddDays(-1);
			return (monthStart, monthEnd);
		}

		protected virtual (DateTime startDate, DateTime endDate) GetYearStartEndDates(string year, int month)
		{
			if (!int.TryParse(year, out int yearAsInt))
			{
				throw new PXException(Messages.CantParseYear, year);
			}

			DateTime yearStart = new DateTime(yearAsInt, month, 1);
			DateTime yearEnd = yearStart.AddMonths(12).AddDays(-1);
			return (yearStart, yearEnd);
		}
		#endregion Helpers
	}

	[PXHidden]
	public class MonthFilter : PXBqlTable, IBqlTable
	{
		#region Month
		public abstract class month : PX.Data.BQL.BqlInt.Field<month> { }
		[PXInt]
		[PXUIField(DisplayName = Messages.Month)]
		[Month.List]
		public virtual int? Month { get; set; }
		#endregion
	}

	[PXHidden]
	public class ExecutionStateData : PXBqlTable, IBqlTable
	{
		#region MissingEmployeesCheckCompleted
		public abstract class missingEmployeesCheckCompleted : PX.Data.BQL.BqlBool.Field<missingEmployeesCheckCompleted> { }
		[PXBool]
		[PXDefault(false)]
		public virtual bool? MissingEmployeesCheckCompleted { get; set; }
		#endregion

		#region CalculateCompanyDataCompleted
		public abstract class calculateCompanyDataCompleted : PX.Data.BQL.BqlBool.Field<calculateCompanyDataCompleted> { }
		[PXBool]
		[PXDefault(false)]
		public virtual bool? CalculateCompanyDataCompleted { get; set; }
		#endregion
	}
}
