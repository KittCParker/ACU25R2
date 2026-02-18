using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.EP;
using PX.Objects.GL;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PR
{
	public class RecordOfEmploymentGenerator
	{
		private PRRecordOfEmploymentMaint roeGraph { get; set; }

		public RecordOfEmploymentGenerator(PRRecordOfEmploymentMaint graph)
		{
			roeGraph = graph;
		}

		public virtual PRRecordOfEmployment InitializeRecordOfEmployment(PXGraph graph, PRPayment payment)
		{
			PRRecordOfEmployment roe = new PRRecordOfEmployment();

			roe.Amendment = false;
			roe.OrigDocType = payment.DocType;
			roe.OrigRefNbr = payment.RefNbr;
			roe.Status = ROEStatus.Open;
			roe.PeriodType = PRPayGroupYearSetup.PK.Find(graph, payment.PayGroupID).PeriodType;
			roe.ReasonForROE = ROEReason.GetROEReason(payment.TerminationReason);
			roe.EmployeeID = payment.EmployeeID;

			EPEmployee employee = EPEmployee.PK.Find(graph, payment.EmployeeID);
			roe.DocDesc = PXMessages.LocalizeFormatNoPrefix(Messages.DefaultRoeDescriptionFormat, employee.AcctName, PRPayGroupPeriodIDAttribute.FormatForError(payment.PayPeriodID));

			BAccountR bAccount = GetBranchDetails(payment.BranchID);

			roe.BranchID = payment.BranchID;
			roe.AddressID = bAccount.DefAddressID;
			roe.CRAPayrollAccountNumber = PRTaxReportingAccount.PK.Find(graph, bAccount.BAccountID)?.CRAPayrollAccountNumber;
			roe.FirstDayWorked = EmploymentHistoryHelper.GetEmploymentDates(graph, payment.EmployeeID, payment.EndDate).ContinuousHireDate;
			roe.LastDayForWhichPaid = payment.TerminationDate;
			roe.FinalPayPeriodEndingDate = payment.EndDate;

			return roe;
		}

		public virtual void InsertRecordOfEmployment(PXGraph graph, PRPayment payment)
		{
			PRRecordOfEmployment roe = InitializeRecordOfEmployment(graph, payment);

			roe = roeGraph.Document.Insert(roe);
			roeGraph.Actions.PressSave();

			roeGraph.Document.Current = PRRecordOfEmployment.PK.Find(roeGraph, roe.RefNbr);

			List<string> vacationTypes = SelectFrom<EPEarningType>
				.Where<PREarningType.isPTO.IsEqual<True>.And<PREarningType.publicHoliday.IsEqual<False>>>.View.Select(graph).FirstTableItems.Select(item => item.TypeCD).ToList();

			roe.VacationPay = SelectFrom<PRPaymentEarning>
				.Where<PRPaymentEarning.docType.IsEqual<PRPayment.docType.FromCurrent>
					.And<PRPaymentEarning.refNbr.IsEqual<PRPayment.refNbr.FromCurrent>>>
				.View.Select(graph, payment).FirstTableItems.Where(item => vacationTypes.Contains(item.TypeCD)).Sum(item => item.Amount);

			var insurableEarnings = SelectFrom<PRPaymentTax>
					.InnerJoin<PRPayment>
						.On<PRPaymentTax.FK.Payment>
					.InnerJoin<PRPayGroupPeriod>
						.On<PRPayGroupPeriod.payGroupID.IsEqual<PRPayment.payGroupID>
							.And<PRPayGroupPeriod.finPeriodID.IsEqual<PRPayment.payPeriodID>>>
					.Where<PRPayGroupPeriod.finPeriodID.IsLessEqual<P.AsString>
						.And<PRPayment.employeeID.IsEqual<P.AsInt>>
						.And<PRPayment.released.IsEqual<True>>
						.And<PRPayment.voided.IsEqual<False>>
						.And<PRPayment.docType.IsNotEqual<PayrollType.voidCheck>>>
					.AggregateTo<GroupBy<PRPayGroupPeriod.finPeriodID>, Max<PRPaymentTax.wageBaseHours>, Max<PRPaymentTax.wageBaseGrossAmt>>
					.OrderBy<Desc<PRPayment.transactionDate>>
					.View.Select(graph, payment.PayPeriodID, payment.EmployeeID);

			int numRecords = PayPeriodType.GetROENumberOfPeriods(roe.PeriodType);

			decimal totalInsurableHours = 0m;
			decimal totalInsurableEarnings = 0m;
			using (var insurableEarningsEnumerator = insurableEarnings.GetEnumerator())
			{
				for (int i = 0; i < numRecords && insurableEarningsEnumerator.MoveNext(); i++)
				{
					PXResult<PRPaymentTax, PRPayment, PRPayGroupPeriod> record = (PXResult<PRPaymentTax, PRPayment, PRPayGroupPeriod>)insurableEarningsEnumerator.Current;
					PRPayGroupPeriod payGroupPeriod = record;
					PRPaymentTax paymentTax = record;

					totalInsurableHours += (paymentTax.WageBaseHours ?? 0m);
					totalInsurableEarnings += (paymentTax.WageBaseGrossAmt ?? 0m);

					PRROEInsurableEarningsByPayPeriod insurableEarningsByPayPeriod = new PRROEInsurableEarningsByPayPeriod();
					insurableEarningsByPayPeriod.RefNbr = roe.RefNbr;
					insurableEarningsByPayPeriod.PayPeriodID = payGroupPeriod.FinPeriodID;
					insurableEarningsByPayPeriod.InsurableHours = (paymentTax.WageBaseHours ?? 0m);
					insurableEarningsByPayPeriod.InsurableEarnings = (paymentTax.WageBaseGrossAmt ?? 0m);
					roeGraph.InsurableEarnings.Insert(insurableEarningsByPayPeriod);
				}
			}

			roe.TotalInsurableHours = totalInsurableHours;
			roe.TotalInsurableEarnings = totalInsurableEarnings;
			roeGraph.Document.Update(roe);

			PREarningDetail[] statutoryHolidays = SelectFrom<PREarningDetail>
				.InnerJoin<PRPayment>
					.On<PREarningDetail.FK.Payment>
				.InnerJoin<EPEarningType>
					.On<PREarningDetail.FK.EarningType>
				.Where<PREarningType.isPTO.IsEqual<True>
					.And<PREarningType.publicHoliday.IsEqual<True>>
					.And<PRPayment.docType.IsEqual<P.AsString>>
					.And<PRPayment.refNbr.IsEqual<P.AsString>>>
				.View.Select(graph, payment.DocType, payment.RefNbr).FirstTableItems.ToArray();

			foreach (PREarningDetail statutoryHoliday in statutoryHolidays)
			{
				PRROEStatutoryHolidayPay statutoryHolidayPay = new PRROEStatutoryHolidayPay();
				statutoryHolidayPay.RefNbr = roe.RefNbr;
				statutoryHolidayPay.Date = statutoryHoliday.Date;
				statutoryHolidayPay.Amount = statutoryHoliday.Amount;
				roeGraph.StatutoryHolidays.Cache.Insert(statutoryHolidayPay);
			}

			PREarningDetail[] otherMonies = SelectFrom<PREarningDetail>
				.InnerJoin<PRPayment>
					.On<PREarningDetail.FK.Payment>
				.InnerJoin<EPEarningType>
					.On<PREarningDetail.FK.EarningType>
				.Where<PREarningType.isAmountBased.IsEqual<True>
					.And<PRPayment.docType.IsEqual<@P.AsString>>
					.And<PRPayment.refNbr.IsEqual<@P.AsString>>>
				.View.Select(graph, payment.DocType, payment.RefNbr).FirstTableItems.ToArray();

			foreach (PREarningDetail otherMoney in otherMonies)
			{
				PRROEOtherMonies otherMoneyPay = new PRROEOtherMonies();
				otherMoneyPay.RefNbr = roe.RefNbr;
				otherMoneyPay.TypeCD = otherMoney.TypeCD;
				otherMoneyPay.Amount = otherMoney.Amount;
				roeGraph.OtherMonies.Cache.Insert(otherMoneyPay);
			}

			roeGraph.Actions.PressSave();
		}

		public BAccountR GetBranchDetails(int? branchId)
		{
			return PXSelectJoin<BAccountR,
					InnerJoin<Branch, On<Branch.bAccountID, Equal<BAccountR.bAccountID>>>,
					Where<Branch.branchID, Equal<Required<Branch.branchID>>>>
					.Select(roeGraph, branchId);
		}
	}
}
