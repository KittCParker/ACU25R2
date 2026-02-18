using System;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;
using static PX.Data.PXGraph;
using PX.Objects.GL;
using PX.Objects.CM.Extensions;
using PX.Objects.CA;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Objects.GL.FinPeriods.TableDefinition;
using PX.Objects.GL.FinPeriods;
using System.Linq;


namespace PX.Objects.Localizations.CA
{
	public class APReleaseProcessExt : PXGraphExtension<APReleaseProcess>
	{
		public PXSelect<T5018Transactions> Transactions;

		[InjectDependency]
		public IFinPeriodRepository FinPeriodRepository { get; set; }

		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		#region Overrides

		//Inserting T5018Transactions for released APPayment documents
		/// Overrides <seealso cref="APReleaseProcess.ProcessPayment"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void ProcessPayment(
			JournalEntry je,
			APRegister doc,
			PXResult<APPayment, CurrencyInfo, Currency, Vendor, CashAccount> res)
		{
			if (doc == null) return;
			if (Base.IsIntegrityCheck) { return; }

			APPayment payment = res;

			if (payment == null) return;

			Vendor vendor = PXSelect<Vendor, Where<Vendor.bAccountID,
				Equal<Required<Vendor.bAccountID>>>>.Select(Base, doc.VendorID);

			if (vendor == null) return;

			CanadianVendor canadianVendor = CanadianVendor.PK.Find(this.Base, vendor.BAccountID);

			if (canadianVendor == null) return;

			if (canadianVendor.CRAVendorReportingType.HasValue)
			{
				switch (canadianVendor.CRAVendorReportingType)
				{
					case CanadianVendor.craVendorReportingType.T5018:
						bool exists = T5018Transactions.PK.Find(Base, payment.BranchID.Value, payment.VendorID.Value, payment.DocDate.Value, payment.DocType, payment.RefNbr) != null;

						if (!exists && (payment.DocType.Equals(APDocType.Prepayment)
							|| payment.DocType.Equals(APDocType.QuickCheck)
							|| payment.DocType.Equals(APDocType.Check)))
						{
							this.Transactions.Insert(new T5018Transactions
							{
								BranchID = payment.BranchID,
								VendorID = payment.VendorID,
								DocDate = payment.DocDate,
								DocType = payment.DocType,
								RefNbr = payment.RefNbr
							});
						}
						break;
					case CanadianVendor.craVendorReportingType.T4A:
						{
							if (!string.IsNullOrEmpty(canadianVendor.T4ADefaultBox))
							{
								var boxNumber = canadianVendor.T4ADefaultBox;

								UpdateT4AHistory(Base, doc, boxNumber);
							}
						}
						break;
				}
			}
			else
				return;
		}

		//When prepayment is created from prepayment application it should also be added into T5018Transactions
		/// Overrides <seealso cref="APReleaseProcess.ProcessPrepaymentRequestAppliedToCheck(APRegister, APAdjust)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void ProcessPrepaymentRequestAppliedToCheck(APRegister prepaymentRequest, APAdjust prepaymentAdj)
		{
			//Selecting prepayment that was generated from prepayment request
			APPayment payment = Base.APPayment_DocType_RefNbr.Select(prepaymentRequest.DocType, prepaymentRequest.RefNbr);
			if (payment == null) return;

			Vendor vendor = PXSelect<Vendor, Where<Vendor.bAccountID,
				Equal<Required<Vendor.bAccountID>>>>.Select(Base, payment.VendorID);

			if (vendor == null) return;

			CanadianVendor canVendor = PXSelect<CanadianVendor, Where<CanadianVendor.vendorID,
				Equal<Required<CanadianVendor.vendorID>>>>.Select(Base, payment.VendorID);
			if (canVendor == null) return;

			if (canVendor.CRAVendorReportingType.HasValue)
			{
				switch (canVendor.CRAVendorReportingType)
				{
					case CanadianVendor.craVendorReportingType.T5018:
						if (T5018Transactions.PK.Find(Base, payment.BranchID.Value, payment.VendorID.Value, payment.DocDate.Value, payment.DocType, payment.RefNbr) == null)
						{
							this.Transactions.Insert(new T5018Transactions
							{
								BranchID = payment.BranchID,
								VendorID = payment.VendorID,
								DocDate = payment.DocDate,
								DocType = payment.DocType,
								RefNbr = payment.RefNbr
							});
						}
						break;
					case CanadianVendor.craVendorReportingType.T4A:
						{
							if (!string.IsNullOrEmpty(canVendor.T4ADefaultBox))
							{
								var boxNumber = canVendor.T4ADefaultBox;

								UpdateT4AHistory(Base, payment, boxNumber);
							}
						}
						break;
				}
			}
			else
				return;
		}

		/// Overrides <seealso cref="APReleaseProcess.PerformPersist(IPersistPerformer)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void PerformPersist(IPersistPerformer persister)
		{
			persister.Insert(Transactions.Cache);
			persister.Insert(typeof(T4AHistory));
			persister.Insert(typeof(T4AHistoryDetails));
		}

		public static void UpdateT4AHistory(PXGraph graph, APRegister doc, string boxNumber)
		{
			// For DocTypes:  APDocType.Check || APDocType.Prepayment || APDocType.QuickCheck
			decimal histMult = 1;
			decimal amt = 0;
			string histYear = ((DateTime)doc.DocDate).Year.ToString();

			if (doc.DocType == APDocType.DebitAdj
				|| doc.DocType == APDocType.PrepaymentRequest
				|| doc.DocType == APDocType.CreditAdj
				|| doc.DocType == APDocType.Invoice)
			{
				return;
			}

			if (doc.DocType == APDocType.Refund
				|| doc.DocType == APDocType.VoidCheck
				|| doc.DocType == APDocType.VoidQuickCheck
				|| doc.DocType == APDocType.CashReturn
				|| doc.DocType == APDocType.VoidRefund)
			{
				histMult = -1;
			}

			if (doc != null && doc.CuryOrigDocAmt != 0m)
			{
				APPayment payment = APPayment.PK.Find(graph, doc.DocType, doc.RefNbr);

				APAdjustT4AAmtToReport amtToReportAggregate = null;
				APAdjustT4AAmtToReportBalance amtToReportBalanceAggregate = null;
				APAdjustT4AAmtToReport amtToReportAggregatePPM = null;
				APAdjustT4AAmtToReportBalance amtToReportBalanceAggregatePPM = null;

				decimal CuryAdjgAmt = 0;
				decimal IncludedTaxAmt = 0;

				string docType = null;
				string refNbr = null;

				bool integrityCheck = false;

				if (graph is AP.APReleaseProcess)
				{
					AP.APReleaseProcess releaseProcess = graph as AP.APReleaseProcess;
					integrityCheck = releaseProcess.IsIntegrityCheck;
				}

				switch (doc.DocType)
				{
					case APDocType.Prepayment:
						//checking if document was released before release procedure started (is release for aplications only or not)
						APPayment unmodifiedPmt =
							SelectFrom<APPayment>
								.Where<APPayment.docType.IsEqual<@P.AsString.ASCII>
									.And<APPayment.refNbr.IsEqual<@P.AsString>>>.View.ReadOnly.Select(graph, doc.DocType, doc.RefNbr);

						if (unmodifiedPmt == null)
						{
							// it's a PPM auto generated from a prepayment request
							APInvoice prepaymentRequest =
								SelectFrom<APInvoice>
									.Where<APInvoice.docType.IsEqual<@P.AsString.ASCII>
										.And<APInvoice.refNbr.IsEqual<@P.AsString>>>.View.ReadOnly.Select(graph, doc.DocType, doc.RefNbr);
							if (prepaymentRequest == null)
								return;
							else
								amt = doc.CuryOrigDocAmt ?? 0;
						}
						else
						{
							//always include full prepayment amount first, then adjust it with applications
							if (unmodifiedPmt.Released == false || integrityCheck)
								amt = payment.CuryOrigDocAmt ?? 0;
						}

						docType = doc.DocType;
						refNbr = doc.RefNbr;
						break;
					case APDocType.VoidCheck:
						if (payment.OrigDocType == APDocType.Prepayment)
						{
							//in case Prepayment is w/o applications - full amount should be substracted
							amt = payment.CuryOrigDocAmt ?? 0;

							//amounts in VCK are already negative
							histMult = 1;
						}
						docType = doc.DocType;
						refNbr = doc.RefNbr;
						break;
					//always single adjustment, can use values from the document directly
					case APDocType.QuickCheck:
					case APDocType.VoidQuickCheck:
					case APDocType.CashReturn:
						APInvoice invoice = APInvoice.PK.Find(graph, doc.DocType, doc.RefNbr);
						amt = (invoice.CuryOrigDocAmt - (invoice.CuryTaxTotal - invoice.CuryOrigWhTaxAmt)) ?? 0;
						break;
					case APDocType.Check:
						docType = doc.DocType;
						refNbr = doc.RefNbr;
						break;
					// can be applied to prepayments (unapplied balance without taxes) and debit adjustments
					// calculate prepayments only - reduce the original document amount reported
					// it could affect reported values for already submitted reports
					case APDocType.Refund:
					// always single adjustment, can use values from the document
					// but the date must be taken from the original prepayment
					case APDocType.VoidRefund:
						foreach (APAdjust adjust in SelectFrom<APAdjust>
								.Where<APAdjust.adjdDocType.IsEqual<APDocType.prepayment>
									.And<APAdjust.adjgDocType.IsEqual<@P.AsString.ASCII>>
									.And<APAdjust.adjgRefNbr.IsEqual<@P.AsString>>>
							.View.Select(graph, doc.DocType, doc.RefNbr))
						{
							if (adjust.CuryAdjgAmt.HasValue && adjust.CuryAdjgAmt.Value != 0)
							{
								T4AHistory histRefund = new T4AHistory()
								{
									BranchID = doc.BranchID,
									VendorID = doc.VendorID,
									BoxNbr = boxNumber,
									Year = adjust.AdjdDocDate.Value.Year.ToString(),
									Revision = 0
								};
								histRefund = (T4AHistory)graph.Caches[typeof(T4AHistory)].Insert(histRefund);
								histRefund.HistAmt += CM.PXCurrencyAttribute.BaseRound(graph, histMult * adjust.CuryAdjgAmt.Value);

								T4AHistoryDetails dets = new T4AHistoryDetails()
								{
									BranchID = histRefund.BranchID,
									VendorID = histRefund.VendorID,
									BoxNbr = histRefund.BoxNbr,
									Year = histRefund.Year,
									Revision = 0,
									DocType = adjust.AdjdDocType,
									RefNbr = adjust.AdjdRefNbr,
									AmtToReport = histRefund.HistAmt
								};
								dets = (T4AHistoryDetails)graph.Caches[typeof(T4AHistoryDetails)].Insert(dets);
							}
						}
						break;
					default:
						break;
				}

				if (!string.IsNullOrEmpty(docType) && !string.IsNullOrEmpty(refNbr))
				{
					if (integrityCheck)
					{
						amtToReportBalanceAggregate =
							SelectFrom<APAdjustT4AAmtToReportBalance>
								.Where<APAdjustT4AAmtToReportBalance.adjdDocType.IsNotEqual<APDocType.prepayment>
									.And<APAdjustT4AAmtToReportBalance.docType.IsEqual<@P.AsString.ASCII>>
									.And<APAdjustT4AAmtToReportBalance.refNbr.IsEqual<@P.AsString>>>
							.AggregateTo<
								GroupBy<APAdjustT4AAmtToReportBalance.docType>,
								GroupBy<APAdjustT4AAmtToReportBalance.refNbr>,
								Sum<APAdjustT4AAmtToReportBalance.includedTaxAmt>,
								Sum<APAdjustT4AAmtToReportBalance.curyAdjgAmt>>
							.View.Select(graph, docType, refNbr);

						if (amtToReportBalanceAggregate != null)
						{
							IncludedTaxAmt = amtToReportBalanceAggregate.IncludedTaxAmt ?? 0;
							CuryAdjgAmt = amtToReportBalanceAggregate.CuryAdjgAmt ?? 0;
						}

						amtToReportBalanceAggregatePPM =
							SelectFrom<APAdjustT4AAmtToReportBalance>
								.Where<APAdjustT4AAmtToReportBalance.adjdDocType.IsEqual<APDocType.prepayment>
									.And<APAdjustT4AAmtToReportBalance.docType.IsEqual<@P.AsString.ASCII>>
									.And<APAdjustT4AAmtToReportBalance.refNbr.IsEqual<@P.AsString>>>
							.AggregateTo<
								GroupBy<APAdjustT4AAmtToReportBalance.docType>,
								GroupBy<APAdjustT4AAmtToReportBalance.refNbr>,
								Sum<APAdjustT4AAmtToReportBalance.curyAdjgAmt>>
							.View.Select(graph, docType, refNbr);

						if (amtToReportBalanceAggregatePPM != null)
						{
							if (docType == APDocType.VoidCheck)
							{
								//When Void Check is applied to prepayment request it is automatically also applied to generated prepayment and affects it's balance
								//so we cannot ignore application to prepayment request, but don't need to calculate taxes on the other hand
								CuryAdjgAmt += amtToReportBalanceAggregatePPM.CuryAdjgAmt ?? 0;
							}
							else
							{
								amt -= amtToReportBalanceAggregatePPM.CuryAdjgAmt ?? 0;
							}
						}
					}
					else
					{
						amtToReportAggregate =
							SelectFrom<APAdjustT4AAmtToReport>
								.Where<APAdjustT4AAmtToReport.adjdDocType.IsNotEqual<APDocType.prepayment>
									.And<APAdjustT4AAmtToReport.docType.IsEqual<@P.AsString.ASCII>>
									.And<APAdjustT4AAmtToReport.refNbr.IsEqual<@P.AsString>>>
							.AggregateTo<
								GroupBy<APAdjustT4AAmtToReport.docType>,
								GroupBy<APAdjustT4AAmtToReport.refNbr>,
								Sum<APAdjustT4AAmtToReport.includedTaxAmt>,
								Sum<APAdjustT4AAmtToReport.curyAdjgAmt>>
							.View.Select(graph, docType, refNbr);
						if (amtToReportAggregate != null)
						{
							IncludedTaxAmt = amtToReportAggregate.IncludedTaxAmt ?? 0;
							CuryAdjgAmt = amtToReportAggregate.CuryAdjgAmt ?? 0;
						}

						amtToReportAggregatePPM =
							SelectFrom<APAdjustT4AAmtToReport>
								.Where<APAdjustT4AAmtToReport.adjdDocType.IsEqual<APDocType.prepayment>
									.And<APAdjustT4AAmtToReport.docType.IsEqual<@P.AsString.ASCII>>
									.And<APAdjustT4AAmtToReport.refNbr.IsEqual<@P.AsString>>>
							.AggregateTo<
								GroupBy<APAdjustT4AAmtToReport.docType>,
								GroupBy<APAdjustT4AAmtToReport.refNbr>,
								Sum<APAdjustT4AAmtToReport.curyAdjgAmt>>
							.View.Select(graph, docType, refNbr);
						if (amtToReportAggregatePPM != null)
						{
							if (docType == APDocType.VoidCheck)
							{
								//When Void Check is applied to prepayment request it is automatically also applied to generated prepayment and affects it's balance
								//so we cannot ignore application to prepayment request, but don't need to calculate taxes on the other hand
								CuryAdjgAmt += amtToReportAggregatePPM.CuryAdjgAmt ?? 0;
							}
							else
							{
								amt -= amtToReportAggregatePPM.CuryAdjgAmt ?? 0;
							}
						}
					}

					if (doc.DocType == APDocType.VoidRefund || doc.DocType == APDocType.Refund)
					{

					}
					else if (doc.DocType == APDocType.Prepayment
						|| (doc.DocType == APDocType.VoidCheck && payment.OrigDocType == APDocType.Prepayment))
					{
						//application taxes are substracted each time applications are released
						amt -= CM.PXCurrencyAttribute.BaseRound(graph, IncludedTaxAmt);
					}
					else
					{
						amt = CM.PXCurrencyAttribute.BaseRound(graph, Math.Abs(CuryAdjgAmt - IncludedTaxAmt));
					}
				}
			}

			if (doc.DocType != APDocType.Refund && doc.DocType != APDocType.VoidRefund)
			{
				T4AHistory hist = new T4AHistory()
				{
					BranchID = doc.BranchID,
					VendorID = doc.VendorID,
					BoxNbr = boxNumber,
					Year = histYear,
					Revision = 0
				};
				hist = (T4AHistory)graph.Caches[typeof(T4AHistory)].Insert(hist);
				hist.HistAmt += CM.PXCurrencyAttribute.BaseRound(graph, histMult * amt);

				if (amt != 0)
				{
					T4AHistoryDetails dets = new T4AHistoryDetails()
					{
						BranchID = hist.BranchID,
						VendorID = hist.VendorID,
						BoxNbr = hist.BoxNbr,
						Year = hist.Year,
						Revision = 0,
						DocType = doc.DocType,
						RefNbr = doc.RefNbr
					};
					dets = (T4AHistoryDetails)graph.Caches[typeof(T4AHistoryDetails)].Insert(dets);
					dets.AmtToReport = CM.PXCurrencyAttribute.BaseRound(graph, histMult * amt);
				}
			}
		}

		/// Overrides <seealso cref="APReleaseProcess.IntegrityCheckCleanValues(Vendor, string)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void IntegrityCheckCleanValues(Vendor vend, string startPeriod)
		{
			CanadianVendor canVendor = PXSelect<CanadianVendor, Where<CanadianVendor.vendorID,
				Equal<Required<CanadianVendor.vendorID>>>>.Select(Base, vend.BAccountID);
			if (canVendor == null || canVendor.CRAVendorReportingType == null) return;

			FinPeriod period = FinPeriodRepository.FindByID(FinPeriod.organizationID.MasterValue, startPeriod);
			if (period == null) return;

			switch (canVendor.CRAVendorReportingType)
			{
				case CanadianVendor.craVendorReportingType.T5018:
					//  Delete T5018Transactions records starting from the selected period
					PXDatabase.Delete<T5018Transactions>(
						new PXDataFieldRestrict<T5018Transactions.vendorID>(PXDbType.Int, 4, vend.BAccountID, PXComp.EQ),
						new PXDataFieldRestrict<T5018Transactions.docDate>(PXDbType.DateTime, GetStartDate(period, true).ToString().Length,
								GetStartDate(period, true), PXComp.GE));
					break;
				case CanadianVendor.craVendorReportingType.T4A:
					// Delete T4AHistoryRecords and T4AHistoryDetails  with Revision 0 starting from the selected period
					PXDatabase.Delete<T4AHistory>(
						new PXDataFieldRestrict<T4AHistory.vendorID>(PXDbType.Int, 4, vend.BAccountID, PXComp.EQ),
						new PXDataFieldRestrict<T4AHistory.year>(PXDbType.VarChar, 4, GetStartDate(period, false).Year.ToString(), PXComp.GE),
						new PXDataFieldRestrict<T4AHistory.revision>(PXDbType.Int, 1, 0, PXComp.EQ));
					PXDatabase.Delete<T4AHistoryDetails>(
						new PXDataFieldRestrict<T4AHistoryDetails.vendorID>(PXDbType.Int, 4, vend.BAccountID, PXComp.EQ),
						new PXDataFieldRestrict<T4AHistoryDetails.year>(PXDbType.VarChar, 4, GetStartDate(period, false).Year.ToString(), PXComp.GE),
						new PXDataFieldRestrict<T4AHistoryDetails.revision>(PXDbType.Int, 1, 0, PXComp.EQ));
					break;
			}
		}

		/// Overrides <seealso cref="APReleaseProcess.IntegrityCheckRecalculateValues(Vendor, string)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void IntegrityCheckRecalculateValues(Vendor vend, string startPeriod)
		{
			CanadianVendor canVendor = PXSelect<CanadianVendor, Where<CanadianVendor.vendorID,
				Equal<Required<CanadianVendor.vendorID>>>>.Select(Base, vend.BAccountID);
			if (canVendor == null || canVendor.CRAVendorReportingType == null) return;

			FinPeriod period = FinPeriodRepository.FindByID(FinPeriod.organizationID.MasterValue, startPeriod);
			if (period == null) return;

			switch (canVendor.CRAVendorReportingType)
			{
				case CanadianVendor.craVendorReportingType.T5018:
					//  Select all APPayment records of Type Prepayment, Check, Cash Purchase
					//  for this Vendor in specified period which are released and not voided
					foreach (PXResult<APPayment> record in
						SelectFrom<APPayment>.
						Where<APPayment.vendorID.IsEqual<Data.BQL.@P.AsInt>.
							And<APPayment.released.IsEqual<True>>.
							And<APPayment.voided.IsEqual<False>>.
							And<Brackets<APPayment.docType.IsEqual<APDocType.prepayment>.
								Or<APPayment.docType.IsEqual<APDocType.check>>.
								Or<APPayment.docType.IsEqual<APDocType.quickCheck>>>>.
							And<APPayment.docDate.IsGreaterEqual<APPayment.docDate.AsOptional>>>.
						View.Select(this.Base, vend.BAccountID, GetStartDate(period, true)))
					{
						APPayment payment = (APPayment)record;
						//  For each selected recard insert a matching record into T5018Transactions table
						if (T5018Transactions.PK.Find(Base, payment.BranchID.Value, payment.VendorID.Value, payment.DocDate.Value, payment.DocType, payment.RefNbr) == null)
						{
							this.Transactions.Insert(new T5018Transactions
							{
								BranchID = payment.BranchID,
								VendorID = payment.VendorID,
								DocDate = payment.DocDate,
								DocType = payment.DocType,
								RefNbr = payment.RefNbr
							});
						}
					}
					break;
				case CanadianVendor.craVendorReportingType.T4A:
					//  Select all APPayment records of Type Prepayment, Check, Refund, Cash Purchase, Cash Return
					//  for this Vendor in specified period which are released and not voided
					foreach (PXResult<APPayment> record in
						SelectFrom<APPayment>.
						Where<APPayment.vendorID.IsEqual<@P.AsInt>.
							And<APPayment.released.IsEqual<True>>.
							And<APPayment.voided.IsEqual<False>>.
							And<Brackets<APPayment.docType.IsEqual<APDocType.prepayment>.
								Or<APPayment.docType.IsEqual<APDocType.check>>.
								Or<APPayment.docType.IsEqual<APDocType.quickCheck>>.
								Or<APPayment.docType.IsEqual<APDocType.refund>>.
								Or<APPayment.docType.IsEqual<APDocType.cashReturn>>>>.
							And<APPayment.docDate.IsGreaterEqual<APPayment.docDate.AsOptional>>>.
						View.Select(this.Base, vend.BAccountID, GetStartDate(period, false)))
					{
						APPayment payment = (APPayment)record;
						//  For each selected record run UpdateT4AHistory function.
						if (!string.IsNullOrEmpty(canVendor.T4ADefaultBox))
						{
							var boxNumber = canVendor.T4ADefaultBox;
							UpdateT4AHistory(Base, payment, boxNumber);
						}
					}
					break;
			}
		}

		/// Overrides <seealso cref="APReleaseProcess.IntegrityCheckTransactionEnd(Vendor, string)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void IntegrityCheckTransactionEnd(Vendor vend, string startPeriod)
		{
			//Persist caches
			Base.Caches[typeof(T4AHistory)].Persist(PXDBOperation.Insert);
			Base.Caches[typeof(T4AHistoryDetails)].Persist(PXDBOperation.Insert);
			Base.Caches[typeof(T5018Transactions)].Persist(PXDBOperation.Insert);
		}

		/// Overrides <seealso cref="APReleaseProcess.IntegrityCheckEnd(Vendor, string)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void IntegrityCheckEnd(Vendor vend, string startPeriod)
		{
			//Trigger persisted events on caches
			Base.Caches[typeof(T4AHistory)].Persisted(false);
			Base.Caches[typeof(T4AHistoryDetails)].Persist(PXDBOperation.Insert);
			Base.Caches[typeof(T5018Transactions)].Persisted(false);
		}

		#endregion
		private DateTime GetStartDate(FinPeriod period, bool isT5018)
		{
			DateTime startDate = new DateTime(period.StartDate.Value.Year, 1, 1);

			if (isT5018)
			{
				Branch branch = Branch.PK.Find(Base, Base.Accessinfo.BranchID);
				CanadianOrganizationSettings CanOrganizationSettings = CanadianOrganizationSettings.PK.Find(Base, branch.OrganizationID);
				int reportingYearType = CanOrganizationSettings.T5018ReportingYear ?? 1;

				if (reportingYearType == CanadianOrganizationSettings.t5018ReportingYear.FiscalYear)
				{
					FinYear T5018Period = SelectFrom<FinYear>.
					Where<FinYear.organizationID.IsEqual<FinYear.organizationID.AsOptional>.
					And<FinYear.year.IsEqual<FinYear.year.AsOptional>>>.
					OrderBy<FinYear.year.Desc>.View.ReadOnly.Select(Base, branch.OrganizationID, period.FinYear);

					startDate = T5018Period.StartDate.Value;
				}
			}

			return startDate;
		}
	}
}
