using System;
using System.Collections;
using System.Text.RegularExpressions;
using PX.Objects.Localizations.CA.Messages;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.GL.DAC;
using PX.Data.BQL.Fluent;
using PX.Objects.GL.FinPeriods.TableDefinition;
using PX.Objects.CS;
using System.Linq;
using PX.Common;
using PX.Data.BQL;
using PX.SM;
using System.Collections.Generic;
using PX.Objects.TX;
using PX.Objects.CM;
using System.Text;
using System.Xml;


namespace PX.Objects.Localizations.CA
{
	public class T5018TaxReporting : PXGraphExtension<CRATaxReportProcessing>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		#region Views and Actions

		public PXAction<CRAReportFilter> PrepareOriginal;

		public PXAction<CRAReportFilter> PrepareAmendment;

		public PXAction<CRAReportFilter> Generate;

		public PXAction<CRAReportFilter> ShowValidationReport;

		public PXSetup<APSetup> APSetup;

		public SelectFrom<T5018MasterTable>.
			Where<T5018MasterTable.organizationID.IsEqual<CRAReportFilter.organizationID.FromCurrent>.
			And<T5018MasterTable.year.IsEqual<CRAReportFilter.year.FromCurrent>>.
			And<T5018MasterTable.revision.IsEqual<CRAReportFilter.revision.FromCurrent>>>.
			View MasterView;

		public SelectFrom<T5018EFileRow>.
			Where<T5018EFileRow.organizationID.IsEqual<CRAReport.organizationID.FromCurrent>.
			And<T5018EFileRow.year.IsEqual<CRAReport.year.FromCurrent>>.
			And<T5018EFileRow.revision.IsEqual<CRAReport.revision.FromCurrent>>.
			And<T5018EFileRow.totalServiceAmount.IsGreaterEqual<CRAReport.thresholdAmount.FromCurrent>.
				Or<T5018EFileRow.reportType.IsEqual<T5018EFileRow.reportType.canceled>>>.
			And<CRAReport.filingType.FromCurrent.IsEqual<T5018MasterTable.filingType.original>.
				Or<T5018EFileRow.amendmentRow.IsEqual<True>>>>.
			View DetailsView;

		public SelectFrom<APAdjustEFileRevision>.View Transactions;

		#endregion

		#region Filter events
		protected virtual void _(Events.RowSelected<CRAReportFilter> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			bool T5018TypeSelected = row.CRAReportType == CRAReportFilter.cRAReportType.T5018;
			bool revisionSelected = row.Year != null && row.Revision != null;
			bool newRevision = String.Equals(row.Revision, PXMessages.LocalizeNoPrefix(T5018Messages.NewValue));

			PrepareOriginal.SetVisible(revisionSelected & T5018TypeSelected & newRevision);
			PrepareAmendment.SetVisible(revisionSelected & T5018TypeSelected & !newRevision);
			Generate.SetVisible(revisionSelected & T5018TypeSelected & !newRevision);
			ShowValidationReport.SetVisible(revisionSelected & T5018TypeSelected & !newRevision);
			PXUIFieldAttribute.SetVisible<CRAReportFilter.orgBAccountID>(e.Cache, row, !T5018TypeSelected);
			PXUIFieldAttribute.SetVisible<CRAReportFilter.organizationID>(e.Cache, row, T5018TypeSelected);
			PXUIFieldAttribute.SetEnabled<CRAReportFilter.organizationID>(e.Cache, row, T5018TypeSelected);
		}

		protected void _(Events.FieldDefaulting<CRAReportFilter.year> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			//logic is applicable only when report type is T5018
			if (row.CRAReportType != CRAReportFilter.cRAReportType.T5018) return;

			switch (GetReportingYearType(row.OrganizationID))
			{
				case CanadianOrganizationSettings.t5018ReportingYear.CalendarYear:
					e.NewValue = Base.Accessinfo.BusinessDate.Value.AddYears(-1).Year.ToString();
					break;

				case CanadianOrganizationSettings.t5018ReportingYear.FiscalYear:
				default:
					var currentYears = SelectFrom<FinYear>.
					Where<FinYear.organizationID.IsEqual<FinYear.organizationID.AsOptional>.
					And<FinYear.startDate.IsLessEqual<FinYear.startDate.AsOptional>>>.
					OrderBy<FinYear.endDate.Desc>.View.ReadOnly.Select(Base, row.OrganizationID, Base.Accessinfo.BusinessDate.Value);

					//could happen during web service schema generation
					if (currentYears.Count() == 0)
					{
						e.NewValue = null;
					}
					else
					{
						FinYear defaultYear = currentYears.Count() > 1 ? currentYears[1] : currentYears[0];

						e.NewValue = defaultYear.Year;
					}

					break;
			}

			e.Cancel = true;
		}

		protected void _(Events.FieldDefaulting<CRAReportFilter.revision> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			//logic is applicable only when report type is T5018
			if (row.CRAReportType != CRAReportFilter.cRAReportType.T5018) return;

			if (string.IsNullOrEmpty(row.Year as string))
			{
				e.NewValue = null;
			}
			else
			{
				string latestRevision =
					SelectFrom<T5018MasterTable>.
					Where<T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.
					And<T5018MasterTable.year.IsEqual<T5018MasterTable.year.AsOptional>>>.
					OrderBy<T5018MasterTable.createdDateTime.Desc>.
					View.ReadOnly.Select(Base, new object[] { row.OrganizationID, row.Year }).TopFirst?.Revision;
				e.NewValue = latestRevision ?? PXMessages.LocalizeNoPrefix(T5018Messages.NewValue);
			}

			e.Cancel = true;
		}

		#endregion

		#region CRA Report Events
		private bool skipCRAReportDefaultingOnInsert = false;
		protected virtual void _(Events.RowInserting<CRAReport> e)
		{
			if (skipCRAReportDefaultingOnInsert) { return; }
			CRAReport row = e.Row as CRAReport;
			if (row == null) return;

			//logic is applicable only when report type is T5018
			if (row.CRAReportType != CRAReportFilter.cRAReportType.T5018) return;

			//filingType
			T5018MasterTable table =
				SelectFrom<T5018MasterTable>.
				Where<T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.
				And<T5018MasterTable.year.IsEqual<T5018MasterTable.year.AsOptional>>>.
				View.Select(Base, row.OrganizationID, row.Year);

			e.Cache.SetValue<CRAReport.filingType>(row, table == null ? T5018MasterTable.filingType.Original : T5018MasterTable.filingType.Amendment);

			//thresholdAmount
			APSetup setup = Base.APSetup.Select();
			CanadianAPSetup setupExt = Base.APSetup.Cache.GetExtension<CanadianAPSetup>(setup);
			if (setupExt != null)
			{
				e.Cache.SetValue<CRAReport.thresholdAmount>(row, setupExt.T5018ThresholdAmount);
			}

			//from date and to date
			CanadianOrganizationSettings CanOrganizationSettings = CanadianOrganizationSettings.PK.Find(Base, row.OrganizationID);
			switch (CanOrganizationSettings?.T5018ReportingYear)
			{
				case CanadianOrganizationSettings.t5018ReportingYear.CalendarYear:
					int year;
					bool yearParsed = Int32.TryParse(row.Year, out year);
					e.Cache.SetValue<CRAReport.fromDate>(row, yearParsed ? new DateTime?(new DateTime(year, 1, 1)) : null);
					e.Cache.SetValue<CRAReport.toDate>(row, yearParsed ? new DateTime?(new DateTime(year, 12, 31)) : null);
					break;
				case CanadianOrganizationSettings.t5018ReportingYear.FiscalYear:
				default:
					FinYear finYear = FinYear.PK.Find(Base, row.OrganizationID, row.Year);
					e.Cache.SetValue<CRAReport.fromDate>(row, finYear?.StartDate);
					e.Cache.SetValue<CRAReport.toDate>(row, finYear?.EndDate - TimeSpan.FromDays(1));
					break;
			}

			//programNumber
			e.Cache.SetValue<CRAReport.programNumber>(row, CanOrganizationSettings?.ProgramNumber);

			//transmitterNumber
			e.Cache.SetValue<CRAReport.transmitterNumber>(row, CanOrganizationSettings?.TransmitterNumber ?? "MM555555");

			Organization organization = OrganizationMaint.FindOrganizationByID(Base, row.OrganizationID);

			//acctName
			e.Cache.SetValue<CRAReport.acctName>(row, organization?.OrganizationName);

			//address fields
			Address address =
				SelectFrom<Address>.
				InnerJoin<BAccountR>.On<BAccountR.defAddressID.IsEqual<Address.addressID>>.
				Where<BAccountR.bAccountID.IsEqual<Organization.bAccountID.AsOptional>>.View.Select(Base, new object[] { organization?.BAccountID });

			e.Cache.SetValue<CRAReport.addressLine1>(row, address?.AddressLine1);
			e.Cache.SetValue<CRAReport.addressLine2>(row, address?.AddressLine2);
			e.Cache.SetValue<CRAReport.city>(row, address?.City);
			e.Cache.SetValue<CRAReport.province>(row, address?.State);
			e.Cache.SetValue<CRAReport.postalCode>(row, address?.PostalCode);

			string country;
			switch (address?.CountryID)
			{
				case "CA":
					country = "CAN";
					break;

				case "US":
					country = "USA";
					break;

				default:
					country = "";
					break;
			}
			e.Cache.SetValue<CRAReport.country>(row, country);

			//contact fields
			Contact contact = OrganizationMaint.GetDefaultContact(Base, row.OrganizationID);
			e.Cache.SetValue<CRAReport.name>(row, contact?.Attention);
			e.Cache.SetValue<CRAReport.email>(row, contact?.EMail);

			string phoneNo = contact?.Phone1;
			e.Cache.SetValue<CRAReport.areaCode>(row, GetAreaCode(phoneNo));
			e.Cache.SetValue<CRAReport.phone>(row, GetPhoneNumber(phoneNo));
			e.Cache.SetValue<CRAReport.extensionNbr>(row, GetExtensionNumber(phoneNo));
		}
		#endregion

		#region T5018 tables events

		protected virtual void _(Events.RowPersisting<T5018MasterTable> e)
		{
			T5018MasterTable row = e.Row;
			if (row == null) return;

			if (e.Operation != PXDBOperation.Insert) return;

			if (String.Equals(row.Revision, PXMessages.LocalizeNoPrefix(T5018Messages.NewValue)))
			{

				string latestRevision = SelectFrom<T5018MasterTable>.
									Where<
									T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.And<
									T5018MasterTable.year.IsEqual<T5018MasterTable.year.AsOptional>>>.
									Order<By<T5018MasterTable.createdDateTime.Desc>>.View.ReadOnly.Select(Base, new object[] { row.OrganizationID, row.Year })?.TopFirst?.Revision;

				if (String.IsNullOrEmpty(latestRevision))
					latestRevision = "0";

				latestRevision = (Int32.Parse(latestRevision) + 1).ToString();

				row.Revision = latestRevision;
				if (int.Parse(row.Revision) > 1)
					row.FilingType = T5018MasterTable.filingType.Amendment;
				e.Cache.Normalize();

				//This is the first time when we know actual revision id, we need to update the details
				foreach (var detail in DetailsView.Cache.Inserted)
				{
					DetailsView.Cache.SetValue<T5018EFileRow.revision>(detail, latestRevision);
				}

				DetailsView.Cache.Normalize();

				e.Row.SubmissionNo = "00000000";
			}
		}

		#endregion

		#region Actions
		[PXButton(CommitChanges = true)]
		[PXUIField(DisplayName = T5018Messages.ReportButton)]
		public virtual IEnumerable showValidationReport(PXAdapter a)
		{
			Dictionary<string, string> parameters = new Dictionary<string, string>();
			string reportID = "AP607600";

			CRAReport report = Base.Report.Current;

			PXReportRequiredException ex = null;
			Dictionary<PrintSettings, PXReportRequiredException> reportsToPrint =
				new Dictionary<PrintSettings, PXReportRequiredException>();

			string orgCD = PXAccess.GetOrganizationByID(report.OrganizationID).OrganizationCD;

			parameters["Transmitter"] = orgCD as string;
			parameters["T5018Year"] = report.Year as string;
			parameters["Revision"] = report.Revision as string;

			ex = PXReportRequiredException.CombineReport(ex, reportID, parameters);
			ex.Mode = PXBaseRedirectException.WindowMode.New;

			if (ex != null)
			{
				throw ex;
			}

			return a.Get();
		}

		[PXButton]
		[PXUIField(DisplayName = "Prepare Report")]
		public virtual IEnumerable prepareOriginal(PXAdapter adapter)
		{
			List<int> branches = new List<int>();

			CRAReportFilter filter = Base.ReportFilter.Current;
			CRAReport report = Base.Report.Current;

			if (OrganizationMaint.FindOrganizationByID(Base, report.OrganizationID).OrganizationType == OrganizationTypes.WithoutBranches)
				branches.Add(PXAccess.GetBranchByBAccountID(PXAccess.GetOrganizationBAccountID(report.OrganizationID)).BranchID);
			else
				branches.AddRange(PXAccess.GetChildBranchIDs(report.OrganizationID));

			T5018Transactions NewTransactions = null;
			foreach (int branchID in branches)
			{
				if (NewTransactions == null)
				{
					NewTransactions = SelectFrom<T5018Transactions>.
						InnerJoin<CanadianVendor>.
						On<CanadianVendor.vendorID.IsEqual<T5018Transactions.vendorID>>.
					InnerJoin<APPayment>.On<APPayment.docType.IsEqual<T5018Transactions.docType>.
						And<APPayment.refNbr.IsEqual<T5018Transactions.refNbr>>>.
					LeftJoin<APAdjust>.
						On<APAdjust.adjgDocType.IsEqual<T5018Transactions.docType>.
							And<APAdjust.adjgRefNbr.IsEqual<T5018Transactions.refNbr>>>.
					LeftJoin<APTran>.
						On<APTran.tranType.IsEqual<APAdjust.adjdDocType>.
							And<APTran.refNbr.IsEqual<APAdjust.adjdRefNbr>>.
							And<Brackets<APTran.lineNbr.IsEqual<APAdjust.adjdLineNbr>.
								Or<APAdjust.adjdLineNbr.IsEqual<Zero>>>>>.
					Where<T5018Transactions.branchID.IsEqual<Branch.branchID.AsOptional>.
							And<CanadianVendor.craVendorReportingType.IsEqual<CanadianVendor.craVendorReportingType.t5018>>.
						And<APPayment.voided.IsEqual<False>>.
						And<Brackets<APAdjust.released.IsEqual<True>>.Or<APAdjust.released.IsNull>>.
						And<Brackets<APAdjust.voided.IsEqual<False>>.Or<APAdjust.voided.IsNull>>.
						And<Brackets<Brackets<T5018Transactions.docType.IsEqual<APDocType.prepayment>.
							And<Brackets<APAdjust.adjdDocType.IsNotEqual<APDocType.prepayment>.
								Or<Brackets<APAdjust.adjdDocType.IsNull.And<APPaymentExt.includeInT5018Report.IsEqual<True>>>>>>>.
						Or<Brackets<T5018Transactions.docType.IsEqual<APDocType.check>.
							And<APAdjust.adjdDocType.IsEqual<APDocType.invoice>.
							And<APTranExt.t5018Service.IsEqual<True>>>>>.
						Or<Brackets<T5018Transactions.docType.IsEqual<APDocType.check>.
							And<APAdjust.adjdDocType.IsEqual<APDocType.prepayment>>>>.
						Or<Brackets<T5018Transactions.docType.IsEqual<APDocType.quickCheck>>.
							And<APTranExt.t5018Service.IsEqual<True>>>>>.
						And<T5018Transactions.docDate.IsGreaterEqual<T5018MasterTable.fromDate.AsOptional>>.
						And<T5018Transactions.docDate.IsLessEqual<T5018MasterTable.toDate.AsOptional>>>.
						View.Select(Base, branchID, report.FromDate, report.ToDate).TopFirst;
				}
			}

			if (NewTransactions == null)
				throw new PXException(T5018Messages.NoNewRows);

			PXLongOperation.StartOperation(this, delegate
			{
				CRATaxReportProcessing graph = PXGraph.CreateInstance<CRATaxReportProcessing>();
				graph.ReportFilter.Current = filter;
				graph.Report.Current = report;
				T5018TaxReporting extesion = graph.GetExtension<T5018TaxReporting>();
				extesion.Prepare(report);
			});

			yield return filter;
		}

		[PXButton]
		[PXUIField(DisplayName = "Amend Report")]
		public virtual IEnumerable prepareAmendment(PXAdapter adapter)
		{
			Base.Actions.PressSave();

			CRAReportFilter filter = Base.ReportFilter.Current;
			CRAReport report = Base.Report.Current;

			T5018MasterTable preRevision = MasterView.Select();

			if (preRevision == null || !preRevision.RevisionSubmitted.HasValue || !preRevision.RevisionSubmitted.Value)
				throw new PXException(T5018Messages.NoPreviousSubmissions);

			List<int> branches = new List<int>();
			if (OrganizationMaint.FindOrganizationByID(Base, filter.OrganizationID).OrganizationType == OrganizationTypes.WithoutBranches)
				branches.Add(PXAccess.GetBranchByBAccountID(PXAccess.GetOrganizationBAccountID(filter.OrganizationID)).BranchID);
			else
				branches.AddRange(PXAccess.GetChildBranchIDs(filter.OrganizationID));

			T5018Transactions NewTransactions = null;
			foreach (int branchID in branches)
			{
				if (NewTransactions == null)
				{
					NewTransactions = SelectFrom<T5018Transactions>.
					InnerJoin<CanadianVendor>.
						On<T5018Transactions.vendorID.IsEqual<CanadianVendor.vendorID>>.
					InnerJoin<APPayment>.On<APPayment.docType.IsEqual<T5018Transactions.docType>.
						And<APPayment.refNbr.IsEqual<T5018Transactions.refNbr>>>.
					LeftJoin<APAdjust>.
						On<APAdjust.adjgDocType.IsEqual<T5018Transactions.docType>.
							And<APAdjust.adjgRefNbr.IsEqual<T5018Transactions.refNbr>>>.
					LeftJoin<APTran>.
						On<APTran.tranType.IsEqual<APAdjust.adjdDocType>.
							And<APTran.refNbr.IsEqual<APAdjust.adjdRefNbr>>.
							And<Brackets<APTran.lineNbr.IsEqual<APAdjust.adjdLineNbr>.
								Or<APAdjust.adjdLineNbr.IsEqual<Zero>>>>>.
					LeftJoin<APAdjustEFileRevision>.
						On<APAdjustEFileRevision.adjgDocType.IsEqual<T5018Transactions.docType>.
							And<APAdjustEFileRevision.adjgRefNbr.IsEqual<T5018Transactions.refNbr>>.
							And<APAdjustEFileRevision.includeInReport.IsEqual<APPaymentExt.includeInT5018Report>>.
							And<Brackets<APTranExt.t5018Service.IsNull>.
								Or<APAdjustEFileRevision.t5018Service.IsEqual<APTranExt.t5018Service>>>.
							And<APAdjustEFileRevision.adjNbr.IsEqual<APAdjust.adjNbr>>.
							And<APAdjustEFileRevision.adjdLineNbr.IsEqual<APAdjust.adjdLineNbr>>.
							And<APAdjustEFileRevision.voided.IsEqual<APAdjust.voided>>>.
					Where<T5018Transactions.branchID.IsEqual<Branch.branchID.AsOptional>.
						And<CanadianVendor.craVendorReportingType.IsEqual<CanadianVendor.craVendorReportingType.t5018>>.
						And<Brackets<APAdjust.released.IsEqual<True>>.Or<APAdjust.released.IsNull>>.
						And<APAdjustEFileRevision.organizationID.IsNull>.
						And<T5018Transactions.docDate.IsGreaterEqual<APAdjust.adjdDocDate.AsOptional>>.
						And<T5018Transactions.docDate.IsLessEqual<APAdjust.adjdDocDate.AsOptional>>>.
					View.ReadOnly.Select(Base, branchID, report.FromDate, report.ToDate).TopFirst;
				}
			}

			if (NewTransactions == null)
				throw new PXException(T5018Messages.NoNewRows);

			PXLongOperation.StartOperation(this, delegate
			{
				CRATaxReportProcessing graph = PXGraph.CreateInstance<CRATaxReportProcessing>();
				graph.ReportFilter.Current = filter;
				graph.Report.Current = report;
				T5018TaxReporting extesion = graph.GetExtension<T5018TaxReporting>();
				extesion.Prepare(report, true);
			});

			yield return filter;
		}

		private void Prepare(CRAReport report, bool amendment = false)
		{
			using (var ts = new PXTransactionScope())
			{
				T5018MasterTable table = Base.CopyValuesByName<T5018MasterTable, CRAReport>(report, Base.Report.Cache, MasterView.Cache);
				table.Revision = PXMessages.LocalizeNoPrefix(T5018Messages.NewValue);
				table.RevisionSubmitted = false;
				table.NoteID = null;

				//the only place where master table should be inserted
				table = MasterView.Insert(table);

				List<int> branches = new List<int>();
				if (OrganizationMaint.FindOrganizationByID(Base, table.OrganizationID).OrganizationType == OrganizationTypes.WithoutBranches)
					branches.Add(PXAccess.GetBranchByBAccountID(PXAccess.GetOrganizationBAccountID(table.OrganizationID)).BranchID);
				else
					branches.AddRange(PXAccess.GetChildBranchIDs(table.OrganizationID));

				PXResultset<T5018VendorTransaction> T5018VendorTransactions = new PXResultset<T5018VendorTransaction>();

				foreach (int branchID in branches)
				{
					T5018VendorTransactions.AddRange(
						SelectFrom<T5018VendorTransaction>.
							Where<T5018VendorTransaction.branchID.IsEqual<T5018VendorTransaction.branchID.AsOptional>.
							And<T5018VendorTransaction.docDate.IsGreaterEqual<T5018VendorTransaction.docDate.AsOptional>>.
							And<T5018VendorTransaction.docDate.IsLessEqual<T5018VendorTransaction.docDate.AsOptional>>>.
							OrderBy<
								T5018VendorTransaction.branchID.Asc,
								T5018VendorTransaction.vendorID.Asc,
								T5018VendorTransaction.docType.Asc,
								T5018VendorTransaction.refNbr.Asc>.
							View.Select(Base, branchID, table.FromDate, table.ToDate));
				}

				var previousRevision =
						SelectFrom<T5018MasterTable>.
						Where<T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.
						And<T5018MasterTable.year.IsEqual<T5018MasterTable.year.AsOptional>>.
						And<T5018MasterTable.createdDateTime.IsLess<T5018MasterTable.createdDateTime.AsOptional>>>.
						OrderBy<T5018MasterTable.createdDateTime.Desc>.View.ReadOnly.Select(Base, table.OrganizationID, table.Year, table.CreatedDateTime).TopFirst;

				List<T5018VendorTransaction> docTransactions = new List<T5018VendorTransaction>();
				List<T5018EFileRow> t5018EFileRows = new List<T5018EFileRow>();
				var AmountToReport = new Dictionary<int, decimal>();
				var ServiceAmount = new Dictionary<int, decimal>();
				string firstDocumentLineKey = string.Empty;
				string firstDocumentLineType = string.Empty;
				int count = 0;
				foreach (T5018VendorTransaction T5018Trans in T5018VendorTransactions)
				{
					count++;

					if (firstDocumentLineKey != T5018Trans.RefNbr || firstDocumentLineType != T5018Trans.DocType)
					{
						if (string.IsNullOrEmpty(firstDocumentLineKey) && string.IsNullOrEmpty(firstDocumentLineType)) // the first transaction
						{
							docTransactions.Add(T5018Trans);
						}
						else
						{
							AggregateDocument(docTransactions, t5018EFileRows, AmountToReport, ServiceAmount, table);
							docTransactions.Clear();
							docTransactions.Add(T5018Trans);
						}
						firstDocumentLineKey = T5018Trans.RefNbr;
						firstDocumentLineType = T5018Trans.DocType;
					}
					else
						docTransactions.Add(T5018Trans);

					if (count == T5018VendorTransactions.Count) // the last transaction
					{
						AggregateDocument(docTransactions, t5018EFileRows, AmountToReport, ServiceAmount, table);
						docTransactions.Clear();
					}
				}

				if (t5018EFileRows.Count == 0)
				{
					// to cancel all rows from the previous submission we have to insert records into t5018EFileRows with Amount = 0
					var previousSubmissionRows =
						SelectFrom<T5018EFileRow>.
						Where<T5018EFileRow.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.
						And<T5018EFileRow.year.IsEqual<T5018MasterTable.year.AsOptional>>.
						And<T5018EFileRow.revision.IsEqual<T5018MasterTable.revision.AsOptional>>>.View.Select(Base, table.OrganizationID, table.Year, previousRevision?.Revision);

					foreach (T5018EFileRow r in previousSubmissionRows)
					{
						t5018EFileRows.Add(new T5018EFileRow
						{
							OrganizationID = table.OrganizationID,
							Amount = 0,
							BAccountID = r.BAccountID,
							Year = table.Year,
							Revision = table.Revision,
							VendorName = r.VendorName.Length <= 60 ? r.VendorName : r.VendorName.Substring(0, 60), // BAccount Name has a 255 character max length, but VendorName is limited to 60 due to breaking changes
							OrganizationName = OrganizationMaint.FindOrganizationByID(Base, table.OrganizationID).OrganizationName,
							VAcctCD = r.VAcctCD,
							TaxRegistrationID = r.TaxRegistrationID,
							TotalServiceAmount = 0
						});
					}
				}

				var canceledRows = new List<T5018EFileRow>();

				foreach (var row in t5018EFileRows)
				{
					T5018EFileRow previousSubmissionRow =
						SelectFrom<T5018EFileRow>.
						Where<T5018EFileRow.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.
						And<T5018EFileRow.year.IsEqual<T5018MasterTable.year.AsOptional>>.
						And<T5018EFileRow.revision.IsEqual<T5018MasterTable.revision.AsOptional>>.
					And<T5018EFileRow.bAccountID.IsEqual<T5018EFileRow.bAccountID.AsOptional>>>.View.Select(Base, table.OrganizationID, table.Year, previousRevision?.Revision, row.BAccountID);

					decimal amount = AmountToReport.Count > 0 ? AmountToReport.First(x => x.Key == row.BAccountID).Value : 0;
					decimal service = ServiceAmount.Count > 0 ? ServiceAmount.First(x => x.Key == row.BAccountID).Value : 0;

					row.Amount = amount;
					row.TotalServiceAmount = service;
					row.AmendmentRow = previousSubmissionRow == null ||
						amount != previousSubmissionRow.Amount ||
						(amount == previousSubmissionRow.Amount && service != previousSubmissionRow.TotalServiceAmount &&
						((service > previousRevision.ThresholdAmount && previousSubmissionRow.TotalServiceAmount < previousRevision.ThresholdAmount) ||
						(service < previousRevision.ThresholdAmount && previousSubmissionRow.TotalServiceAmount > previousRevision.ThresholdAmount)));

					if (!amendment)
					{
						row.ReportType = T5018EFileRow.reportType.Original;
						row.AmendmentRow = false;
					}
					else
					{
						if (previousSubmissionRow != null && previousSubmissionRow.TotalServiceAmount >= previousRevision.ThresholdAmount && row.TotalServiceAmount < table.ThresholdAmount && previousSubmissionRow.ReportType != T5018EFileRow.reportType.Canceled)
						{
							row.ReportType = T5018EFileRow.reportType.Canceled;
							row.Amount = previousSubmissionRow.Amount;
							row.AmendmentRow = true;
							canceledRows.Add(row);
						}
						else
							row.ReportType = T5018EFileRow.reportType.Amended;
					}

					T5018EFileRow newRecord = (T5018EFileRow)Base.Caches[nameof(T5018EFileRow)].Insert(row);
				}

				if (!t5018EFileRows.Any(row => row.ReportType == T5018EFileRow.reportType.Canceled) &&
					!t5018EFileRows.Where(row => row.TotalServiceAmount >= table.ThresholdAmount).Any(row => row.ReportType == T5018EFileRow.reportType.Original) &&
					!t5018EFileRows.Where(row => row.TotalServiceAmount >= table.ThresholdAmount).Any(row => row.AmendmentRow ?? false))
				{
					CRAHelper.SetProcessingSlot(report);
					throw new PXException(T5018Messages.NoNewRows);
				}

				MasterView.Cache.Persist(PXDBOperation.Insert);
				DetailsView.Cache.Persist(PXDBOperation.Insert);

				foreach (PXResult<T5018Transactions, APPayment, APAdjust, APRetainageInvoice, APTran> record in
					SelectFrom<T5018Transactions>.
					InnerJoin<APPayment>.On<APPayment.docType.IsEqual<T5018Transactions.docType>.
						And<APPayment.refNbr.IsEqual<T5018Transactions.refNbr>>>.
					LeftJoin<APAdjust>.
						On<APAdjust.adjgDocType.IsEqual<T5018Transactions.docType>.
							And<APAdjust.adjgRefNbr.IsEqual<T5018Transactions.refNbr>>>.
					LeftJoin<APRetainageInvoice>.On<APRetainageInvoice.refNbr.IsEqual<APAdjust.adjdRefNbr>.
						And<APRetainageInvoice.docType.IsEqual<APAdjust.adjdDocType>>>.
					LeftJoin<APTran>.
						On<APTran.tranType.IsEqual<APAdjust.adjdDocType>.
							And<APTran.refNbr.IsEqual<APAdjust.adjdRefNbr>>.
							And<Brackets<APTran.lineNbr.IsEqual<APAdjust.adjdLineNbr>.
								Or<APAdjust.adjdLineNbr.IsEqual<Zero>>>>>.
						InnerJoin<T5018EFileRow>.
						On<T5018Transactions.vendorID.IsEqual<T5018EFileRow.bAccountID>>.
					Where<T5018Transactions.branchID.IsIn<Data.BQL.@P.AsInt>.
						//Excluding voided documents, as they are excluded from calculation of the revision
						And<APPayment.voided.IsEqual<False>>.
						And<Brackets<APAdjust.released.IsEqual<True>>.Or<APAdjust.released.IsNull>>.
						//Only prepayments with "Include" checkbox or application to services are included
						And<Brackets<Brackets<T5018Transactions.docType.IsEqual<APDocType.prepayment>.
								And<Brackets<APTranExt.t5018Service.IsEqual<True>.
									Or<APPaymentExt.includeInT5018Report.IsEqual<True>>>>.
							Or<Brackets<T5018Transactions.docType.IsEqual<APDocType.check>.
								And<APAdjust.adjdDocType.IsEqual<APDocType.invoice>.
								And<APTranExt.t5018Service.IsEqual<True>
									.Or<APTranExt.t5018Service.IsEqual<False>.And<APRetainageInvoice.origRefNbr.IsNotNull>>>>>>.Or<Brackets<T5018Transactions.docType.IsEqual<APDocType.check>.
								And<APAdjust.adjdDocType.IsEqual<APDocType.prepayment>>>>.
							Or<Brackets<T5018Transactions.docType.IsEqual<APDocType.quickCheck>>.
								And<APTranExt.t5018Service.IsEqual<True>>>>>>.
						And<T5018Transactions.docDate.IsGreaterEqual<T5018VendorTransaction.adjdDocDate.AsOptional>>.
						And<T5018Transactions.docDate.IsLessEqual<T5018VendorTransaction.adjdDocDate.AsOptional>>.
						And<T5018EFileRow.organizationID.IsEqual<T5018EFileRow.organizationID.AsOptional>>.
						And<T5018EFileRow.year.IsEqual<T5018EFileRow.year.AsOptional>>.
						And<T5018EFileRow.revision.IsEqual<T5018EFileRow.revision.AsOptional>>>.
						View.Select(Base, branches, table.FromDate, table.ToDate, table.OrganizationID, table.Year, table.Revision))
				{
					APPayment payment = (APPayment)record;
					APAdjust adjustment = (APAdjust)record;
					APTran tran = (APTran)record;

					// skip writing canceled transactions to APAdjustEFileRevision
					if (canceledRows.Any(a => a.BAccountID == payment.VendorID)) continue;

					APAdjustEFileRevision newTr = new APAdjustEFileRevision
					{
						AdjgDocType = payment.DocType,
						AdjgRefNbr = payment.RefNbr,
						AdjdLineNbr = adjustment.AdjdLineNbr ?? -1,
						AdjdDocType = adjustment.AdjdDocType == null ? string.Empty : adjustment.AdjdDocType,
						AdjdRefNbr = adjustment.AdjdRefNbr == null ? string.Empty : adjustment.AdjdRefNbr,
						AdjNbr = adjustment.AdjNbr == null ? -1 : adjustment.AdjNbr,
						OrganizationID = table.OrganizationID,
						Year = table.Year,
						Revision = table.Revision,
						T5018Service = tran.GetExtension<APTranExt>()?.T5018Service ?? false,
						IncludeInReport = payment?.GetExtension<APPaymentExt>()?.IncludeInT5018Report ?? false,
						Voided = adjustment.Voided ?? false
					};

					if (adjustment.AdjgDocType == APDocType.Check && adjustment.AdjdDocType == APDocType.Prepayment)
					{
						APPayment paymentPPR =
							SelectFrom<APPayment>.
								Where<APPayment.refNbr.IsEqual<APAdjust.adjdRefNbr.AsOptional>.
								And<APPayment.docType.IsEqual<APAdjust.adjdDocType.AsOptional>>>.
							View.Select(Base, adjustment.AdjdRefNbr, adjustment.AdjdDocType);

						if (paymentPPR != null)
						{
							APPaymentExt ext = paymentPPR.GetExtension<APPaymentExt>();

							if (ext.IncludeInT5018Report.HasValue && ext.IncludeInT5018Report.Value)
							{
								newTr.IncludeInReport = true;
							}
						}
					}
					this.Transactions.Insert(newTr);
				}

				Transactions.Cache.Persist(PXDBOperation.Insert);
				ts.Complete();

				report.Revision = null;
				CRAHelper.SetProcessingSlot(report);
			}
		}

		protected void AggregateDocument(List<T5018VendorTransaction> docTransactions, List<T5018EFileRow> t5018EFileRows, Dictionary<int, decimal> AmountToReport, Dictionary<int, decimal> ServiceAmount, T5018MasterTable table)
		{
			decimal amountToReport = 0;
			decimal serviceAmount = 0;
			int docVendorId = docTransactions.First().VendorID.Value;
			T5018VendorTransaction FirstTran = docTransactions.First();
			CanadianVendor canadianVendor = CanadianVendor.PK.Find(Base, FirstTran.VendorID);

			string taxRegistrationID;
			if (canadianVendor.CRAVendorType == CanadianVendor.craVendorType.Individual)
				taxRegistrationID = canadianVendor.SocialInsNum;
			else
				taxRegistrationID = canadianVendor.T5018ProgramNumber;

			//Assumption - only Checks, Cash Payments and Prepayments are in the list (should be filtered on release)
			var prepaymentRequests = docTransactions.Where(tr => tr.AdjdDocType == APDocType.Prepayment).ToList();

			decimal pprAmount = 0;

			string ppmRefNmr = String.Empty;
			foreach (T5018VendorTransaction tran in prepaymentRequests)
			{
				//Prepayment Request may have more than one APTran
				if (!String.Equals(ppmRefNmr, tran.AdjdRefNbr))
				{
					pprAmount += (decimal)tran.CuryAdjgAmt;
				}
				ppmRefNmr = tran.AdjdRefNbr;
			}

			switch (FirstTran.DocType)
			{
				case APDocType.Check:
				case APDocType.QuickCheck:
					amountToReport = CalculatePaymentsAmountToReport(docTransactions, pprAmount);
					serviceAmount = SumServiceAmount(docTransactions);
					break;

				case APDocType.Prepayment:
					amountToReport = CalculatePrepaymentsAmountToReport(docTransactions, pprAmount);
					serviceAmount = SumServiceAmount(docTransactions);
					break;
			}

			if (!AmountToReport.ContainsKey(docVendorId))
			{
				Vendor vendor = VendorMaint.FindByID(Base, docVendorId);
				t5018EFileRows.Add(new T5018EFileRow
				{
					OrganizationID = table.OrganizationID,
					Amount = 0,
					BAccountID = docVendorId,
					Year = table.Year,
					Revision = table.Revision,
					VendorName = vendor.AcctName.Length <= 60 ? vendor.AcctName : vendor.AcctName.Substring(0,60),
					OrganizationName = OrganizationMaint.FindOrganizationByID(Base, table.OrganizationID).OrganizationName,
					VAcctCD = vendor.AcctCD,
					TaxRegistrationID = taxRegistrationID,
					AmendmentRow = false,
					TotalServiceAmount = 0
				});

				AmountToReport.Add(docVendorId, amountToReport);
				ServiceAmount.Add(docVendorId, serviceAmount);
			}
			else
			{
				AmountToReport[docVendorId] += amountToReport;
				ServiceAmount[docVendorId] += serviceAmount;
			}
		}

		protected decimal CalculatePaymentsAmountToReport(List<T5018VendorTransaction> t5018Trans, decimal pprAmount)
		{
			bool hasServicePart = false;

			if (t5018Trans.Any(a => a.OrigDocType != null && a.OrigRefNbr != null))
			{
				// check orig doc transactions T5018Service value
				foreach (T5018VendorTransaction t in t5018Trans.Where(a => a.OrigDocType != null && a.OrigRefNbr != null))
				{
					var OrigDocTrans =
						SelectFrom<APTran>.
							Where<APTran.refNbr.IsEqual<APRetainageInvoice.origRefNbr.AsOptional>.
							And<APTran.tranType.IsEqual<APRetainageInvoice.origDocType.AsOptional>>.
							And<APTranExt.t5018Service.IsEqual<True>>>.
						View.Select(Base, t.OrigRefNbr, t.OrigDocType);

					if (OrigDocTrans != null)
						hasServicePart = true;
					break;
				}
			}
			else if (t5018Trans.Any(a => a.T5018Service == true && !a.Voided.Value && !a.APAdjustVoided.Value))
			{
				hasServicePart = true;
			}

			if (hasServicePart)
				return (decimal)t5018Trans.First().CuryOrigDocAmt - pprAmount;
			else return 0;
		}

		protected decimal CalculatePrepaymentsAmountToReport(List<T5018VendorTransaction> t5018Trans, decimal pprAmount)
		{
			bool anyApplications = t5018Trans.Any(a => a.APAdjustReleased == true);
			bool hasServicePart = t5018Trans.Any(a => a.T5018Service == true);
			bool appliedInFull = t5018Trans.First().CuryDocBal.HasValue && (decimal)t5018Trans.First().CuryDocBal == 0 && t5018Trans.First().CuryOrigDocAmt > 0;
			bool includeInT5018Report = t5018Trans.First().IncludeInT5018Report == true;
			bool notVoided = !(t5018Trans.First().Voided ?? false);
			decimal docAmount = (decimal)t5018Trans.First().CuryOrigDocAmt - pprAmount;

			if (notVoided)
			{
				if (appliedInFull)
				{
					if (hasServicePart) return docAmount;
				}
				else
				{
					if (includeInT5018Report) return docAmount;
					else
					{
						if (anyApplications && hasServicePart) return docAmount;
					}
				}
			}

			return 0;
		}

		protected decimal SumServiceAmount(List<T5018VendorTransaction> t5018Trans)
		{
			decimal serviceAmount = 0;
			decimal docDiscount = 0;
			T5018VendorTransaction applicationFirstLine = null;
			PXResultset<APTran> OrigDocTrans = null;
			PXResultset<APTaxTran> applicationLevelTaxes = new PXResultset<APTaxTran>();
			APInvoice invoice = null;
			bool isPayByLine = false;
			bool isRetainage = false;
			bool noTaxes = false;

			foreach (T5018VendorTransaction tran in t5018Trans)
			{
				if (applicationFirstLine == null || tran.AdjdDocType != applicationFirstLine.AdjdDocType || tran.AdjdRefNbr != applicationFirstLine.AdjdRefNbr)
				{
					applicationFirstLine = tran;

					// If the doc is a prepayment
					if (applicationFirstLine.Voided ?? false)
					{
						serviceAmount += 0;
					}
					else if (applicationFirstLine.DocType == APDocType.Prepayment && !(applicationFirstLine.IncludeInT5018Report ?? false))
						serviceAmount += 0;
					else
					{
						//Workaround - sometimes applicationFirstLine.CuryDocBal is null. Probably error in platform.
						if (applicationFirstLine.CuryDocBal.HasValue)
						{
							serviceAmount += applicationFirstLine.CuryDocBal.Value;
						}
						else
						{
							APPayment pmtDoc = SelectFrom<APPayment>
								.Where<APPayment.docType.IsEqual<Data.BQL.@P.AsString>
									.And<APPayment.refNbr.IsEqual<Data.BQL.@P.AsString>>>
								.View.Select(Base, applicationFirstLine.DocType, applicationFirstLine.RefNbr);

							serviceAmount += pmtDoc.CuryDocBal.Value;
						}
					}

					if (applicationFirstLine.AdjdDocType == APDocType.Invoice && applicationFirstLine.AdjdLineNbr > 0)
						isPayByLine = true;
					if (applicationFirstLine.OrigRefNbr != null)
						isRetainage = true;

					if (!isPayByLine && !isRetainage)
					{
						// Payment amount equals the tax total - full amount must be included
						invoice = APInvoice.PK.Find(Base, applicationFirstLine.AdjdDocType, applicationFirstLine.AdjdRefNbr);
						if (invoice != null && invoice.CuryOrigDocAmt == invoice.CuryTaxTotal)
						{
							serviceAmount += applicationFirstLine.CuryAdjgAmt ?? 0;
						}
						else
						{
							if (applicationFirstLine.CuryDiscTot.HasValue && applicationFirstLine.CuryDiscTot > 0)
								docDiscount = (decimal)applicationFirstLine.CuryDiscTot;

							// Get the final total tax amout(s) at the document level
							if (applicationFirstLine.AdjdRefNbr != null && applicationFirstLine.AdjdDocType != null)
							{
								applicationLevelTaxes = SelectFrom<APTaxTran>.
									Where<APTaxTran.refNbr.IsEqual<APTran.refNbr.AsOptional>.
										And<APTaxTran.tranType.IsEqual<APTran.tranType.AsOptional>>>.
									View.Select(Base, applicationFirstLine.AdjdRefNbr, applicationFirstLine.AdjdDocType);
							}

							noTaxes = !applicationLevelTaxes.Any(a => a.Record.CuryTaxableAmt > 0 && a.Record.CuryTaxAmt > 0);
						}
					}
				}

				if (isPayByLine && !isRetainage && tran.T5018Service.HasValue && tran.T5018Service.Value)
				{
					serviceAmount += tran.Voided.Value || tran.APAdjustVoided.Value ? 0 : tran.CuryAdjgAmt.Value;
				}
				else if (isPayByLine && isRetainage)
				{
					APTran origTran =
						SelectFrom<APTran>.
							Where<APTran.refNbr.IsEqual<APRetainageInvoice.origRefNbr.AsOptional>.
							And<APTran.tranType.IsEqual<APRetainageInvoice.origDocType.AsOptional>>.
							And<APTran.lineNbr.IsEqual<APTran.lineNbr.AsOptional>>.
							And<APTranExt.t5018Service.IsEqual<True>>>.
						View.Select(Base, tran.OrigRefNbr, tran.OrigDocType, tran.OrigLineNbr);

					if (origTran != null)
						serviceAmount += tran.Voided.Value || tran.APAdjustVoided.Value ? 0 : tran.CuryAdjgAmt.Value;
				}
				else if (!isPayByLine && isRetainage)
				{
					APTran origTran =
						SelectFrom<APTran>.
							Where<APTran.refNbr.IsEqual<APRetainageInvoice.origRefNbr.AsOptional>.
							And<APTran.tranType.IsEqual<APRetainageInvoice.origDocType.AsOptional>>.
							And<APTran.lineNbr.IsEqual<APTran.lineNbr.AsOptional>>.
							And<APTranExt.t5018Service.IsEqual<True>>>.
						View.Select(Base, tran.OrigRefNbr, tran.OrigDocType, tran.OrigLineNbr);

					if (origTran != null)
						serviceAmount += applicationFirstLine.Voided.Value || applicationFirstLine.APAdjustVoided.Value ? 0 :
							PXCurrencyAttribute.BaseRound(Base, (origTran.RetainageAmt.Value / applicationFirstLine.InvoiceTotal.Value) * applicationFirstLine.CuryAdjgAmt.Value);
				}
				// Doc is not pay by line, and isn't a retainage bill
				else
				{
					//Not calculating Service Amount on applications to prepayment requests
					if (tran.AdjdDocType == APDocType.Prepayment) continue;

					// If document has no applications
					if (!tran.T5018Service.HasValue) continue;

					// skip non T5018Service lines
					if (!tran.T5018Service.HasValue || !tran.T5018Service.Value) continue;

					// skip the discount line
					if (tran.LineType == Objects.SO.SOLineType.Discount)
						continue;

					// If the bill is a parent bill for a retainage one
					// the taxes must be calculated based on the full line amount
					// instead of the transaction amount
					decimal origLineAmt = 0;

					if (applicationFirstLine.RetainageApply.HasValue && applicationFirstLine.RetainageApply.Value.Equals(true))
						origLineAmt = (decimal)tran.CuryLineAmt;
					else
						origLineAmt = (decimal)tran.CuryTranAmt;

					if (!tran.CuryTranAmt.HasValue || !tran.InvoiceTotal.HasValue || !tran.CuryAdjgAmt.HasValue)
						serviceAmount += 0;
					else
					{
						decimal lineAmt = 0;
						decimal taxAmt = 0;
						// is the line taxable?
						if (!noTaxes && tran.CuryTaxableAmt != null && applicationLevelTaxes.Count > 0)
						{
							// aggregate all taxes for the current line
							foreach (TaxTran taxTran in applicationLevelTaxes)
							{
								if (taxTran.CuryTaxAmt > 0)
								{
									if (taxTran.CuryTaxableAmt > 0)
									{
										// calculate line amount with discount
										lineAmt = PXCurrencyAttribute.BaseRound(Base, (origLineAmt * taxTran.CuryTaxableAmt / (taxTran.CuryTaxableAmt + docDiscount)));
										taxAmt += PXCurrencyAttribute.BaseRound(Base, lineAmt * taxTran.CuryTaxAmt / taxTran.CuryTaxableAmt);
									}
									else
									{
										lineAmt = PXCurrencyAttribute.BaseRound(Base, (origLineAmt * invoice.CuryDetailExtPriceTotal / (invoice.CuryDetailExtPriceTotal + docDiscount)));
										taxAmt += PXCurrencyAttribute.BaseRound(Base, lineAmt * taxTran.CuryTaxAmt / invoice.CuryDetailExtPriceTotal);
									}
								}
							}
						}
						else
						{
							// calculate line amount with discount
							lineAmt = PXCurrencyAttribute.BaseRound(Base, (origLineAmt * tran.InvoiceTotal / (tran.InvoiceTotal + docDiscount)));
						}

						serviceAmount += tran.Voided.Value || tran.APAdjustVoided.Value ? 0 : PXCurrencyAttribute.BaseRound(Base, (tran.CuryTranAmt + taxAmt) / tran.InvoiceTotal * tran.CuryAdjgAmt);
					}
				}
			}

			return serviceAmount;
		}

		[PXButton(CommitChanges = true)]
		[PXUIField(DisplayName = T5018Messages.GenerateButton)]
		protected virtual IEnumerable generate(PXAdapter adapter)
		{
			if (DetailsView.Select().Count == 0)
				yield break;

			Base.Actions.PressSave();
			CRAReportFilter filter = Base.ReportFilter.Current;
			CRAReport report = Base.Report.Current;

			foreach (var ReportType in DetailsView.Select().GroupBy(e => e.GetItem<T5018EFileRow>().ReportType))
			{
				T5018MasterTable table = MasterView.Select();

				decimal? subcontractorSumPayments = default(decimal);

				CanadianOrganizationSettings CanOrganizationSettings = CanadianOrganizationSettings.PK.Find(Base, (table)?.OrganizationID);
				Organization organization = OrganizationMaint.FindOrganizationByID(Base, table.OrganizationID);

				XmlDocument xmlDocument = new XmlDocument();
				XmlDeclaration xmlDeclaration = xmlDocument.CreateXmlDeclaration("1.0", "UTF-8", "");
				XmlElement xmlElement = xmlDocument.CreateElement("Submission");
				XmlNamespaceManager xmlNamespaceManager = new XmlNamespaceManager(xmlDocument.NameTable);
				xmlNamespaceManager.AddNamespace("xsi", "http://www.w3.org/2001/XMLSchema-instance");

				#region T619
				XmlNode xmlNode = xmlDocument.CreateElement("T619");

				#region TransmitterAccountNumber
				XmlNode xmlNode4 = xmlDocument.CreateElement("TransmitterAccountNumber");

				#region bn15
				XmlNode xmlNode5 = xmlDocument.CreateElement("bn15");
				xmlNode5.InnerText = table.ProgramNumber;
				if (string.IsNullOrEmpty(xmlNode5.InnerText))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.programNumber>(this.Base.Caches[typeof(T5018MasterTable)]));
				xmlNode4.AppendChild(xmlNode5);
				#endregion

				xmlNode.AppendChild(xmlNode4);
				#endregion

				#region sbmt_ref_id
				XmlNode xmlNode2 = xmlDocument.CreateElement("sbmt_ref_id");
				xmlNode2.InnerText = Base.CreateSubmissionNumber(report, table.Revision, T5018EFileRow.reportType.Canceled == ReportType.Key);
				xmlNode.AppendChild(xmlNode2);
				XmlNode xmlNode6 = xmlDocument.CreateElement("summ_cnt");
				xmlNode6.InnerText = "1";
				xmlNode.AppendChild(xmlNode6);
				#endregion

				#region lang_cd
				XmlNode xmlNode7 = xmlDocument.CreateElement("lang_cd");
				xmlNode7.InnerText = table.Language;
				if (!string.IsNullOrEmpty(xmlNode7.InnerText)) xmlNode.AppendChild(xmlNode7);
				#endregion

				#region TransmitterName
				XmlNode xmlNode8 = xmlDocument.CreateElement("TransmitterName");

				#region l1_nm
				XmlNode xmlNode9 = xmlDocument.CreateElement("l1_nm");
				string nm1 = table.AcctName.Length > 35 ? table.AcctName.Substring(0, 35) : table.AcctName; ;
				Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(nm1), PXUIFieldAttribute.GetDisplayName<T5018MasterTable.acctName>(this.Base.Caches[typeof(T5018MasterTable)]));
				xmlNode9.InnerText = (nm1);
				if (!string.IsNullOrEmpty(xmlNode9.InnerText)) xmlNode8.AppendChild(xmlNode9);
				#endregion

				if (xmlNode8.ChildNodes.Count > 0)
					xmlNode.AppendChild(xmlNode8);
				#endregion

				#region TransmitterCountryCode
				XmlNode xmlNode16 = xmlDocument.CreateElement("TransmitterCountryCode");
				xmlNode16.InnerText = table.Country?.ToUpper();

				if (string.IsNullOrEmpty(xmlNode16.InnerText) || !Base.ValidCountryCode(xmlNode16.InnerText))
					throw new PXException(CRAReportingMessages.CountryCodeInvalid, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.country>(this.Base.Caches[typeof(T5018MasterTable)]));

				xmlNode.AppendChild(xmlNode16);
				#endregion

				#region CNTC
				XmlNode xmlNode18 = xmlDocument.CreateElement("CNTC");

				#region cnct_nm
				XmlNode xmlNode19 = xmlDocument.CreateElement("cntc_nm");
				string cntc_nm = table.Name;
				if (string.IsNullOrEmpty(cntc_nm))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.name>(this.Base.Caches[typeof(T5018MasterTable.name)]));
				cntc_nm = cntc_nm.Length > 35 ? cntc_nm.Substring(0, 35) : cntc_nm;
				Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(cntc_nm), PXUIFieldAttribute.GetDisplayName<T5018MasterTable.name>(this.Base.Caches[typeof(T5018MasterTable)]));
				xmlNode19.InnerText = (cntc_nm);
				xmlNode18.AppendChild(xmlNode19);
				#endregion

				#region cntc_area_cd
				XmlNode xmlNode20 = xmlDocument.CreateElement("cntc_area_cd");

				if (string.IsNullOrEmpty(table.AreaCode) || !Base.ValidAreaCode(table.AreaCode))
					throw new PXException(CRAReportingMessages.ContactAreaCodeRequired, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.areaCode>(this.Base.Caches[typeof(T5018MasterTable)]));

				xmlNode20.InnerText = table.AreaCode;
				xmlNode18.AppendChild(xmlNode20);
				#endregion

				#region cntc_phn_nbr
				XmlNode xmlNode21 = xmlDocument.CreateElement("cntc_phn_nbr");

				if (string.IsNullOrEmpty(table.Phone) || !Base.ValidPhoneNumber(table.Phone))
					throw new PXException(CRAReportingMessages.ContactPhoneNumberRequired, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.phone>(this.Base.Caches[typeof(T5018MasterTable)]));

				xmlNode21.InnerText = table.Phone;
				xmlNode18.AppendChild(xmlNode21);
				#endregion

				#region cntc_extn_nbr
				XmlNode xmlNode22 = xmlDocument.CreateElement("cntc_extn_nbr");
				string cntc_extn_nbr = table.ExtensionNbr ?? "";
				xmlNode22.InnerText = cntc_extn_nbr;
				if (!string.IsNullOrEmpty(xmlNode22.InnerText))
				{
					if (!Base.ValidExtentionNumber(cntc_extn_nbr))
						throw new PXException(CRAReportingMessages.ContactExtensionNumberInvalid, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.extensionNbr>(this.Base.Caches[typeof(T5018MasterTable)]));
					xmlNode18.AppendChild(xmlNode22);
				}
				#endregion

				#region cntc_email_area
				XmlNode xmlNode23 = xmlDocument.CreateElement("cntc_email_area");
				xmlNode23.InnerText = table.Email;
				if (string.IsNullOrEmpty(xmlNode23.InnerText))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.email>(this.Base.Caches[typeof(T5018MasterTable)]));
				xmlNode18.AppendChild(xmlNode23);
				#endregion

				#region sec_cntc_email_area
				XmlNode xmlNode24 = xmlDocument.CreateElement("sec_cntc_email_area");
				xmlNode24.InnerText = table.SecondEmail;
				if (!string.IsNullOrEmpty(xmlNode24.InnerText)) xmlNode18.AppendChild(xmlNode24);
				#endregion

				xmlNode.AppendChild(xmlNode18);
				#endregion

				xmlElement.AppendChild(xmlNode);
				#endregion

				#region T5018 return
				XmlNode xmlNode25 = xmlDocument.CreateElement("Return");
				XmlNode xmlNode26 = xmlDocument.CreateElement("T5018");


				xmlNode25.AppendChild(xmlNode26);
				int slipcount = 0;

				foreach (var result in DetailsView.Select().Where(e => e.GetItem<T5018EFileRow>().ReportType == ReportType.Key))
				{
					var item = result.GetItem<T5018EFileRow>();
					BAccountR bAccount2 =
						SelectFrom<BAccountR>.
						Where<BAccountR.acctCD.IsEqual<BAccountR.acctCD.AsOptional>>.View
							.Select(Base, item.VAcctCD.Trim());
					CanadianVendor canadianVendor = CanadianVendor.PK.Find(Base, bAccount2.BAccountID);
					Contact contact2 =
						SelectFrom<Contact>.
						Where<Contact.contactID.IsEqual<BAccountR.primaryContactID.AsOptional>>.View
						.Select(Base, bAccount2.PrimaryContactID);

					Address address2 =
						SelectFrom<Address>.
						Where<Address.bAccountID.IsEqual<BAccountR.bAccountID.AsOptional>>.View
							.Select(Base, bAccount2.BAccountID);
					T5018EFileRow previousRow = null;
					if (ReportType.Key == T5018EFileRow.reportType.Canceled)
						previousRow =
							SelectFrom<T5018EFileRow>.
							Where<T5018EFileRow.organizationID.IsEqual<T5018EFileRow.organizationID.AsOptional>.
							And<T5018EFileRow.year.IsEqual<T5018EFileRow.year.AsOptional>.
							And<T5018EFileRow.revision.IsEqual<T5018EFileRow.revision.AsOptional>.
							And<T5018EFileRow.vAcctCD.IsEqual<T5018EFileRow.vAcctCD.AsOptional>>>>>.View
							.Select(Base, table.OrganizationID, table.Year,
							(Int32.Parse(table.Revision) - 1).ToString(), item.VAcctCD);

					subcontractorSumPayments += item.ReportType != T5018EFileRow.reportType.Canceled ? item.Amount : previousRow.Amount;
					slipcount++;

					#region T5018 Slip
					XmlNode xmlNode27 = xmlDocument.CreateElement("T5018Slip");
					xmlNode26.AppendChild(xmlNode27);

					#region sin
					XmlNode xmlNode33 = xmlDocument.CreateElement("sin");
					switch (canadianVendor.CRAVendorType)
					{
						case CanadianVendor.craVendorType.Corporation:
							xmlNode33.InnerText = "000000000";
							break;
						case CanadianVendor.craVendorType.Partnership:
							xmlNode33.InnerText = "000000000";
							break;
						case CanadianVendor.craVendorType.Individual:
							if (!string.IsNullOrEmpty(canadianVendor.SocialInsNum))
							{
								if (!Base.ValidSIN(canadianVendor.SocialInsNum))
									throw new PXException(CRAReportingMessages.VendorRegistrationInvalid, bAccount2.AcctName, T5018Messages.Individual, PXUIFieldAttribute.GetDisplayName<CanadianVendor.socialInsNum>(this.Base.Caches[typeof(CanadianVendor)]));
								xmlNode33.InnerText = canadianVendor.SocialInsNum;
							}
							else
								xmlNode33.InnerText = "000000000";
							break;
						default:
							xmlNode33.InnerText = "000000000";
							break;
					}

					xmlNode27.AppendChild(xmlNode33);
					#endregion

					#region rcpnt_bn
					XmlNode xmlNode34 = xmlDocument.CreateElement("rcpnt_bn");
					switch (canadianVendor.CRAVendorType)
					{
						case CanadianVendor.craVendorType.Corporation:
						case CanadianVendor.craVendorType.Partnership:
							if (!string.IsNullOrEmpty(canadianVendor.T5018ProgramNumber))
							{
								PXIntListAttribute pXIntListAttribute = this.Base.Caches[typeof(CanadianVendor)].GetAttributesReadonly<CanadianVendor.craVendorType>(canadianVendor).OfType<PXIntListAttribute>().Single();
								// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod 
								// Acuminator disable once PX1051 NonLocalizableString String source is from 
								string vendorType = PXMessages.LocalizeNoPrefix(pXIntListAttribute.ValueLabelDic[(int)Base.Caches[typeof(CanadianVendor)].GetValue<CanadianVendor.craVendorType>(canadianVendor)]);
								if (!Base.ValidBusinessNumber(canadianVendor.T5018ProgramNumber))
									throw new PXException(CRAReportingMessages.VendorRegistrationInvalid, bAccount2.AcctName, vendorType, PXUIFieldAttribute.GetDisplayName<CanadianVendor.t5018ProgramNumber>(this.Base.Caches[typeof(CanadianVendor)]));
								xmlNode34.InnerText = canadianVendor.T5018ProgramNumber;
							}
							else
								xmlNode34.InnerText = "000000000RC0000";
							break;
						default:
							xmlNode34.InnerText = "000000000RC0000";
							break;
					}
					xmlNode27.AppendChild(xmlNode34);
					#endregion

					#region rcpnt_tcd
					XmlNode xmlNode38 = xmlDocument.CreateElement("rcpnt_tcd");
					switch (canadianVendor.CRAVendorType)
					{
						case CanadianVendor.craVendorType.Corporation:
						case CanadianVendor.craVendorType.Partnership:
							xmlNode38.InnerText = "3";

							#region CORP_PTNRP_NM
							XmlNode xmlNode35 = xmlDocument.CreateElement("CORP_PTNRP_NM");

							#region l1_nm
							XmlNode xmlNode36 = xmlDocument.CreateElement("l1_nm");
							string corpName = item.VendorName;
							PXIntListAttribute pXIntListAttribute = this.Base.Caches[typeof(CanadianVendor)].GetAttributesReadonly<CanadianVendor.craVendorType>(canadianVendor).OfType<PXIntListAttribute>().Single();
							// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod 
							// Acuminator disable once PX1051 NonLocalizableString String source is from 
							string vendorType = PXMessages.LocalizeNoPrefix(pXIntListAttribute.ValueLabelDic[(int)Base.Caches[typeof(CanadianVendor)].GetValue<CanadianVendor.craVendorType>(canadianVendor)]);
							if (string.IsNullOrEmpty(corpName))
								throw new PXException(CRAReportingMessages.VendorRegistrationInvalid, corpName, vendorType, PXUIFieldAttribute.GetDisplayName<T5018EFileRow.taxRegistrationID>(this.Base.Caches[typeof(T5018EFileRow)]));
							Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(corpName), PXUIFieldAttribute.GetDisplayName<T5018EFileRow.vendorName>(this.Base.Caches[typeof(T5018EFileRow)]), corpName);
							xmlNode36.InnerText = corpName.Length > 30 ? corpName.Substring(0, 30) : corpName;
							xmlNode35.AppendChild(xmlNode36);
							#endregion

							#region l2_nm
							XmlNode xmlNode37 = xmlDocument.CreateElement("l2_nm");
							if ((corpName ?? "").Length > 30)
							{
								string corpname2 = (corpName.Substring(30).Length > 30 ?
										corpName.Substring(30, 30) : corpName.Substring(30));
								xmlNode37.InnerText = (corpname2);
								if (Base.ValidLineTwo(xmlNode37.InnerText))
									xmlNode35.AppendChild(xmlNode37);
							}
							#endregion

							xmlNode27.AppendChild(xmlNode35);
							#endregion

							break;

						case CanadianVendor.craVendorType.Individual:
							xmlNode38.InnerText = "1";
							#region RCPNT_NM
							XmlNode xmlNode28 = xmlDocument.CreateElement("RCPNT_NM");

							#region snm, gvn_nm & init
							XmlNode xmlNode29 = xmlDocument.CreateElement("snm");
							XmlNode xmlNode30 = xmlDocument.CreateElement("gvn_nm");
							XmlNode xmlNode32 = xmlDocument.CreateElement("init");

							string givenName = contact2?.FirstName ?? "";
							Base.IsNotCompliant(Base.IllegalContactNameCharacters(givenName), PXUIFieldAttribute.GetDisplayName<Contact.firstName>(this.Base.Caches[typeof(Contact)]), bAccount2.AcctName);
							givenName = givenName.Length > 12 ? givenName.Substring(0, 12) : givenName;

							string surname = contact2?.LastName ?? "";
							surname = surname?.Length > 20 ? surname.Substring(0, 20) : surname;

							if (string.IsNullOrEmpty(surname))
								throw new PXException(CRAReportingMessages.MainContactLastNameInvalid, bAccount2.AcctName, T5018Messages.Individual, PXUIFieldAttribute.GetDisplayName<Contact.lastName>(this.Base.Caches[typeof(Contact)]));
							Base.IsNotCompliant(Base.IllegalContactNameCharacters(surname), PXUIFieldAttribute.GetDisplayName<Contact.lastName>(this.Base.Caches[typeof(Contact)]), bAccount2.AcctName);
							xmlNode29.InnerText = (surname);
							xmlNode28.AppendChild(xmlNode29);

							xmlNode30.InnerText = (givenName);
							if (!string.IsNullOrEmpty(givenName)) xmlNode28.AppendChild(xmlNode30);

							if (!string.IsNullOrEmpty(contact2.MidName))
							{
								xmlNode32.InnerText = contact2.MidName[0].ToString();
								Base.IsNotCompliant(Base.IllegalMidNameCharacter(xmlNode32.InnerText), PXUIFieldAttribute.GetDisplayName<Contact.midName>(this.Base.Caches[typeof(Contact)]), bAccount2.AcctName);
								xmlNode28.AppendChild(xmlNode32);
							}
							#endregion

							xmlNode27.InsertBefore(xmlNode28, xmlNode33);
							#endregion

							break;
						default:
							throw new PXException(CRAReportingMessages.VendorNotconfigured, PXUIFieldAttribute.GetDisplayName<CanadianVendor.t5018ProgramNumber>(this.Base.Caches[typeof(CanadianVendor)]), bAccount2.AcctName);
					}

					xmlNode27.AppendChild(xmlNode38);
					#endregion

					#region RCPNT_ADDR
					XmlNode xmlNode39 = xmlDocument.CreateElement("RCPNT_ADDR");

					#region addr_l1_txt & addr_l2_txt
					// Outter check for both address lines
					Base.IsNotCompliant(Base.IllegalAddressCharacters(address2.AddressLine1), PXUIFieldAttribute.GetDisplayName<Address.addressLine1>(this.Base.Caches[typeof(Address)]), bAccount2.AcctName);
					Base.IsNotCompliant(Base.IllegalAddressCharacters(address2.AddressLine2), PXUIFieldAttribute.GetDisplayName<Address.addressLine2>(this.Base.Caches[typeof(Address)]), bAccount2.AcctName);
					string concatAddr = address2.AddressLine1?.TrimEnd() + " " + address2?.AddressLine2?.TrimEnd();

					XmlNode xmlNode40 = xmlDocument.CreateElement("addr_l1_txt");
					string addr_ln1_txt = concatAddr.Length > 30 ? concatAddr.Substring(0, 30) : concatAddr;
					xmlNode40.InnerText = addr_ln1_txt.TrimEnd();
					if (!string.IsNullOrEmpty(xmlNode40.InnerText)) xmlNode39.AppendChild(xmlNode40);
					if (concatAddr.Length > 30)
					{
						XmlNode xmlNode41 = xmlDocument.CreateElement("addr_l2_txt");
						string addr_ln2_txt = concatAddr.Length > 60 ? concatAddr.Substring(30, 30) : concatAddr.Substring(30);
						xmlNode41.InnerText = addr_ln2_txt.TrimEnd();
						if (Base.ValidLineTwo(xmlNode41.InnerText))
							xmlNode39.AppendChild(xmlNode41);
					}
					#endregion

					#region cty_nm
					XmlNode xmlNode42 = xmlDocument.CreateElement("cty_nm");
					string cty_nm2 = address2.City?.Length > 28 ? address2.City?.Substring(0, 28) : address2.City;
					Base.IsNotCompliant(Base.IllegalAddressCharacters(cty_nm2), PXUIFieldAttribute.GetDisplayName<Address.city>(this.Base.Caches[typeof(Address)]), bAccount2.AcctName);
					xmlNode42.InnerText = cty_nm2;
					if (!string.IsNullOrEmpty(xmlNode42.InnerText)) xmlNode39.AppendChild(xmlNode42);
					#endregion

					#region prov_cd
					XmlNode xmlNode43 = xmlDocument.CreateElement("prov_cd");
					xmlNode43.InnerText = address2.State?.ToUpper();

					if (!string.IsNullOrEmpty(address2.State))
					{
						xmlNode43.InnerText = Base.CheckAndReturnValidState(address2.State, address2.CountryID);
						xmlNode39.AppendChild(xmlNode43);
					}
					#endregion

					#region cntry_cd
					XmlNode xmlNode44 = xmlDocument.CreateElement("cntry_cd");
					switch (address2?.CountryID.ToUpper())
					{
						case "CA":
							xmlNode44.InnerText = "CAN";
							break;

						case "US":
							xmlNode44.InnerText = "USA";
							break;
						default:
							xmlNode44.InnerText = "";
							break;
					}
					if (!string.IsNullOrEmpty(xmlNode44.InnerText)) xmlNode39.AppendChild(xmlNode44);
					#endregion

					#region pstl_cd
					XmlNode xmlNode45 = xmlDocument.CreateElement("pstl_cd");

					if (!string.IsNullOrEmpty(address2.PostalCode))
					{
						string pstlcode = address2?.PostalCode;
						Base.CheckValidPostalCode(pstlcode, address2?.CountryID);
						xmlNode45.InnerText = pstlcode.Length > 10 ? pstlcode.Substring(0, 10) : pstlcode;
						xmlNode39.AppendChild(xmlNode45);
					}
					#endregion

					if (xmlNode39.ChildNodes.Count > 0)
						xmlNode27.AppendChild(xmlNode39);
					#endregion

					#region bn
					XmlNode xmlNode46 = xmlDocument.CreateElement("bn");
					xmlNode46.InnerText = table.ProgramNumber;

					if (string.IsNullOrEmpty(xmlNode46.InnerText))
						throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.programNumber>(this.Base.Caches[typeof(T5018MasterTable)]));

					xmlNode27.AppendChild(xmlNode46);
					#endregion

					#region sbctrcr_amt
					XmlNode xmlNode47 = xmlDocument.CreateElement("sbctrcr_amt");
					decimal value = item.ReportType != T5018EFileRow.reportType.Canceled ? item.Amount.Value : previousRow.Amount.Value;
					xmlNode47.InnerText = Math.Round(value, 2).ToString();
					if (!string.IsNullOrEmpty(xmlNode47.InnerText)) xmlNode27.AppendChild(xmlNode47);
					#endregion

					#region rpt_tcd
					XmlNode xmlNode49 = xmlDocument.CreateElement("rpt_tcd");
					xmlNode49.InnerText = item.ReportType;
					if (string.IsNullOrEmpty(xmlNode49.InnerText))
						throw new Exception("Submission must have a valid report type code.");

					xmlNode27.AppendChild(xmlNode49);
					#endregion

					PXProcessing.SetProcessed();
					#endregion
				}

				#region T5018Summary
				XmlNode xmlNode50 = xmlDocument.CreateElement("T5018Summary");
				xmlNode26.AppendChild(xmlNode50);

				#region bn
				XmlNode xmlNode51 = xmlDocument.CreateElement("bn");
				xmlNode51.InnerText = table.ProgramNumber;


				xmlNode50.AppendChild(xmlNode51);
				#endregion

				#region PAYR_NM
				XmlNode xmlNode52 = xmlDocument.CreateElement("PAYR_NM");

				#region l1_nm, l2_nm & l3_nm
				string acctName = table.AcctName;
				if (string.IsNullOrEmpty(acctName))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.acctName>(this.Base.Caches[typeof(T5018MasterTable)]));
				Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(acctName), PXUIFieldAttribute.GetDisplayName<T5018MasterTable.acctName>(this.Base.Caches[typeof(T5018MasterTable)]));

				XmlNode xmlNode53 = xmlDocument.CreateElement("l1_nm");
				string l1_nm = acctName.Length > 30 ? acctName.Substring(0, 30) : acctName;
				xmlNode53.InnerText = l1_nm;

				xmlNode52.AppendChild(xmlNode53);

				if (acctName?.Length > 30)
				{
					XmlNode xmlNode54 = xmlDocument.CreateElement("l2_nm");
					string l2_nm = acctName.Length > 60 ? acctName.Substring(30, 30) : acctName.Substring(30);
					xmlNode54.InnerText = l2_nm;
					xmlNode52.AppendChild(xmlNode54);

					if (acctName?.Length > 60)
					{
						XmlNode xmlNode55 = xmlDocument.CreateElement("l3_nm");
						string l3_nm = acctName.Length > 90 ? acctName.Substring(60, 30) : acctName.Substring(60);
						xmlNode55.InnerText = l3_nm;
						xmlNode52.AppendChild(xmlNode55);
					}
				}
				#endregion

				xmlNode50.AppendChild(xmlNode52);
				#endregion

				#region PAYR_ADDR
				XmlNode xmlNode56 = xmlDocument.CreateElement("PAYR_ADDR");

				#region addr_l1_txt & addr_l2_txt
				// Outter check for both address lines
				Base.IsNotCompliant(Base.IllegalAddressCharacters(table.AddressLine1), PXUIFieldAttribute.GetDisplayName<T5018MasterTable.addressLine1>(this.Base.Caches[typeof(T5018MasterTable)]));
				Base.IsNotCompliant(Base.IllegalAddressCharacters(table.AddressLine2), PXUIFieldAttribute.GetDisplayName<T5018MasterTable.addressLine2>(this.Base.Caches[typeof(T5018MasterTable)]));
				string concatTranAddr = table.AddressLine1?.TrimEnd() + " " + table.AddressLine2?.TrimEnd();

				XmlNode xmlNode57 = xmlDocument.CreateElement("addr_l1_txt");
				string addr_ln1 = concatTranAddr?.Length > 30 ? concatTranAddr.Substring(0, 30) : concatTranAddr;
				xmlNode57.InnerText = addr_ln1.TrimEnd();
				if (!string.IsNullOrEmpty(xmlNode57.InnerText)) xmlNode56.AppendChild(xmlNode57);
				if (concatTranAddr?.Length > 30)
				{
					XmlNode xmlNode58 = xmlDocument.CreateElement("addr_l2_txt");
					string addr_ln2 = concatTranAddr?.Length > 60 ? concatTranAddr.Substring(30, 30) : concatTranAddr.Substring(30);
					xmlNode58.InnerText = addr_ln2;
					if (!string.IsNullOrEmpty(xmlNode58.InnerText)) xmlNode56.AppendChild(xmlNode58);
				}
				#endregion

				#region cty_nm
				XmlNode xmlNode59 = xmlDocument.CreateElement("cty_nm");
				string cty_nm = table.City;
				Base.IsNotCompliant(Base.IllegalAddressCharacters(cty_nm), PXUIFieldAttribute.GetDisplayName<T5018MasterTable.city>(this.Base.Caches[typeof(T5018MasterTable)]));
				cty_nm = cty_nm?.Length > 28 ? cty_nm.Substring(0, 28) : cty_nm;
				xmlNode59.InnerText = cty_nm;
				if (!string.IsNullOrEmpty(xmlNode59.InnerText)) xmlNode56.AppendChild(xmlNode59);
				#endregion

				#region prov_cd
				XmlNode xmlNode60 = xmlDocument.CreateElement("prov_cd");
				string prov_cd = table.Province?.ToUpper();
				if (!string.IsNullOrEmpty(prov_cd))
				{
					xmlNode60.InnerText = Base.CheckAndReturnValidState(prov_cd, MasterView.Current.Country);
					xmlNode56.AppendChild(xmlNode60);
				}
				#endregion

				#region cntry_cd
				XmlNode xmlNode61 = xmlDocument.CreateElement("cntry_cd");
				xmlNode61.InnerText = table.Country.ToUpper();
				if (string.IsNullOrEmpty(xmlNode61.InnerText) || !Base.ValidCountryCode(xmlNode61.InnerText))
					throw new PXException(CRAReportingMessages.CountryCodeInvalid, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.country>(this.Base.Caches[typeof(T5018MasterTable)]));
				if (!string.IsNullOrEmpty(xmlNode61.InnerText)) xmlNode56.AppendChild(xmlNode61);
				#endregion

				#region pstl_code
				XmlNode xmlNode62 = xmlDocument.CreateElement("pstl_cd");
				string pstl_cd = table.PostalCode;
				if (!string.IsNullOrEmpty(pstl_cd))
				{
					Base.CheckValidPostalCode(pstl_cd, MasterView.Current.Country);
					xmlNode62.InnerText = pstl_cd.Length > 10 ? pstl_cd.Substring(0, 10) : pstl_cd;
					xmlNode56.AppendChild(xmlNode62);
				}
				#endregion

				if (xmlNode56.ChildNodes.Count > 0) xmlNode50.AppendChild(xmlNode56);
				#endregion

				#region CNTC
				XmlNode xmlNode63 = xmlDocument.CreateElement("CNTC");

				#region cntc_nm
				XmlNode xmlNode64 = xmlDocument.CreateElement("cntc_nm");
				string cntc_nm1 = table.Name;
				if (string.IsNullOrEmpty(cntc_nm1))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.name>(this.Base.Caches[typeof(T5018MasterTable)]));
				Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(cntc_nm1), PXUIFieldAttribute.GetDisplayName<T5018MasterTable.name>(this.Base.Caches[typeof(T5018MasterTable)]));
				cntc_nm1 = cntc_nm1?.Length > 22 ? cntc_nm1.Substring(0, 22) : cntc_nm1;
				xmlNode64.InnerText = cntc_nm1;
				xmlNode63.AppendChild(xmlNode64);
				#endregion

				#region cntc_area_cd
				XmlNode xmlNode65 = xmlDocument.CreateElement("cntc_area_cd");
				string cntc_area_code = table.AreaCode;
				if (string.IsNullOrEmpty(MasterView.Current.AreaCode) || !Base.ValidAreaCode(MasterView.Current.AreaCode))
					throw new PXException(CRAReportingMessages.ContactAreaCodeRequired, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.areaCode>(this.Base.Caches[typeof(T5018MasterTable)]));
				xmlNode65.InnerText = cntc_area_code;
				xmlNode63.AppendChild(xmlNode65);
				#endregion

				#region cntc_phn_nbr
				XmlNode xmlNode66 = xmlDocument.CreateElement("cntc_phn_nbr");
				string cntc_phn_nbr = table.Phone;
				if (string.IsNullOrEmpty(MasterView.Current.Phone) || !Base.ValidPhoneNumber(MasterView.Current.Phone))
					throw new PXException(CRAReportingMessages.ContactPhoneNumberRequired, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.phone>(this.Base.Caches[typeof(T5018MasterTable)]));
				xmlNode66.InnerText = cntc_phn_nbr;
				xmlNode63.AppendChild(xmlNode66);
				#endregion

				#region cntc_extn_nbr
				XmlNode xmlNode67 = xmlDocument.CreateElement("cntc_extn_nbr");
				string cntc_extn_nbr1 = table.ExtensionNbr;
				xmlNode67.InnerText = cntc_extn_nbr1;
				if (!string.IsNullOrEmpty(cntc_extn_nbr1))
				{
					if (!Base.ValidExtentionNumber(cntc_extn_nbr1))
						throw new PXException(CRAReportingMessages.ContactExtensionNumberInvalid, PXUIFieldAttribute.GetDisplayName<T5018MasterTable.extensionNbr>(this.Base.Caches[typeof(T5018MasterTable)]));
					xmlNode63.AppendChild(xmlNode67);
				}
				#endregion

				xmlNode50.AppendChild(xmlNode63);
				#endregion

				#region PRD_END_DT
				XmlNode xmlNode68 = xmlDocument.CreateElement("PRD_END_DT");

				#region dy
				XmlNode xmlNode69 = xmlDocument.CreateElement("dy");

				DateTime dateTime = table.ToDate.Value;

				xmlNode69.InnerText = dateTime.Day.ToString();
				xmlNode68.AppendChild(xmlNode69);
				#endregion

				#region mo
				XmlNode xmlNode70 = xmlDocument.CreateElement("mo");
				xmlNode70.InnerText = dateTime.Month.ToString();
				xmlNode68.AppendChild(xmlNode70);
				#endregion

				#region yr
				XmlNode xmlNode71 = xmlDocument.CreateElement("yr");
				xmlNode71.InnerText = dateTime.Year.ToString();
				xmlNode68.AppendChild(xmlNode71);
				#endregion

				xmlNode50.AppendChild(xmlNode68);
				#endregion

				#region slp_cnt
				XmlNode xmlNode72 = xmlDocument.CreateElement("slp_cnt");
				xmlNode72.InnerText = slipcount.ToString();
				xmlNode50.AppendChild(xmlNode72);
				#endregion

				#region tot_sbctrcr_amt
				XmlNode xmlNode73 = xmlDocument.CreateElement("tot_sbctrcr_amt");
				xmlNode73.InnerText = Math.Round(subcontractorSumPayments.Value, 2).ToString("F");
				xmlNode50.AppendChild(xmlNode73);
				#endregion

				#region rpt_tcd
				XmlNode xmlNode74 = xmlDocument.CreateElement("rpt_tcd");
				xmlNode74.InnerText = table.FilingType;
				xmlNode50.AppendChild(xmlNode74);
				#endregion

				xmlElement.AppendChild(xmlNode25);
				#endregion

				xmlDocument.AppendChild(xmlElement);
				#endregion

				string text9 = DateTime.Now.ToString("MMddyy");
				string reportType = ReportType.Key;
				string text10 = "T5018-" + organization.OrganizationCD + "-" + text9 + "-R" + table.Revision + "-";
				switch (reportType)
				{
					case T5018EFileRow.reportType.Amended:
						text10 += T5018Messages.Amended;
						break;

					case T5018EFileRow.reportType.Canceled:
						text10 += T5018Messages.Canceled;
						break;

					default:
					case T5018EFileRow.reportType.Original:
						text10 += T5018Messages.Original;
						break;
				}


				if (table.OrganizationID.HasValue && !string.IsNullOrEmpty(table.Year))
				{
					FileInfo fileInfo = new FileInfo(Guid.NewGuid(), text10 + ".xml", null,
													 Encoding.UTF8.GetBytes(xmlDocument.OuterXml));

					UploadFileMaintenance fileGraph = PXGraph.CreateInstance<UploadFileMaintenance>();
					if (fileGraph.SaveFile(fileInfo, FileExistsAction.CreateVersion))
					{
						PXNoteAttribute.SetFileNotes(MasterView.Cache, table, fileInfo.UID.Value);
					}
				}
			}
			Base.Actions.PressSave();

			//to ensure that files indicator is refreshed
			foreach (var item in Base.Cancel.Press(adapter))
			{
				yield return item;
			}
		}

		#endregion

		#region Overrides and misc functions

		/// Overrides <seealso cref="CRATaxReportProcessing.SetReportRecord"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void SetReportRecord()
		{
			CRAReportFilter currentFilter = Base.ReportFilter.Current;
			//logic is applicable only when report type is T5018
			if (currentFilter?.CRAReportType != CRAReportFilter.cRAReportType.T5018) return;

			Base.Report.Cache.Clear();
			//if <NEW> - insert new CRAReport record with default values
			if (String.Equals(currentFilter.Revision, PXMessages.LocalizeNoPrefix(T5018Messages.NewValue)))
			{
				CRAReport newReportRecord = Base.Report.Cache.Insert(new CRAReport()
				{
					CRAReportType = currentFilter.CRAReportType,
					OrgBAccountID = currentFilter.OrgBAccountID,
					OrganizationID = currentFilter.OrganizationID,
					BranchID = currentFilter.BranchID,
					Year = currentFilter.Year,
					Revision = currentFilter.Revision
				}) as CRAReport;
				Base.Report.Current = newReportRecord;
			}
			//else - find T5018Master record, fill CRAReport record with falues and insert it
			else
			{
				T5018MasterTable table = MasterView.Select();
				if ( table != null)
				{
					CRAReport copyReportRecord = Base.CopyValuesByName<CRAReport, T5018MasterTable>(table, MasterView.Cache, Base.Report.Cache);
					copyReportRecord.OrgBAccountID = OrganizationMaint.FindOrganizationByID(Base, copyReportRecord.OrganizationID).BAccountID;
					skipCRAReportDefaultingOnInsert = true;
					CRAReport newReportRecord = Base.Report.Cache.Insert(copyReportRecord) as CRAReport;
					skipCRAReportDefaultingOnInsert = false;
					Base.Report.Current = newReportRecord;
				}
			}
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.SetExtensionRecord"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void SetExtensionRecord()
		{
			CRAReportFilter currentFilter = Base.ReportFilter.Current;
			//logic is applicable only when report type is T5018
			if (currentFilter?.CRAReportType != CRAReportFilter.cRAReportType.T5018) return;

			MasterView.Cache.Clear();
			//Try to find T5018Master record
			T5018MasterTable table = MasterView.Select();
			//If found - add record to updated collection
			if (table != null)
			{
				T5018MasterTable updatedTable = Base.CopyValuesByName<T5018MasterTable, CRAReport>(Base.Report.Current, Base.Report.Cache, MasterView.Cache);
				MasterView.Update(updatedTable);
			}
			//If not found - probably should not happen as this should be handled by PrepareOriginal
			else
			{

			}
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.reportDetails"/>
		[PXOverride]
		public IEnumerable reportDetails(
			Func<IEnumerable> base_reportDetails)
		{
			//logic is applicable only when report type is T5018
			if (Base.Report.Current?.CRAReportType != CRAReportFilter.cRAReportType.T5018)
			{
				foreach (var result in base_reportDetails())
					yield return result;
			}
			else
			{
				foreach (T5018EFileRow rowItem in DetailsView.Select())
				{
					CRAReportDetail detail = Base.CopyValuesByName<CRAReportDetail, T5018EFileRow>(rowItem, DetailsView.Cache, Base.ReportDetails.Cache);
					detail.CRAReportType = CRAReport.cRAReportType.T5018;
					yield return detail;
				}

				yield break;
			}
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.CheckRevisionExists(int?, int?, string, string)"/>
		[PXOverride]
		public bool CheckRevisionExists(int? craType, int? orgBAccountID, string year, string revision,
			Func<int?, int?, string, string, bool> base_CheckRevisionExists)
		{
			//logic is applicable only when report type is T5018
			if (craType != CRAReportFilter.cRAReportType.T5018)
			{
				return base_CheckRevisionExists(craType, orgBAccountID, year, revision);
			}

			int? orgId = PXAccess.GetOrganizationByBAccountID(orgBAccountID)?.OrganizationID;

			T5018MasterTable table =
				SelectFrom<T5018MasterTable>.
				Where<T5018MasterTable.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.
				And<T5018MasterTable.year.IsEqual<T5018MasterTable.year.AsOptional>>
				.And<T5018MasterTable.revision.IsEqual<T5018MasterTable.revision.AsOptional>>>.
				View.Select(Base, orgId, year, revision);

			return !String.IsNullOrEmpty(table?.Revision);
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.DeleteAndPersistCurrentRecord"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void DeleteAndPersistCurrentRecord()
		{
			CRAReportFilter currentFilter = Base.ReportFilter.Current;
			//logic is applicable only when report type is T5018
			if (currentFilter?.CRAReportType != CRAReportFilter.cRAReportType.T5018) return;

			T5018MasterTable currentRecord = MasterView.Select();
			if (currentRecord != null)
			{
				MasterView.Cache.Delete(currentRecord);
			}

			MasterView.Cache.Persist(PXDBOperation.Delete);
			DetailsView.Cache.Persist(PXDBOperation.Delete);
			Transactions.Cache.Persist(PXDBOperation.Delete);

			MasterView.Cache.Clear();
			DetailsView.Cache.Clear();
			Transactions.Cache.Clear();
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.viewDocument(PXAdapter)"/>
		[PXOverride]
		public IEnumerable viewDocument(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_viewDocument)
		{
			CRAReportFilter currentFilter = Base.ReportFilter.Current;
			//logic is applicable only when report type is T5018
			if (currentFilter?.CRAReportType != CRAReportFilter.cRAReportType.T5018) return base_viewDocument (adapter);

			if (Base.ReportDetails.Current != null)
			{
				CRAReportDetail currentDetail = Base.ReportDetails.Current;

				Organization organization = OrganizationMaint.FindOrganizationByID(Base, currentDetail.OrganizationID);

				string revision = currentDetail.Revision;

				if (organization != null && !String.IsNullOrEmpty(revision))
				{
					if (currentDetail.ReportType == T5018EFileRow.reportType.Canceled)
					{
						var previousSubmission =
							SelectFrom<T5018EFileRow>.
								Where<T5018EFileRow.organizationID.IsEqual<T5018MasterTable.organizationID.AsOptional>.
									And<T5018EFileRow.year.IsEqual<T5018MasterTable.year.AsOptional>>.
									And<T5018EFileRow.reportType.IsNotEqual<T5018EFileRow.reportType.canceled>>.
									And<T5018EFileRow.revision.IsLess<T5018MasterTable.revision.AsOptional>>>.
							OrderBy<T5018EFileRow.revision.Desc>.View.ReadOnly.
							Select(Base, organization.OrganizationID, currentDetail.Year, currentDetail.Revision).TopFirst;

						revision = previousSubmission?.Revision;
					}

					throw new PXRedirectByScreenIDException("AP407600", PXBaseRedirectException.WindowMode.New, true,
						new { AcctCD = organization.OrganizationCD.TrimEnd(), Year = currentDetail.Year, revision, VAcctCD = currentDetail.VAcctCD.TrimEnd() });
				}

			}

			return adapter.Get();
		}

		private int? GetReportingYearType(int? OrganizationID)
		{
			CanadianOrganizationSettings CanOrganizationSettings = CanadianOrganizationSettings.PK.Find(Base, OrganizationID);
			return CanOrganizationSettings?.T5018ReportingYear;
		}

		private string GetAreaCode(string phoneNo)
		{
			Match phoneMatch = GetPhoneNumberMatch(phoneNo);
			string result = phoneMatch?.Groups[1].Value.Replace("(", "").Replace(")", "");
			return result;
		}

		private string GetPhoneNumber(string phoneNo)
		{
			Match phoneMatch = GetPhoneNumberMatch(phoneNo);
			string result;
			if (phoneMatch != null && phoneMatch.Success)
			{
				result = phoneMatch.Groups[2].Value.Contains("-") ? phoneMatch.Groups[2].Value : phoneMatch.Groups[2].Value.Substring(0, 3) + "-" + phoneMatch.Groups[2].Value.Substring(3);
			}
			else
			{
				result = "";
			}
			return result;
		}

		private string GetExtensionNumber(string phoneNo)
		{
			Match phoneMatch = GetPhoneNumberMatch(phoneNo);
			string result;
			if (phoneMatch != null && phoneMatch.Success)
				result = phoneMatch.Groups[3].Value;
			else
				result = "";

			return result;
		}

		private Match GetPhoneNumberMatch(string phoneNo)
		{
			if (phoneNo == null) return null;
			string phonePattern = @"^\+?1?\(?(\d{3})\)?[\s\-]?(\d{3}[\s\-]?\d{4})(.*)$";
			Regex phoneRegex = new Regex(phonePattern);
			return phoneRegex.Match(phoneNo);
		}
		#endregion
	}
}
