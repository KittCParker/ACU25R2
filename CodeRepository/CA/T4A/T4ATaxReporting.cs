using System;
using System.Collections;
using System.Text.RegularExpressions;
using PX.Objects.Localizations.CA.Messages;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.GL.DAC;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using System.Linq;
using PX.Common;
using PX.SM;
using System.Xml;
using System.Globalization;
using System.Collections.Generic;
using System.Text;
using PX.Objects.PR;
using PX.Data.BQL;
using static PX.Data.BQL.BqlPlaceholder;
using P = PX.Data.BQL.P;
using PX.Common.Extensions;


namespace PX.Objects.Localizations.CA
{
	public class T4ATaxReporting : PXGraphExtension<CRATaxReportProcessing>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		#region Views and Actions

		public PXAction<CRAReportFilter> PrepareOriginalT4A;

		public PXAction<CRAReportFilter> PrepareAmendmentT4A;

		public PXAction<CRAReportFilter> Download;

		public PXAction<CRAReportFilter> DownloadCancel;

		public PXAction<CRAReportFilter> PrintEmailT4ASlips;

		public PXSetup<APSetup> APSetup;

		public SelectFrom<T4AMasterTable>.
			Where<T4AMasterTable.orgBAccountID.IsEqual<CRAReportFilter.orgBAccountID.FromCurrent>.
			And<T4AMasterTable.year.IsEqual<CRAReportFilter.year.FromCurrent>>.
			And<T4AMasterTable.revision.IsEqual<CRAReportFilter.revision.FromCurrent>>>.
			View MasterView;

		public SelectFrom<T4AEFileRow>.View DetailsView;

		#endregion

		#region Filter events
		protected virtual void _(Events.RowSelected<CRAReportFilter> e)
		{
			CRAReportFilter row = e.Row;
			if (row == null) return;

			bool T4ATypeSelected = row.CRAReportType == CRAReportFilter.cRAReportType.T4A;
			bool revisionSelected = row.Year != null && row.Revision != null;
			bool newRevision = String.Equals(row.Revision, PXMessages.LocalizeNoPrefix(T4AMessages.NewValue));
			
			T4AMasterTable res = 
				SelectFrom<T4AMasterTable>.
					Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>.
						And<T4AMasterTable.year.IsEqual<T4AMasterTable.year.AsOptional>>.
						And<T4AMasterTable.revision.IsEqual<T4AMasterTable.revision.AsOptional>>>.
					View.Select(Base, row.OrgBAccountID, row.Year, 1);
			bool canPrintEmailT4ASlips = (res?.RevisionSubmitted == true);

			PrepareOriginalT4A.SetVisible(revisionSelected && T4ATypeSelected && newRevision);
			PrepareOriginalT4A.SetEnabled(revisionSelected && T4ATypeSelected && newRevision);
			PrepareAmendmentT4A.SetVisible(revisionSelected && T4ATypeSelected && !newRevision);
			PrepareAmendmentT4A.SetEnabled(revisionSelected && T4ATypeSelected && !newRevision);
			Download.SetVisible(revisionSelected && T4ATypeSelected && !newRevision);
			Download.SetEnabled(revisionSelected && T4ATypeSelected && !newRevision);
			PrintEmailT4ASlips.SetVisible(T4ATypeSelected && canPrintEmailT4ASlips);
			PrintEmailT4ASlips.SetEnabled(T4ATypeSelected && canPrintEmailT4ASlips);

			T4AMasterTable masterTable = MasterView.Select();
			DownloadCancel.SetVisible(revisionSelected && T4ATypeSelected && !newRevision && !string.IsNullOrEmpty(masterTable?.XmlCanceled));
			DownloadCancel.SetEnabled(revisionSelected && T4ATypeSelected && !newRevision && !string.IsNullOrEmpty(masterTable?.XmlCanceled));
			PXUIFieldAttribute.SetVisible<CRAReportDetail.organizationName>(this.Base.ReportDetails.Cache, null, !T4ATypeSelected);
			PXUIFieldAttribute.SetVisible<CRAReportDetail.totalServiceAmount>(this.Base.ReportDetails.Cache, null, !T4ATypeSelected);
			PXUIFieldAttribute.SetVisible<CRAReportDetail.taxRegistrationID>(this.Base.ReportDetails.Cache, null, !T4ATypeSelected);
			PXUIFieldAttribute.SetVisible<CRAReportDetail.programNumber>(this.Base.ReportDetails.Cache, null, T4ATypeSelected);
			PXUIFieldAttribute.SetVisible<CRAReportDetail.sIN>(this.Base.ReportDetails.Cache, null, T4ATypeSelected);
			PXUIFieldAttribute.SetVisible<CRAReportDetail.t4ABox>(this.Base.ReportDetails.Cache, null, T4ATypeSelected);
		}

		protected void _(Events.FieldDefaulting<CRAReportFilter.year> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;
			//logic is applicable only when report type is T4A
			if (row.CRAReportType != CRAReportFilter.cRAReportType.T4A) return;

			e.NewValue = Base.Accessinfo.BusinessDate.Value.AddYears(-1).Year.ToString();
			e.Cancel = true;
		}

		protected void _(Events.FieldDefaulting<CRAReportFilter.revision> e)
		{
			CRAReportFilter row = e.Row as CRAReportFilter;
			if (row == null) return;

			//logic is applicable only when report type is T4A
			if (row.CRAReportType != CRAReportFilter.cRAReportType.T4A) return;

			if (string.IsNullOrEmpty(row.Year as string))
			{
				e.NewValue = null;
			}
			else
			{
				string latestRevision =
					SelectFrom<T4AMasterTable>.
						Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>.
						And<T4AMasterTable.year.IsEqual<T4AMasterTable.year.AsOptional>>>.
						OrderBy<T4AMasterTable.createdDateTime.Desc>.
					View.ReadOnly.Select(Base, new object[] { row.OrgBAccountID, row.Year }).TopFirst?.Revision;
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
			if (row.CRAReportType != CRAReportFilter.cRAReportType.T4A) return;

			//filingType
			T4AMasterTable table =
				SelectFrom<T4AMasterTable>.
				Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>.
				And<T4AMasterTable.year.IsEqual<T4AMasterTable.year.AsOptional>>>.
				View.Select(Base, row.OrgBAccountID, row.Year);

			e.Cache.SetValue<CRAReport.filingType>(row, table == null ? T4AMasterTable.filingType.Original : T4AMasterTable.filingType.Amendment);

			//thresholdAmount
			APSetup setup = Base.APSetup.Select();
			CanadianAPSetup setupExt = Base.APSetup.Cache.GetExtension<CanadianAPSetup>(setup);
			if (setupExt != null)
			{
				e.Cache.SetValue<CRAReport.thresholdAmount>(row, setupExt.T4AThresholdAmount);
			}

			//from date and to date
			int year;
			bool yearParsed = Int32.TryParse(row.Year, out year);
			e.Cache.SetValue<CRAReport.fromDate>(row, yearParsed ? new DateTime?(new DateTime(year, 1, 1)) : null);
			e.Cache.SetValue<CRAReport.toDate>(row, yearParsed ? new DateTime?(new DateTime(year, 12, 31)) : null);

			CanadianOrganizationSettings CanOrganizationSettings = CanadianOrganizationSettings.PK.Find(Base, row.OrganizationID);
			PRTaxReportingAccount pRTaxReportingAccount = PRTaxReportingAccount.PK.Find(Base, row.OrgBAccountID);

			//programNumber
			e.Cache.SetValue<CRAReport.programNumber>(row, pRTaxReportingAccount?.CRAPayrollAccountNumber);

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

		#region Actions

		[PXButton]
		[PXUIField(DisplayName = "Prepare Report")]
		public virtual IEnumerable prepareOriginalT4A(PXAdapter adapter)
		{
			CRAReportFilter filter = Base.ReportFilter.Current;
			CRAReport report = Base.Report.Current;

			T4AMasterTable table = Base.CopyValuesByName<T4AMasterTable, CRAReport>(report, Base.Report.Cache, MasterView.Cache);

			T4AHistory history = SelectFrom<T4AHistory>.
						Where<T4AHistory.year.IsEqual<CRAReport.year.AsOptional>.
						And<T4AHistory.revision.IsEqual<T4AHistory.revision.AsOptional>.
						And<Where<T4AHistory.branchID, Inside<CRAReport.orgBAccountID.AsOptional>>>>>.
						OrderBy<T4AHistory.vendorID.Asc>.View.Select(this.Base, new object[] { report.Year, 0, report.OrgBAccountID });

			if (history == null)
			{
				throw new PXException(T4AMessages.NoNewRows);
			}

			PXLongOperation.StartOperation(this.Base, delegate
			{
				CRATaxReportProcessing graph = PXGraph.CreateInstance<CRATaxReportProcessing>();
				graph.ReportFilter.Current = filter;
				graph.Report.Current = report;
				T4ATaxReporting extension = graph.GetExtension<T4ATaxReporting>();
				extension.Prepare(report, table);
			});

			yield return filter;
		}

		[PXButton]
		[PXUIField(DisplayName = "Amend Report")]
		public virtual IEnumerable prepareAmendmentT4A(PXAdapter adapter)
		{
			Base.Actions.PressSave();

			CRAReportFilter filter = Base.ReportFilter.Current;
			CRAReport report = Base.Report.Current;

			T4AMasterTable lastRevision = SelectFrom<T4AMasterTable>.
				Where<T4AMasterTable.orgBAccountID.IsEqual<CRAReport.orgBAccountID.FromCurrent>.
				And<T4AMasterTable.year.IsEqual<CRAReport.year.FromCurrent>>>.
				OrderBy<T4AMasterTable.createdDateTime.Desc>.View.ReadOnly.Select(this.Base).TopFirst;

			if (lastRevision == null || !lastRevision.RevisionSubmitted.HasValue || !lastRevision.RevisionSubmitted.Value)
				throw new PXException(T4AMessages.NoPreviousSubmissions);

			T4AMasterTable table = Base.CopyValuesByName<T4AMasterTable, CRAReport>(report, Base.Report.Cache, MasterView.Cache);
			table.Revision = PXMessages.LocalizeNoPrefix(T4AMessages.NewValue);
			table.RevisionSubmitted = false;
			table.NoteID = null;

			var modifiedHistory = SelectFrom<T4AHistory>
				.LeftJoin<T4AHistoryLatestAmount>
					.On<T4AHistoryLatestAmount.branchID.IsEqual<T4AHistory.branchID>
					.And<T4AHistoryLatestAmount.vendorID.IsEqual<T4AHistory.vendorID>>
					.And<T4AHistoryLatestAmount.year.IsEqual<T4AHistory.year>>
					.And<T4AHistoryLatestAmount.boxNbr.IsEqual<T4AHistory.boxNbr>>>
				.Where<T4AHistory.year.IsEqual<CRAReport.year.AsOptional>
					.And<T4AHistory.revision.IsEqual<T4AHistory.revision.AsOptional>
					.And<T4AHistory.histAmt.IsNotEqual<T4AHistoryLatestAmount.histAmt>.Or<T4AHistoryLatestAmount.histAmt.IsNull>>
					.And<Where<T4AHistory.branchID, Inside<CRAReport.orgBAccountID.AsOptional>>>>>.
				OrderBy<T4AHistory.vendorID.Asc>.View.Select(this.Base, new object[] { table.Year, 0, table.OrgBAccountID });

			bool hasNewRows = modifiedHistory.Any();

			if (!hasNewRows)
			{
				throw new PXException(T4AMessages.NoNewRows);
			}

			PXLongOperation.StartOperation(this.Base, delegate
			{
				CRATaxReportProcessing graph = PXGraph.CreateInstance<CRATaxReportProcessing>();
				T4ATaxReporting extension = graph.GetExtension<T4ATaxReporting>();
				graph.ReportFilter.Current = filter;
				graph.Report.Current = report;
				extension.MasterView.Current = lastRevision;
				extension.Prepare(report, table, true);
			});

			yield return filter;
		}

		private void Prepare(CRAReport report, T4AMasterTable table, bool amendment = false)
		{
			using (var ts = new PXTransactionScope())
			{
				//the only plase where master table should be inserted
				table = MasterView.Insert(table);
				var latestRevision = SelectFrom<T4AMasterTable>.
									Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>.
									And<T4AMasterTable.year.IsEqual<T4AMasterTable.year.AsOptional>>>.
									Order<By<T4AMasterTable.createdDateTime.Desc>>.View.ReadOnly.Select(Base, new object[] { table.OrgBAccountID, table.Year })?.TopFirst;

				string revision = "";

				if (String.IsNullOrEmpty(latestRevision?.Revision))
					revision = "0";
				else
					revision = latestRevision.Revision;

				table.Revision = revision = (Int32.Parse(revision) + 1).ToString();
				MasterView.Cache.Normalize();

				if (!amendment)
				{
					table.SubmissionNo = Base.CreateSubmissionNumber(report, revision);
					var history = SelectFrom<T4AHistory>.
						Where<T4AHistory.year.IsEqual<CRAReport.year.AsOptional>.
						And<T4AHistory.revision.IsEqual<T4AHistory.revision.AsOptional>.
						And<Where<T4AHistory.branchID, Inside<CRAReport.orgBAccountID.AsOptional>>>>>.
						OrderBy<T4AHistory.vendorID.Asc>.View.Select(this.Base, new object[] { report.Year, 0, table.OrgBAccountID });

					Dictionary<int, decimal> current = new Dictionary<int, decimal>();

					foreach (PXResult<T4AHistory> res in history)
					{
						T4AHistory hist = res;
						decimal val = 0;
						if (current.TryGetValue(hist.VendorID.Value, out val))
							current[hist.VendorID.Value] = val + hist.HistAmt.Value;
						else
							current.Add(hist.VendorID.Value, hist.HistAmt.Value);
					}

					if (!current.Any(hist => hist.Value >= report.ThresholdAmount))
					{
						CRAHelper.SetProcessingSlot(report);
						throw new PXException(T4AMessages.NoNewRows);
					}

					this.SetXmlData(this.Base, table, history.Where(hist => current[(hist[0] as T4AHistory).VendorID.Value] >= report.ThresholdAmount).ToList());

					foreach (var hist in history.Where(hist => current[(hist[0] as T4AHistory).VendorID.Value] >= report.ThresholdAmount))
					{
						InsertIntoT4AHistory((T4AHistory)hist[0], revision, table);
					}
				}
				// Is an amendment/cancellation
				else
				{
					CRAReportFilter filter = Base.ReportFilter.Current;

					var history = SelectFrom<T4AHistory>
						.LeftJoin<T4AHistoryLatestAmount>
							.On<T4AHistoryLatestAmount.branchID.IsEqual<T4AHistory.branchID>
							.And<T4AHistoryLatestAmount.vendorID.IsEqual<T4AHistory.vendorID>>
							.And<T4AHistoryLatestAmount.year.IsEqual<T4AHistory.year>>
							.And<T4AHistoryLatestAmount.boxNbr.IsEqual<T4AHistory.boxNbr>>>
						.Where<T4AHistory.year.IsEqual<CRAReport.year.AsOptional>
							.And<T4AHistory.revision.IsEqual<T4AHistory.revision.AsOptional>
							.And<Where<T4AHistory.branchID, Inside<CRAReport.orgBAccountID.AsOptional>>>>>.
						OrderBy<T4AHistory.vendorID.Asc>.View.Select(this.Base, new object[] { table.Year, 0, table.OrgBAccountID });

					List<PXResult<T4AHistory>> amendments = new List<PXResult<T4AHistory>>();
					List<PXResult<T4AHistory>> cancellations = new List<PXResult<T4AHistory>>();
					List<PXResult<T4AHistory>> cancellationsForHist = new List<PXResult<T4AHistory>>();

					Dictionary<int, decimal> current = new Dictionary<int, decimal>();
					Dictionary<int, decimal> prevYears = new Dictionary<int, decimal>();

					foreach (PXResult<T4AHistory, T4AHistoryLatestAmount> res in history)
					{
						T4AHistory hist = res;
						T4AHistoryLatestAmount prevhist = res;
						decimal val = 0;
						if (current.TryGetValue(hist.VendorID.Value, out val))
						{
							current[hist.VendorID.Value] = val + hist.HistAmt.Value;
							prevYears[hist.VendorID.Value] += prevhist.HistAmt.HasValue() ? prevhist.HistAmt.Value : 0;
						}
						else
						{
							current.Add(hist.VendorID.Value, hist.HistAmt.Value);
							prevYears.Add(hist.VendorID.Value, prevhist.HistAmt.HasValue() ? prevhist.HistAmt.Value : 0);
						}
					}

					foreach (PXResult<T4AHistory, T4AHistoryLatestAmount> res in history)
					{
						T4AHistory hist = res;
						T4AHistoryLatestAmount prevhist = res;

						if (prevhist?.BranchID == null && current[hist.VendorID.Value] >= report.ThresholdAmount)
							amendments.Add(res);
						if (prevhist?.BranchID == null)
							continue;
						if (current[hist.VendorID.Value] != prevYears[hist.VendorID.Value])
						{
							if (current[hist.VendorID.Value] < report.ThresholdAmount)
							{
								//record with latest actual amount to be inserted into T4AHistory
								cancellationsForHist.Add(res);

								PXCache<T4AHistory> histCache = Base.Caches[typeof(T4AHistory)] as PXCache<T4AHistory>;
								PXCache<T4AHistoryLatestAmount> latesHistCache = Base.Caches[typeof(T4AHistoryLatestAmount)] as PXCache<T4AHistoryLatestAmount>;
								T4AHistory histToCancel = Base.CopyValuesByName<T4AHistory, T4AHistoryLatestAmount>(prevhist, latesHistCache, histCache);
								cancellations.Add(new PXResult<T4AHistory>(histToCancel));
							}
							else
								amendments.Add(res);
						}
					}

					if (!amendments.Any() && !cancellations.Any())
					{
						CRAHelper.SetProcessingSlot(report);
						throw new PXException(T4AMessages.NoNewRows);
					}

					this.SetXmlData(this.Base, table, amendments, T4AEFileRow.reportType.Amended);
					if (cancellations.Count > 0)
						this.SetXmlData(this.Base, table, cancellations, T4AEFileRow.reportType.Canceled);

					foreach (var row in amendments)
					{
						InsertIntoT4AHistory(row, revision, table);
					}

					//In the report for cancellation we show amount from previous submission with type "Cancellation"
					//But we still should put latest amount into T4AHistory table for the rest of logic to work properly
					if (cancellationsForHist.Count > 0)
					{
						foreach (var row in cancellationsForHist)
						{
							InsertIntoT4AHistory(row, revision, table);
						}
					}
				}

				this.MasterView.Cache.Persist(PXDBOperation.Insert);
				this.Base.Caches[typeof(T4AHistoryDetails)].Persist(PXDBOperation.Insert);
				ts.Complete();

				report.Revision = revision;
				CRAHelper.SetProcessingSlot(report);
			}
		}

		[PXButton(CommitChanges = true)]
		[PXUIField(DisplayName = T4AMessages.DownloadButton)]
		public IEnumerable download(PXAdapter adapter)
		{
			Base.Actions.PressSave();
			CRAReportFilter filter = Base.ReportFilter.Current;
			T4AMasterTable table = MasterView.Select();
			BAccount baccount = BAccount.PK.Find(this.Base, table.OrgBAccountID);
			string fileName = "T4A-" + baccount.AcctCD + '-' + DateTime.Now.ToString("MMddyy") + "-R" + table.Revision + '-';

			XmlDocument doc = new XmlDocument();
			doc.LoadXml(table.XmlData);
			foreach (XmlNode node in doc.SelectNodes("//" + T4ASlip))
			{
				node.RemoveChild(node.SelectSingleNode("//" + T4AEFileRow.vAcctCD.XML));
				node.RemoveChild(node.SelectSingleNode("//" + T4AEFileRow.vendorName.XML));
				node.RemoveChild(node.SelectSingleNode("//" + T4AEFileRow.amount.XML));
				node.RemoveChild(node.SelectSingleNode("//" + T4AEFileRow.t4ABox.XML));
			}

			string basefileName = fileName + table.FilingType;

			FileInfo fileInfo = new FileInfo(Guid.NewGuid(), basefileName + ".xml", null,
													 Encoding.UTF8.GetBytes(doc.OuterXml));

			throw new PXRedirectToFileException(fileInfo, forceDownload: true);
		}

		[PXButton(CommitChanges = true)]
		[PXUIField(DisplayName = T4AMessages.DownloadCancelButton)]
		public IEnumerable downloadCancel(PXAdapter adapter)
		{
			Base.Actions.PressSave();
			CRAReportFilter filter = Base.ReportFilter.Current;
			T4AMasterTable table = MasterView.Select();

			if (string.IsNullOrEmpty(table.XmlCanceled))
				throw new PXException(T4AMessages.NoCancelData);

			BAccount baccount = BAccount.PK.Find(this.Base, table.OrgBAccountID);
			string fileName = "T4A-" + baccount.AcctCD + '-' + DateTime.Now.ToString("MMddyy") + "-R" + table.Revision + '-';

			XmlDocument doc = new XmlDocument();
			doc.LoadXml(table.XmlCanceled);

			foreach (XmlNode node in doc.SelectNodes("//" + T4ASlip))
			{
				node.RemoveChild(node.SelectSingleNode("//" + T4AEFileRow.vAcctCD.XML));
				node.RemoveChild(node.SelectSingleNode("//" + T4AEFileRow.vendorName.XML));
				node.RemoveChild(node.SelectSingleNode("//" + T4AEFileRow.amount.XML));
				node.RemoveChild(node.SelectSingleNode("//" + T4AEFileRow.t4ABox.XML));
			}

			string cancelfileName = fileName + T4AMasterTable.filingType.Cancellation;
			FileInfo cancelfileInfo = new FileInfo(Guid.NewGuid(), cancelfileName + ".xml", null,
												 Encoding.UTF8.GetBytes(doc.OuterXml));

			throw new PXRedirectToFileException(cancelfileInfo, forceDownload: true);
		}

		[PXButton(CommitChanges = true)]
		[PXUIField(DisplayName = T4AMessages.PrintEmailT4ASlips)]
		public IEnumerable printEmailT4ASlips(PXAdapter adapter)
		{
			CRAReportFilter filter = Base.ReportFilter.Current;
			T4ASlipsPrepare graph = PXGraph.CreateInstance<T4ASlipsPrepare>();
			T4ASlipFilter slipFilter = graph.Filter.Current;
			slipFilter.OrgBAccountID = filter.OrgBAccountID;
			slipFilter.Year = filter.Year;
			graph.Filter.Update(slipFilter);
			throw new PXRedirectRequiredException(graph, false, T4AMessages.PrintEmailT4ASlips);
		}

		#endregion

		#region Overrides and misc functions
		public virtual void DeleteOrReplaceNode(XmlNode node, string xpath, string content)
		{
			var child = node.SelectSingleNode("descendant::" + xpath);
			if (string.IsNullOrEmpty(content) && child != null)
				child.ParentNode.RemoveChild(child);
			else
			{
				if (child != null)
					child.InnerText = content;
				else
					node.AppendChild(CreateAndInsertXMLContents(node.OwnerDocument, xpath, content));
			}

		}

		public virtual string SetReportingFields(string xml, T4AMasterTable updatedTable)
		{
			XmlDocument doc = new XmlDocument();
			doc.LoadXml(xml);
			foreach (XmlNode node in doc.SelectNodes("descendant::" + T4AMasterTable.programNumber.XML))
			{
				if (string.IsNullOrEmpty(updatedTable.ProgramNumber))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.programNumber>(this.Base.Caches[typeof(T4AMasterTable)]));
				node.InnerText = updatedTable.ProgramNumber;
			}

			foreach (XmlNode node in doc.SelectNodes("descendant::" + T4AMasterTable.transmitterNumber.bn15))
			{
				if (string.IsNullOrEmpty(updatedTable.TransmitterNumber)) throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.programNumber>(this.Base.Caches[typeof(T4AMasterTable)]));
				node.InnerText = updatedTable.TransmitterNumber;
			}

			foreach (XmlNode node in doc.SelectNodes("//" + TransmitterCountryCode))
			{
				if (string.IsNullOrEmpty(updatedTable.Country) || !Base.ValidCountryCode(updatedTable.Country))
					throw new PXException(CRAReportingMessages.CountryCodeInvalid, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.country>(this.Base.Caches[typeof(T4AMasterTable)]));
				node.InnerText = updatedTable.Country;
			}

			foreach (XmlNode node in doc.SelectNodes("//" + PayerAddress + "|//" + TransmitterAddress))
			{
				Base.IsNotCompliant(Base.IllegalAddressCharacters(updatedTable.AddressLine1), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.addressLine1>(this.Base.Caches[typeof(T4AMasterTable)]));
				Base.IsNotCompliant(Base.IllegalAddressCharacters(updatedTable.AddressLine2), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.addressLine2>(this.Base.Caches[typeof(T4AMasterTable)]));
				string concatTranAddr = updatedTable.AddressLine1?.TrimEnd() + " " + updatedTable?.AddressLine2?.TrimEnd();

				string addr_ln1_txt = concatTranAddr.Length > 30 ? concatTranAddr.Substring(0, 30) : concatTranAddr;
				DeleteOrReplaceNode(node, T4AMasterTable.addressLine1.XML, addr_ln1_txt.TrimEnd());
				if (concatTranAddr.Length > 30)
				{
					string addr_ln2_txt = concatTranAddr.Length > 60 ? concatTranAddr.Substring(30, 30).TrimEnd() : concatTranAddr.Substring(30).TrimEnd();
					if (Base.ValidLineTwo(addr_ln2_txt))
						DeleteOrReplaceNode(node, T4AMasterTable.addressLine2.XML, addr_ln2_txt);
					else
						DeleteOrReplaceNode(node, T4AMasterTable.addressLine2.XML, "");
				}
				else
					DeleteOrReplaceNode(node, T4AMasterTable.addressLine2.XML, "");


				string cty_nm2 = updatedTable.City?.Length > 28 ? updatedTable.City?.Substring(0, 28) : updatedTable.City;
				Base.IsNotCompliant(Base.IllegalAddressCharacters(cty_nm2), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.city>(this.Base.Caches[typeof(T4AMasterTable)]));
				DeleteOrReplaceNode(node, T4AMasterTable.city.XML, cty_nm2);

				string prov_cd = updatedTable.Province?.ToUpper();

				if (!string.IsNullOrEmpty(prov_cd))
				{
					prov_cd = Base.CheckAndReturnValidState(updatedTable.Province, updatedTable.Country);
					DeleteOrReplaceNode(node, T4AMasterTable.province.XML, prov_cd);
				}
				else
					DeleteOrReplaceNode(node, T4AMasterTable.province.XML, "");

				string cntry_cd = updatedTable.Country?.ToUpper();
				if (!string.IsNullOrEmpty(cntry_cd))
					if (!Base.ValidCountryCode(cntry_cd))
						throw new PXException(CRAReportingMessages.CountryCodeInvalid, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.country>(this.Base.Caches[typeof(T4AMasterTable)]));
					else
						DeleteOrReplaceNode(node, T4AMasterTable.country.XML, cntry_cd);
				else
					DeleteOrReplaceNode(node, T4AMasterTable.country.XML, "");

				string pstl_cd;
				if (!string.IsNullOrEmpty(updatedTable.PostalCode))
				{
					pstl_cd = updatedTable.PostalCode;
					Base.CheckValidPostalCode(pstl_cd, updatedTable.Country);
					pstl_cd = pstl_cd.Length > 10 ? pstl_cd.Substring(0, 10) : pstl_cd;
					DeleteOrReplaceNode(node, T4AMasterTable.postalCode.XML, pstl_cd);
				}
				else
					DeleteOrReplaceNode(node, T4AMasterTable.postalCode.XML, "");
			}

			foreach (XmlNode node in doc.SelectNodes("descendant::" + T4AMasterTable.language.XML))
				node.InnerText = updatedTable.Language;

			foreach (XmlNode node in doc.SelectNodes("//" + ContactInfo))
			{
				string cntc_nm = updatedTable.Name;
				if (string.IsNullOrEmpty(cntc_nm))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.name>(this.Base.Caches[typeof(T4AMasterTable)]));
				Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(cntc_nm), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.name>(this.Base.Caches[typeof(T4AMasterTable)]));
				cntc_nm = cntc_nm?.Length > 22 ? cntc_nm.Substring(0, 22) : cntc_nm;
				DeleteOrReplaceNode(node, T4AMasterTable.name.XML, cntc_nm);

				string cntc_area_code = updatedTable.AreaCode;
				if (string.IsNullOrEmpty(cntc_area_code) || !Base.ValidAreaCode(cntc_area_code))
					throw new PXException(CRAReportingMessages.ContactAreaCodeRequired, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.areaCode>(this.Base.Caches[typeof(T4AMasterTable)]));
				DeleteOrReplaceNode(node, T4AMasterTable.areaCode.XML, cntc_area_code);

				string cntc_phn_nbr = updatedTable.Phone;
				if (string.IsNullOrEmpty(cntc_phn_nbr) || !Base.ValidPhoneNumber(cntc_phn_nbr))
					throw new PXException(CRAReportingMessages.ContactPhoneNumberRequired, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.phone>(this.Base.Caches[typeof(T4AMasterTable)]));
				DeleteOrReplaceNode(node, T4AMasterTable.phone.XML, cntc_phn_nbr);

				string cntc_extn_nbr = updatedTable.ExtensionNbr;
				if (!string.IsNullOrEmpty(cntc_extn_nbr))
				{
					if (!Base.ValidExtentionNumber(cntc_extn_nbr))
						throw new PXException(CRAReportingMessages.ContactExtensionNumberInvalid, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.extensionNbr>(this.Base.Caches[typeof(T4AMasterTable)]));
					DeleteOrReplaceNode(node, T4AMasterTable.extensionNbr.XML, cntc_extn_nbr);
				}
				else
					DeleteOrReplaceNode(node, T4AMasterTable.extensionNbr.XML, "");

				if (string.IsNullOrEmpty(updatedTable.Email))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.email>(this.Base.Caches[typeof(T4AMasterTable)]));
				DeleteOrReplaceNode(node, T4AMasterTable.email.XML, updatedTable.Email);

				DeleteOrReplaceNode( node, T4AMasterTable.secondEmail.XML, updatedTable.SecondEmail);
			}

			foreach (XmlNode node in doc.SelectNodes("//" + TransmitterName))
			{
				string transName = updatedTable.AcctName.Length > 35 ? updatedTable.AcctName.Substring(0, 35) : updatedTable.AcctName;
				Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(transName), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.acctName>(this.Base.Caches[typeof(T4AMasterTable)]));
				DeleteOrReplaceNode(node, T4AMasterTable.acctName.XML1, transName);
			}

			string name1 = updatedTable.AcctName.Length > 30 ? updatedTable.AcctName.Substring(0, 29) : updatedTable.AcctName;
			string name2 = updatedTable.AcctName.Length > 30 ? updatedTable.AcctName.Substring(30) : "";
			foreach (XmlNode node in doc.SelectNodes("//" + PayerName))
			{
				string acctName = updatedTable.AcctName;
				if (string.IsNullOrEmpty(acctName))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.acctName>(this.Base.Caches[typeof(T4AMasterTable)]));
				Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(acctName), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.acctName>(this.Base.Caches[typeof(T4AMasterTable)]));
				string l1_nm = acctName.Length > 30 ? acctName.Substring(0, 30) : acctName;
				DeleteOrReplaceNode(node, T4AMasterTable.acctName.XML1, l1_nm);

				if (acctName?.Length > 30)
				{
					string l2_nm = acctName.Length > 60 ? acctName.Substring(30, 30) : acctName.Substring(30);
					DeleteOrReplaceNode(node, T4AMasterTable.acctName.XML2, l2_nm);

					if (acctName?.Length > 60)
					{
						string l3_nm = acctName.Length > 90 ? acctName.Substring(60, 30) : acctName.Substring(60);
						DeleteOrReplaceNode(node, T4AMasterTable.acctName.XML3, l3_nm);
					}
					else
						DeleteOrReplaceNode(node, T4AMasterTable.acctName.XML3, "");
				}
				else
				{
					DeleteOrReplaceNode(node, T4AMasterTable.acctName.XML2, "");
					DeleteOrReplaceNode(node, T4AMasterTable.acctName.XML3, "");
				}
			}
			return doc.OuterXml;
		}

		public virtual void GetReportingFields(T4AMasterTable table)
		{
			XmlDocument doc = new XmlDocument();
			doc.LoadXml(table.XmlData);
			table.AddressLine1 = doc.SelectSingleNode("//" + PayerAddress + '/' + T4AMasterTable.addressLine1.XML)?.InnerText;
			table.AddressLine2 = doc.SelectSingleNode("//" + PayerAddress + '/' + T4AMasterTable.addressLine2.XML)?.InnerText;
			table.City = doc.SelectSingleNode("//" + PayerAddress + '/' + T4AMasterTable.city.XML)?.InnerText;
			table.Province = doc.SelectSingleNode("//" + PayerAddress + '/' + T4AMasterTable.province.XML)?.InnerText;
			table.Country = doc.SelectSingleNode("//" + PayerAddress + '/' + T4AMasterTable.country.XML)?.InnerText;
			table.PostalCode = doc.SelectSingleNode("//" + PayerAddress + '/' + T4AMasterTable.postalCode.XML)?.InnerText;
			table.AcctName = doc.SelectSingleNode("//" + PayerName + '/' + T4AMasterTable.acctName.XML1)?.InnerText +
				doc.SelectSingleNode("//" + PayerName + '/' + T4AMasterTable.acctName.XML2)?.InnerText;
			table.Language = doc.SelectSingleNode('/' + Submission + '/' + T619 + '/' + T4AMasterTable.language.XML)?.InnerText;
			table.FilingType = doc.SelectSingleNode("//" + T4ASummary + '/' + T4AMasterTable.filingType.XML)?.InnerText;
			table.SubmissionNo = doc.SelectSingleNode('/' + Submission + '/' + T619 + '/' + T4AMasterTable.submissionNo.XML)?.InnerText;
			table.TransmitterNumber = doc.SelectSingleNode("//" + T4AMasterTable.transmitterNumber.bn15)?.InnerText;
			table.Name = doc.SelectSingleNode('/' + Submission + '/' + T619 + '/' + ContactInfo + '/' + T4AMasterTable.name.XML)?.InnerText;
			table.AreaCode = doc.SelectSingleNode('/' + Submission + '/' + T619 + '/' + ContactInfo + '/' + T4AMasterTable.areaCode.XML)?.InnerText;
			table.Phone = doc.SelectSingleNode('/' + Submission + '/' + T619 + '/' + ContactInfo + '/' + T4AMasterTable.phone.XML)?.InnerText;
			table.ExtensionNbr = doc.SelectSingleNode('/' + Submission + '/' + T619 + '/' + ContactInfo + '/' + T4AMasterTable.extensionNbr.XML)?.InnerText;
			table.Email = doc.SelectSingleNode('/' + Submission + '/' + T619 + '/' + ContactInfo + '/' + T4AMasterTable.email.XML)?.InnerText;
			table.SecondEmail = doc.SelectSingleNode('/' + Submission + '/' + T619 + '/' + ContactInfo + '/' + T4AMasterTable.secondEmail.XML)?.InnerText;
			table.ProgramNumber = doc.SelectSingleNode('/' + Submission + '/' + Return + '/' + T4A + '/' + T4ASummary + '/' + T4AMasterTable.programNumber.XML)?.InnerText;
			int rev;
			table.FilingType = Int32.TryParse(table.Revision, out rev) && rev > 1 ? T4AMasterTable.filingType.Amendment : T4AMasterTable.filingType.Original;
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.SetReportRecord"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void SetReportRecord()
		{
			CRAReportFilter currentFilter = Base.ReportFilter.Current;
			//logic is applicable only when report type is t4a
			if (currentFilter?.CRAReportType != CRAReportFilter.cRAReportType.T4A) return;

			Base.Report.Cache.Clear();
			//if <NEW> - insert new CRAReport record with default values
			if (String.Equals(currentFilter.Revision, PXMessages.LocalizeNoPrefix(T5018Messages.NewValue)))
			{
				CRAReport newReportRecord = Base.Report.Cache.Insert(new CRAReport()
				{
					CRAReportType = currentFilter.CRAReportType,
					OrgBAccountID = currentFilter.OrgBAccountID,
					Year = currentFilter.Year,
					Revision = currentFilter.Revision,
					BranchID = currentFilter.BranchID,
					OrganizationID = currentFilter.OrganizationID
				}) as CRAReport;
				Base.Report.Current = newReportRecord;
			}
			//else - find T4AMaster record, fill CRAReport record with values and insert it
			else
			{
				T4AMasterTable table = MasterView.Select();
				if (table != null)
				{
					GetReportingFields(table);
					CRAReport copyReportRecord = Base.CopyValuesByName<CRAReport, T4AMasterTable>(table, MasterView.Cache, Base.Report.Cache);
					copyReportRecord.CRAReportType = CRAReportFilter.cRAReportType.T4A;
					//from date and to date need to be set every time
					int year;
					bool yearParsed = Int32.TryParse(copyReportRecord.Year, out year);
					copyReportRecord.FromDate = yearParsed ? new DateTime?(new DateTime(year, 1, 1)) : null;
					copyReportRecord.ToDate = yearParsed ? new DateTime?(new DateTime(year, 12, 31)) : null;
					skipCRAReportDefaultingOnInsert = true;
					if (MasterView.Current == null)
						MasterView.Current = table;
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
			//logic is applicable only when report type is T4A
			if (currentFilter?.CRAReportType != CRAReportFilter.cRAReportType.T4A) return;

			MasterView.Cache.Clear();
			//Try to find T4AMaster record
			T4AMasterTable table = MasterView.Select();
			//If found - add record to updated collection
			if (table != null)
			{
				T4AMasterTable updatedTable = Base.CopyValuesByName<T4AMasterTable, CRAReport>(Base.Report.Current, Base.Report.Cache, MasterView.Cache);
				// Reporting fields are not saved directly to the database, and need to be updated in the XML
				updatedTable.XmlData = SetReportingFields(updatedTable.XmlData, updatedTable);
				if (table.XmlCanceled != null)
					updatedTable.XmlCanceled = SetReportingFields(updatedTable.XmlCanceled, updatedTable);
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
			//logic is applicable only when report type is T4A
			if (Base.Report.Current?.CRAReportType != CRAReportFilter.cRAReportType.T4A)
			{
				foreach (var result in base_reportDetails())
					yield return result;
			}
			else
			{
				foreach (T4AEFileRow rowItem in DetailsView.Select())
				{
					CRAReportDetail detail = Base.CopyValuesByName<CRAReportDetail, T4AEFileRow>(rowItem, DetailsView.Cache, Base.ReportDetails.Cache);
					detail.CRAReportType = CRAReport.cRAReportType.T4A;
					yield return detail;
				}

				yield break;
			}
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.viewDocument(PXAdapter)"/>
		[PXOverride]
		public IEnumerable viewDocument(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_viewDocument)
		{
			CRAReportFilter currentFilter = Base.ReportFilter.Current;
			//logic is applicable only when report type is T4A
			if (currentFilter?.CRAReportType != CRAReportFilter.cRAReportType.T4A) return base_viewDocument(adapter);

			if (Base.ReportDetails.Current != null)
			{
				CRAReportDetail currentDetail = Base.ReportDetails.Current;

				BAccount bAccount = BAccount.PK.Find(Base, currentFilter.OrgBAccountID.Value);

				int revision;
				if (bAccount != null && int.TryParse(currentFilter.Revision, out revision))
				{
					if (currentDetail.ReportType == CRAReportDetail.reportType.Canceled)
					{
						revision -= 1;
					}

					throw new PXRedirectByScreenIDException("AP407700", PXBaseRedirectException.WindowMode.New, true,
						new
						{
							OrgBAcctIdParam = bAccount.AcctCD,
							YearParam = currentFilter.Year,
							RevisonParam = revision,
							T4ABoxParam = currentDetail.T4ABox,
							VendorParam = currentDetail.VAcctCD.TrimEnd()
						});
				}

			}

			return adapter.Get();
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.CheckRevisionExists(int?, int?, string, string)"/>
		[PXOverride]
		public bool CheckRevisionExists(int? craType, int? orgBAccountID, string year, string revision,
			Func<int?, int?, string, string, bool> base_CheckRevisionExists)
		{
			//logic is applicable only when report type is T4A
			if (craType != CRAReportFilter.cRAReportType.T4A)
			{
				return base_CheckRevisionExists(craType, orgBAccountID, year, revision);
			}

			T4AMasterTable table =
				SelectFrom<T4AMasterTable>.
				Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>.
				And<T4AMasterTable.year.IsEqual<T4AMasterTable.year.AsOptional>>
				.And<T4AMasterTable.revision.IsEqual<T4AMasterTable.revision.AsOptional>>>.
				View.Select(Base, orgBAccountID, year, revision);

			return !String.IsNullOrEmpty(table?.Revision);
		}

		/// Overrides <seealso cref="CRATaxReportProcessing.DeleteAndPersistCurrentRecord"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public void DeleteAndPersistCurrentRecord()
		{
			CRAReportFilter currentFilter = Base.ReportFilter.Current;
			//logic is applicable only when report type is T4A
			if (currentFilter?.CRAReportType != CRAReportFilter.cRAReportType.T4A) return;

			T4AMasterTable currentRecord = MasterView.Select();
			if (currentRecord != null)
			{
				MasterView.Cache.Delete(currentRecord);
				foreach (T4AHistory hist in SelectFrom<T4AHistory>.
						Where<T4AHistory.year.IsEqual<CRAReport.year.AsOptional>.
						And<T4AHistory.revision.IsEqual<T4AHistory.revision.AsOptional>.
						And<Where<T4AHistory.branchID, Inside<CRAReport.orgBAccountID.AsOptional>>>>>.
						View.Select(this.Base, new object[] { currentRecord.Year, Int32.Parse(currentRecord.Revision), currentRecord.OrgBAccountID }))
					PXDatabase.Delete<T4AHistory>(
							new PXDataFieldRestrict<T4AHistory.vendorID>(PXDbType.Int, hist.VendorID),
							new PXDataFieldRestrict<T4AHistory.year>(PXDbType.Char, hist.Year),
							new PXDataFieldRestrict<T4AHistory.branchID>(PXDbType.Int, hist.BranchID),
							new PXDataFieldRestrict<T4AHistory.revision>(PXDbType.Int, hist.Revision),
							new PXDataFieldRestrict<T4AHistory.boxNbr>(PXDbType.Char, hist.BoxNbr)
						);
				foreach (T4AHistoryDetails details in SelectFrom<T4AHistoryDetails>.
						Where<T4AHistoryDetails.year.IsEqual<CRAReport.year.AsOptional>.
						And<T4AHistoryDetails.revision.IsEqual<T4AHistoryDetails.revision.AsOptional>.
						And<Where<T4AHistoryDetails.branchID, Inside<CRAReport.orgBAccountID.AsOptional>>>>>.
						View.Select(this.Base, new object[] { currentRecord.Year, Int32.Parse(currentRecord.Revision), currentRecord.OrgBAccountID }))
				{
					this.Base.Caches[typeof(T4AHistoryDetails)].Delete(details);
				}
			}

			MasterView.Cache.Persist(PXDBOperation.Delete);
			MasterView.Cache.Clear();
			this.Base.Caches[typeof(T4AHistoryDetails)].Persist(PXDBOperation.Delete);
			this.Base.Caches[typeof(T4AHistoryDetails)].Clear();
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

		#region XML Construction Constants

		private const string Submission = "Submission";
		private const string T619 = "T619";
		private const string T4A = "T4A";
		private const string Return = "RETURN";
		private const string T4ASlip = "T4ASlip";
		private const string RecipientName = "RCPNT_NM";
		private const string Surname = "snm";
		private const string GivenName = "gvn_nm";
		private const string Initial = "init";
		private const string RecipientCorpName = "RCPNT_CORP_NM";
		private const string RecipientAddress = "RCPNT_ADDR";
		private const string T4AAmount = "T4A_AMT";
		private const string Box20 = "self_empl_cmsn_amt";
		private const string Box28 = "oth_incamt";
		private const string Box48 = "fee_or_oth_srvc_amt";
		private const string OtherInfo = "OTH_INFO";
		private const string T4ASummary = "T4ASummary";
		private const string TotalNumberSummaryRecords = "summ_cnt";
		private const string TransmitterName = "TransmitterName";
		private const string TransmitterCountryCode = "TransmitterCountryCode";
		private const string TransmitterAddress = "TRNMTR_ADDR";
		private const string PayerName = "PAYR_NM";
		private const string PayerAddress = "PAYR_ADDR";
		private const string ContactInfo = "CNTC";
		private const string SlipCount = "slp_cnt";
		private const string T4ATotalAmounts = "T4A_TAMT";
		private const string TotalBox20 = "tot_self_cmsn_amt";
		private const string TotalBox28 = "totr_incamt";
		private const string TotalBox48 = "rpt_tot_fee_srvc_amt";

		#endregion

		private XmlElement CreateAndInsertXMLContents(XmlDocument document, string name, string innerXML, XmlElement[] children = null)
		{
			var newElement = document.CreateElement(name);
			newElement.InnerText = innerXML;
			if (children != null)
				foreach (var child in children)
					newElement.AppendChild(child);

			return newElement;
		}

		/// <summary>
		/// Constructs the XML for saving <see cref="T4AMasterTable"/>'s reporting fields, in format required for CRA submission.
		/// </summary>
		/// <param name="graph"><see cref="CRATaxReportProcessing"/> that <see cref="T4AMasterTable"/> is Cached in.</param>
		/// <param name="table"><see cref="T4AMasterTable"/> whose reporting fields are being serialized.</param>
		/// <param name="rows">The <see cref="T4AHistory"/> Rows applicable for this revision of <see cref="T4AMasterTable"/></param>
		/// <param name="fillingType">The <see cref="T4AMasterTable.filingType"/> of the revision and it's slips</param>
		/// <returns>OuterXML of created XML document. (This does not include required declaration for CRA)</returns>
		public virtual string ConstructXML(CRATaxReportProcessing graph, T4AMasterTable table, List<PXResult<T4AHistory>> rows, string fillingType)
		{
			List<XmlElement> content;

			#region Root

			string xmlString = "";

			XmlDocument xmlDocument = new XmlDocument();
			XmlDeclaration xmlDeclaration = xmlDocument.CreateXmlDeclaration("1.0", "UTF-8", "");

			XmlElement root = xmlDocument.CreateElement(Submission);
			XmlNamespaceManager xmlNamespaceManager = new XmlNamespaceManager(xmlDocument.NameTable);
			xmlNamespaceManager.AddNamespace("xsi", "http://www.w3.org/2001/XMLSchema-instance");
			xmlDocument.AppendChild(root);

			#endregion

			#region T619

			var T619Node = root.AppendChild(xmlDocument.CreateElement(T619));

			#region sbmt_ref_id
			T619Node.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.submissionNo.XML, graph.CreateSubmissionNumber(graph.Report.Current, table.Revision, fillingType == T4AMasterTable.filingType.Cancellation)));
			#endregion

			#region TransmitterAccountNumber
			if (string.IsNullOrEmpty(table?.TransmitterNumber)) throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.programNumber>(this.Base.Caches[typeof(T4AMasterTable)]));
			T619Node.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.transmitterNumber.XML, "", new XmlElement[] {
				CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.transmitterNumber.bn15, table.TransmitterNumber)
			}));
			#endregion

			#region summ_cnt
			// Static value, only 1 summary included.
			T619Node.AppendChild(CreateAndInsertXMLContents(xmlDocument, TotalNumberSummaryRecords, "1"));
			#endregion

			#region lang_cd
			T619Node.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.language.XML, table.Language));
			#endregion

			#region TransmitterName
			string name1 = table.AcctName.Length > 35 ? table.AcctName.Substring(0, 35) : table.AcctName;
			Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(name1), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.acctName>(this.Base.Caches[typeof(T4AMasterTable)]));

			if (!string.IsNullOrEmpty(name1))
			{
				T619Node.AppendChild(CreateAndInsertXMLContents(xmlDocument, TransmitterName, "", new XmlElement[]
				{
					CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.acctName.XML1, name1)
				}));
			}
			#endregion

			#region TransmittercountryCode
			string countryCode = table.Country?.ToUpper();
			if (string.IsNullOrEmpty(countryCode) || !Base.ValidCountryCode(countryCode))
				throw new PXException(CRAReportingMessages.CountryCodeInvalid, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.country>(this.Base.Caches[typeof(T4AMasterTable)]));
			T619Node.AppendChild(CreateAndInsertXMLContents(xmlDocument, TransmitterCountryCode, table.Country));
			#endregion

			#region CNTC
			content = new List<XmlElement>();
			#region cnct_nm
			string cntc_nm = table.Name;
			if (string.IsNullOrEmpty(cntc_nm))
				throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.name>(this.Base.Caches[typeof(T4AMasterTable.name)]));
			cntc_nm = cntc_nm.Length > 35 ? cntc_nm.Substring(0,34) : cntc_nm;
			Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(cntc_nm), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.name>(this.Base.Caches[typeof(T4AMasterTable)]));
			content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.name.XML, cntc_nm));
			#endregion

			#region cntc_area_cd
			if (string.IsNullOrEmpty(table.AreaCode) || !Regex.IsMatch(table.AreaCode, @"^\d{3}$"))
				throw new PXException(CRAReportingMessages.ContactAreaCodeRequired, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.areaCode>(this.Base.Caches[typeof(T4AMasterTable)]));
			content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.areaCode.XML, table.AreaCode));
			#endregion

			#region cntc_phn_nbr
			if (string.IsNullOrEmpty(table.Phone) || !Regex.Match(table.Phone, @"^\d{3}-\d{4}$").Success)
				throw new PXException(CRAReportingMessages.ContactPhoneNumberRequired, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.phone>(this.Base.Caches[typeof(T4AMasterTable)]));
			content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.phone.XML, table.Phone));
			#endregion

			#region cntc_extn_nbr
			string cntc_extn_nbr = table.ExtensionNbr ?? "";
			if (!string.IsNullOrEmpty(cntc_extn_nbr))
			{
				if (!Regex.IsMatch(cntc_extn_nbr, @"^\d{1,12}$"))
					throw new PXException(CRAReportingMessages.ContactExtensionNumberInvalid, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.extensionNbr>(this.Base.Caches[typeof(T4AMasterTable)]));
				content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.extensionNbr.XML, table.ExtensionNbr));
			}
			#endregion

			#region cntc_email_area
			if (string.IsNullOrEmpty(table.Email))
				throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.email>(this.Base.Caches[typeof(T4AMasterTable)]));
			content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.email.XML, table.Email));
			#endregion

			#region sec_cntc_email_area
			if (!string.IsNullOrEmpty(table.SecondEmail))
				content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.secondEmail.XML, table.SecondEmail));
			#endregion

			T619Node.AppendChild(CreateAndInsertXMLContents(xmlDocument, ContactInfo, "", content.ToArray()));
			#endregion

			#endregion

			var retrn = root.AppendChild(CreateAndInsertXMLContents(xmlDocument, Return, ""));

			var T4ARoot = retrn.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4A, ""));

			#region T4A Slips

			decimal box20 = 0;
			decimal box28 = 0;
			decimal box48 = 0;
			int vendorId = 0;
			XmlNode T4ASlipNode = null;

			foreach (PXResult<T4AHistory> result in rows)
			{
				var row = result[0] as T4AHistory;
				if (row.VendorID != vendorId)
				{
					vendorId = row.VendorID.Value;
					T4ASlipNode = T4ARoot.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4ASlip, ""));

					CanadianVendor canadianVendor = CanadianVendor.PK.Find(graph, row.VendorID);

					Vendor vendor = VendorMaint.GetByID(graph, row.VendorID);

					Contact primary = Contact.PK.Find(graph, vendor.PrimaryContactID);

				Address address = Address.PK.Find(graph, vendor.DefAddressID);

				string rcpnt_bn;

				switch (canadianVendor.CRAVendorType)
				{
					case CanadianVendor.craVendorType.Individual:
						#region RCPNT_NM
						content = new List<XmlElement>();

						#region snm, gvn_nm & init
						string givenName = primary?.FirstName ?? "";
						givenName = givenName.Length > 12 ? givenName.Substring(0, 12) : givenName;
						Base.IsNotCompliant(Base.IllegalContactNameCharacters(givenName), PXUIFieldAttribute.GetDisplayName<Contact.firstName>(this.Base.Caches[typeof(Contact)]), vendor.AcctName);


						string surname = primary?.LastName ?? "";
						surname = surname?.Length > 20 ? surname.Substring(0, 20) : surname;

						if (string.IsNullOrEmpty(surname))
							throw new PXException(CRAReportingMessages.MainContactLastNameInvalid, vendor.AcctName, CanadianVendor.craVendorType.Individual, PXUIFieldAttribute.GetDisplayName<Contact.lastName>(this.Base.Caches[typeof(Contact)]));
						Base.IsNotCompliant(Base.IllegalContactNameCharacters(surname), PXUIFieldAttribute.GetDisplayName<Contact.lastName>(this.Base.Caches[typeof(Contact)]), vendor.AcctName);
						content.Add(CreateAndInsertXMLContents(xmlDocument, Surname, surname));

						if (!string.IsNullOrEmpty(givenName)) CreateAndInsertXMLContents(xmlDocument, GivenName, givenName);

						if (!string.IsNullOrEmpty(primary.MidName))
						{
							string midname = primary.MidName[0].ToString();
							Base.IsNotCompliant(Base.IllegalMidNameCharacter(midname), PXUIFieldAttribute.GetDisplayName<Contact.midName>(this.Base.Caches[typeof(Contact)]), vendor.AcctName);
							content.Add(CreateAndInsertXMLContents(xmlDocument, Initial, midname));
						}
						T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, RecipientName, "", content.ToArray()));
						#endregion

						#endregion

						#region sin
						if (!string.IsNullOrEmpty(canadianVendor.SocialInsNum))
						{
							if (!Base.ValidSIN(canadianVendor.SocialInsNum))
								throw new PXException(CRAReportingMessages.VendorRegistrationInvalid, vendor.AcctName, CanadianVendor.craVendorType.Individual, PXUIFieldAttribute.GetDisplayName<CanadianVendor.socialInsNum>(this.Base.Caches[typeof(CanadianVendor)]));
						}
						T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, CanadianVendor.socialInsNum.XML, canadianVendor.SocialInsNum));
						#endregion

						#region rcpnt_bn
						rcpnt_bn = canadianVendor.T4AProgramNumber;
						if (!string.IsNullOrEmpty(canadianVendor.T4AProgramNumber))
						{
							if (!Base.ValidBusinessNumber(canadianVendor.T4AProgramNumber))
								throw new PXException(CRAReportingMessages.VendorRegistrationInvalid, vendor.AcctName, PXStringListAttribute.GetLocalizedLabel<CanadianVendor.t4AProgramNumber>(this.Base.Caches[typeof(CanadianVendor)], canadianVendor), PXUIFieldAttribute.GetDisplayName<CanadianVendor.t4AProgramNumber>(this.Base.Caches[typeof(CanadianVendor)]));
						}
						else
						{
							rcpnt_bn = "000000000RC0000";
						}
						T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, CanadianVendor.t4AProgramNumber.XML, rcpnt_bn));
						#endregion
						break;

					case CanadianVendor.craVendorType.Corporation:
					case CanadianVendor.craVendorType.Partnership:
						#region sin
						T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, CanadianVendor.socialInsNum.XML, "000000000"));
						#endregion

						#region rcpnt_bn
						rcpnt_bn = canadianVendor.T4AProgramNumber;
						if (!string.IsNullOrEmpty(canadianVendor.T4AProgramNumber))
						{
							if (!Base.ValidBusinessNumber(canadianVendor.T4AProgramNumber))
								throw new PXException(CRAReportingMessages.VendorRegistrationInvalid, vendor.AcctName, PXStringListAttribute.GetLocalizedLabel<CanadianVendor.t4AProgramNumber>(this.Base.Caches[typeof(CanadianVendor)], canadianVendor), PXUIFieldAttribute.GetDisplayName<CanadianVendor.t4AProgramNumber>(this.Base.Caches[typeof(CanadianVendor)]));
						}
						else
						{
							rcpnt_bn = "000000000RC0000";
						}
						T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, CanadianVendor.t4AProgramNumber.XML, rcpnt_bn));
						#endregion

						#region CORP_PTNRP_NM
						content = new List<XmlElement>();

						#region l1_nm
						string corpName = vendor.LegalName;
						if (string.IsNullOrEmpty(corpName))
							throw new PXException(CRAReportingMessages.VendorRegistrationInvalid, corpName, PXStringListAttribute.GetLocalizedLabel<CanadianVendor.t4AProgramNumber>(this.Base.Caches[typeof(CanadianVendor)], canadianVendor), PXUIFieldAttribute.GetDisplayName<Vendor.legalName>(this.Base.Caches[typeof(Vendor)]));
						Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(corpName), PXUIFieldAttribute.GetDisplayName<Vendor.legalName>(this.Base.Caches[typeof(Vendor)]), corpName);
						content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.acctName.XML1, corpName.Length > 30 ? corpName.Substring(0, 30) : corpName));
						#endregion

						#region l2_nm
						if ((corpName ?? "").Length > 30)
						{
							string corpname2 = (corpName.Substring(30).Length > 30 ?
									corpName.Substring(30, 30) : corpName.Substring(30));
							if (Base.ValidLineTwo(corpname2))
								content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.acctName.XML2, corpname2));
						}
						#endregion

						T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, RecipientCorpName, "", content.ToArray()));
						#endregion

						break;

					default:
						throw new PXException(CRAReportingMessages.VendorNotconfigured, PXUIFieldAttribute.GetDisplayName<CanadianVendor.t4AProgramNumber>(this.Base.Caches[typeof(CanadianVendor)]), vendor.AcctName);
				}

				#region RCPNT_ADDR
				content = new List<XmlElement>();

				#region addr_l1_txt & addr_l2_txt
				// Outter check for both address lines
				Base.IsNotCompliant(Base.IllegalAddressCharacters(address.AddressLine1), PXUIFieldAttribute.GetDisplayName<Address.addressLine1>(this.Base.Caches[typeof(Address)]), vendor.AcctName);
				Base.IsNotCompliant(Base.IllegalAddressCharacters(address.AddressLine2), PXUIFieldAttribute.GetDisplayName<Address.addressLine2>(this.Base.Caches[typeof(Address)]), vendor.AcctName);
				string concatAddr = address.AddressLine1?.TrimEnd() + " " + address?.AddressLine2?.TrimEnd();

				string addr_ln1 = concatAddr.Length > 30 ? concatAddr.Substring(0, 30) : concatAddr;

				if (!string.IsNullOrEmpty(addr_ln1))
				{
					content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.addressLine1.XML, addr_ln1.TrimEnd()));
					if (concatAddr.Length > 30)
					{
						string addr_ln2_txt = concatAddr.Length > 60 ? concatAddr.Substring(30, 30).TrimEnd() : concatAddr.Substring(30).TrimEnd();
						if (Base.ValidLineTwo(addr_ln2_txt))
							content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.addressLine2.XML, addr_ln2_txt));
					}
				}
				#endregion

				#region cty_nm
				string cty_nm = address.City?.Length > 28 ? address.City?.Substring(0, 28) : address.City;
				Base.IsNotCompliant(Base.IllegalAddressCharacters(cty_nm), PXUIFieldAttribute.GetDisplayName<Address.city>(this.Base.Caches[typeof(Address)]), vendor.AcctName);
				if (!string.IsNullOrEmpty(cty_nm)) content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.city.XML, cty_nm));
				#endregion

				#region prov_cd
				string rcpnt_prov_cd = address.State?.ToUpper();

				if (!string.IsNullOrEmpty(rcpnt_prov_cd))
				{
					rcpnt_prov_cd = Base.CheckAndReturnValidState(address.State, address.CountryID);
					content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.province.XML, rcpnt_prov_cd));
				}
				#endregion

				#region cntry_cd
				string rcpnt_cntry_cd;
				switch (address?.CountryID.ToUpper())
				{
					case "CA":
						rcpnt_cntry_cd = "CAN";
						break;

					case "US":
						rcpnt_cntry_cd = "USA";
						break;
					default:
						rcpnt_cntry_cd = "";
						break;
				}
				if (!string.IsNullOrEmpty(rcpnt_cntry_cd)) content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.country.XML, rcpnt_cntry_cd));
				#endregion

				#region pstl_cd
				string rcpnt_pstl_cd;
				if (!string.IsNullOrEmpty(address.PostalCode))
				{
					rcpnt_pstl_cd = address?.PostalCode;
					Base.CheckValidPostalCode(rcpnt_pstl_cd, address?.CountryID);
					rcpnt_pstl_cd = rcpnt_pstl_cd.Length > 10 ? rcpnt_pstl_cd.Substring(0, 10) : rcpnt_pstl_cd;
					content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.postalCode.XML, rcpnt_pstl_cd));
				}
				#endregion

				if (content.Count > 0)
					T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, RecipientAddress, "", content.ToArray()));

				#endregion

				#region bn

				if (string.IsNullOrEmpty(table.ProgramNumber))
					throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.programNumber>(this.Base.Caches[typeof(T4AMasterTable)]));

				T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.programNumber.XML, table.ProgramNumber));
				#endregion

				#region rpt_tcd
				T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.filingType.XML, fillingType));
				#endregion

				#region T4A_AMT
				switch (row.BoxNbr.Trim())
				{
					case T4ABoxListAttribute.Box20:
						T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AAmount, "", new XmlElement[]
						{
							CreateAndInsertXMLContents(xmlDocument, Box20, row.HistAmt.Value.ToString("F2", CultureInfo.InvariantCulture))
						}));
						box20 += row.HistAmt.Value;
						break;

						case T4ABoxListAttribute.Box28:
							T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AAmount, "", new XmlElement[]
							{
								CreateAndInsertXMLContents(xmlDocument, Box28, row.HistAmt.Value.ToString("F2", CultureInfo.InvariantCulture))
							}));
							box28 += row.HistAmt.Value;
							break;

						case T4ABoxListAttribute.Box48:
							T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AAmount, "", new XmlElement[]
							{
								CreateAndInsertXMLContents(xmlDocument, Box48, row.HistAmt.Value.ToString("F2", CultureInfo.InvariantCulture))
							}));
							box48 += row.HistAmt.Value;
							break;

					default:
						break;
				}
				#endregion

					T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AEFileRow.vAcctCD.XML, vendor.AcctCD));
					T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AEFileRow.vendorName.XML, vendor.AcctName));
					T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AEFileRow.amount.XML, row.HistAmt.Value.ToString()));
					T4ASlipNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AEFileRow.t4ABox.XML, canadianVendor.T4ADefaultBox));
				}
				else
				{
					XmlNode box = null;
					XmlNode amount = T4ASlipNode.SelectSingleNode("//" + T4AEFileRow.amount.XML);
					switch (row.BoxNbr.Trim())
					{
						case T4ABoxListAttribute.Box20:
							box = T4ASlipNode.SelectSingleNode("//" + Box20);
							box.InnerText = (decimal.Parse(box.InnerText) + row.HistAmt.Value).ToString("F2", CultureInfo.InvariantCulture);
							box20 += row.HistAmt.Value;
							break;

						case T4ABoxListAttribute.Box28:
							box = T4ASlipNode.SelectSingleNode("//" + Box28);
							box.InnerText = (decimal.Parse(box.InnerText) + row.HistAmt.Value).ToString("F2", CultureInfo.InvariantCulture);
							box28 += row.HistAmt.Value;
							break;

						case T4ABoxListAttribute.Box48:

							box = T4ASlipNode.SelectSingleNode("//" + Box48);
							box.InnerText = (decimal.Parse(box.InnerText) + row.HistAmt.Value).ToString("F2", CultureInfo.InvariantCulture);
							box48 += row.HistAmt.Value;
							break;

						default:
							break;
					}
					amount.InnerText = (decimal.Parse(amount.InnerText) + row.HistAmt.Value).ToString();
				}
			}

			#endregion

			#region T4A Summary

			var T4ASummaryNode = T4ARoot.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4ASummary, ""));

			#region bn
			T4ASummaryNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.programNumber.XML, table.ProgramNumber));
			#endregion

			#region PAYR_NM
			content = new List<XmlElement>();

			#region l1_nm, l2_nm & l3_nm
			string acctName = table.AcctName;
			if (string.IsNullOrEmpty(acctName))
				throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.acctName>(this.Base.Caches[typeof(T4AMasterTable)]));
			Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(acctName), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.acctName>(this.Base.Caches[typeof(T4AMasterTable)]));
			string l1_nm = acctName.Length > 30 ? acctName.Substring(0, 30) : acctName;
			content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.acctName.XML1, l1_nm));

			if (acctName?.Length > 30)
			{
				string l2_nm = acctName.Length > 60 ? acctName.Substring(30, 30) : acctName.Substring(30);
				content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.acctName.XML2, l2_nm));

				if (acctName?.Length > 60)
				{
					string l3_nm = acctName.Length > 90 ? acctName.Substring(60, 30) : acctName.Substring(60);
					content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.acctName.XML3, l3_nm));
				}
			}
			#endregion

			T4ASummaryNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, PayerName, "", content.ToArray()));

			#endregion

			#region PAYR_ADDR
			content = new List<XmlElement>();

			#region addr_l1_txt & addr_l2_txt
			// Outter check for both address lines
			Base.IsNotCompliant(Base.IllegalAddressCharacters(table.AddressLine1), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.addressLine1>(this.Base.Caches[typeof(T4AMasterTable)]));
			Base.IsNotCompliant(Base.IllegalAddressCharacters(table.AddressLine2), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.addressLine2>(this.Base.Caches[typeof(T4AMasterTable)]));
			string concatTranAddr = table.AddressLine1?.TrimEnd() + " " + table?.AddressLine2?.TrimEnd();

			string addr_ln1_txt = concatTranAddr.Length > 30 ? concatTranAddr.Substring(0, 30) : concatTranAddr;

			if (!string.IsNullOrEmpty(addr_ln1_txt))
			{
				content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.addressLine1.XML, addr_ln1_txt.TrimEnd()));
				if (concatTranAddr.Length > 30)
				{
					string addr_ln2_txt = concatTranAddr.Length > 60 ? concatTranAddr.Substring(30, 30).TrimEnd() : concatTranAddr.Substring(30).TrimEnd();
					if (Base.ValidLineTwo(addr_ln2_txt))
						content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.addressLine2.XML, addr_ln2_txt));
				}
			}
			#endregion

			#region cty_nm
			string cty_nm2 = table.City?.Length > 28 ? table.City?.Substring(0, 28) : table.City;
			Base.IsNotCompliant(Base.IllegalAddressCharacters(cty_nm2), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.city>(this.Base.Caches[typeof(T4AMasterTable)]));
			if (!string.IsNullOrEmpty(cty_nm2)) content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.city.XML, cty_nm2));
			#endregion

			#region prov_cd
			string prov_cd = table.Province?.ToUpper();

			if (!string.IsNullOrEmpty(prov_cd))
			{
				prov_cd = Base.CheckAndReturnValidState(table.Province, table.Country);
				content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.province.XML, prov_cd));
			}
			#endregion

			#region cntry_cd
			string cntry_cd = table.Country?.ToUpper();
			if (string.IsNullOrEmpty(cntry_cd) || !Base.ValidCountryCode(cntry_cd))
				throw new PXException(CRAReportingMessages.CountryCodeInvalid, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.country>(this.Base.Caches[typeof(T4AMasterTable)]));
			if (!string.IsNullOrEmpty(cntry_cd)) content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.country.XML, cntry_cd));
			#endregion

			#region pstl_cd
			string pstl_cd;
			if (!string.IsNullOrEmpty(table.PostalCode))
			{
				pstl_cd = table.PostalCode;
				Base.CheckValidPostalCode(pstl_cd, table.Country);
				pstl_cd = pstl_cd.Length > 10 ? pstl_cd.Substring(0, 10) : pstl_cd;
				content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.postalCode.XML, pstl_cd));
			}
			#endregion

			T4ASummaryNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, PayerAddress, "", content.ToArray()));

			#endregion

			#region CNTC
			content = new List<XmlElement>();

			#region cntc_nm
			string cntc_nm1 = table.Name;
			if (string.IsNullOrEmpty(cntc_nm1))
				throw new PXException(CRAReportingMessages.FieldRequiredForSubmission, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.name>(this.Base.Caches[typeof(T4AMasterTable)]));
			Base.IsNotCompliant(Base.IllegalBusinessNameCharacters(cntc_nm1), PXUIFieldAttribute.GetDisplayName<T4AMasterTable.name>(this.Base.Caches[typeof(T4AMasterTable)]));
			cntc_nm1 = cntc_nm1?.Length > 22 ? cntc_nm1.Substring(0, 22) : cntc_nm1;
			content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.name.XML, cntc_nm1));
			#endregion

			#region cntc_area_cd
			string cntc_area_code = table.AreaCode;
			if (string.IsNullOrEmpty(cntc_area_code) || !Base.ValidAreaCode(cntc_area_code))
				throw new PXException(CRAReportingMessages.ContactAreaCodeRequired, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.areaCode>(this.Base.Caches[typeof(T4AMasterTable)]));
			content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.areaCode.XML, cntc_area_code));
			#endregion

			#region cntc_phn_nbr
			string cntc_phn_nbr = table.Phone;
			if (string.IsNullOrEmpty(cntc_phn_nbr) || !Base.ValidPhoneNumber(cntc_phn_nbr))
				throw new PXException(CRAReportingMessages.ContactPhoneNumberRequired, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.phone>(this.Base.Caches[typeof(T4AMasterTable)]));
			content.Add(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.phone.XML, cntc_phn_nbr));
			#endregion

			#region cntc_extn_nbr
			string cntc_extn_nbr1 = table.ExtensionNbr;
			if (!string.IsNullOrEmpty(cntc_extn_nbr1))
			{
				if (!Base.ValidExtentionNumber(cntc_extn_nbr1))
					throw new PXException(CRAReportingMessages.ContactExtensionNumberInvalid, PXUIFieldAttribute.GetDisplayName<T4AMasterTable.extensionNbr>(this.Base.Caches[typeof(T4AMasterTable)]));
				CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.extensionNbr.XML, cntc_extn_nbr1);
			}
			#endregion

			T4ASummaryNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, ContactInfo, "", content.ToArray()));
			#endregion

			T4ASummaryNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.year.XML, table.Year));

			T4ASummaryNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, SlipCount, rows.Count().ToString()));

			T4ASummaryNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4AMasterTable.filingType.XML, fillingType == T4AEFileRow.reportType.Canceled ? T4AEFileRow.reportType.Amended : fillingType));

			#region T4A_TAMT
			content = new List<XmlElement>();
			if (box20 > 0) content.Add(CreateAndInsertXMLContents(xmlDocument, TotalBox20, box20.ToString("F2", CultureInfo.InvariantCulture)));
			if (box28 > 0) content.Add(CreateAndInsertXMLContents(xmlDocument, TotalBox28, box28.ToString("F2", CultureInfo.InvariantCulture)));
			if (box48 > 0) content.Add(CreateAndInsertXMLContents(xmlDocument, TotalBox48, box48.ToString("F2", CultureInfo.InvariantCulture)));

			T4ASummaryNode.AppendChild(CreateAndInsertXMLContents(xmlDocument, T4ATotalAmounts, "", content.ToArray()));
			#endregion

			#endregion

			xmlString = xmlDocument.OuterXml;

			return xmlString;
		}

		/// <summary>
		/// Overridable function for constructing the XML for saving <see cref="T4AMasterTable"/>'s reporting fields, in format required for CRA submission. XML Version is also set here.
		/// </summary>
		/// <param name="graph"><see cref="CRATaxReportProcessing"/> that <see cref="T4AMasterTable"/> is Cached in.</param>
		/// <param name="table"><see cref="T4AMasterTable"/> whose reporting fields are being serialized.</param>
		/// <param name="history">The <see cref="T4AHistory"/> Rows applicable for this revision of <see cref="T4AMasterTable"/></param>
		public virtual void SetXmlData(CRATaxReportProcessing graph, T4AMasterTable table, List<PXResult<T4AHistory>> history, string fillingType = T4AEFileRow.reportType.Original)
		{
			if (fillingType == T4AEFileRow.reportType.Canceled)
				table.XmlCanceled = ConstructXML(graph, table, history, fillingType);
			else
				table.XmlData = ConstructXML(graph, table, history, fillingType);
			table.XmlVersion = "2025V1";
		}

		private void InsertIntoT4AHistory(T4AHistory row, string revision, T4AMasterTable table)
		{
			// We want to be ignored by PXAccumulator attribute so we bypass the cache
			PXDatabase.Insert<T4AHistory>(
				new PXDataFieldAssign<T4AHistory.branchID>(row.BranchID),
				new PXDataFieldAssign<T4AHistory.vendorID>(row.VendorID),
				new PXDataFieldAssign<T4AHistory.year>(row.Year),
				new PXDataFieldAssign<T4AHistory.boxNbr>(row.BoxNbr),
				new PXDataFieldAssign<T4AHistory.histAmt>(row.HistAmt),
				new PXDataFieldAssign<T4AHistory.revision>(Int32.Parse(revision))
			);

			foreach (T4AHistoryDetails details in SelectFrom<T4AHistoryDetails>.
					Where<T4AHistoryDetails.year.IsEqual<CRAReport.year.AsOptional>.
					And<T4AHistoryDetails.revision.IsEqual<T4AHistoryDetails.revision.AsOptional>.
					And<T4AHistoryDetails.vendorID.IsEqual<@P.AsInt>>.
					And<Where<T4AHistoryDetails.branchID, Inside<CRAReport.orgBAccountID.AsOptional>>>>>.View.
					Select(Base, new object[] { table.Year, 0, row.VendorID, table.OrgBAccountID }))
			{
				Base.Caches[typeof(T4AHistoryDetails)].Insert(new T4AHistoryDetails()
				{
					BranchID = details.BranchID,
					Year = details.Year,
					Revision = Int32.Parse(revision),
					BoxNbr = details.BoxNbr,
					VendorID = details.VendorID,
					DocType = details.DocType,
					RefNbr = details.RefNbr,
					AmtToReport = details.AmtToReport
				});
			}
		}
		#endregion

		#region View Delegates
		protected virtual IEnumerable detailsView()
		{
			T4AMasterTable table = MasterView.Select();

			if (string.IsNullOrEmpty(table?.Revision) || table.Revision == T4AMessages.NewValue)
				yield break;

			XmlDocument doc = new XmlDocument();
			doc.LoadXml(table.XmlData);

			foreach (XmlNode node in doc.SelectNodes('/' + Submission + '/' + Return + '/' + T4A + '/' + T4ASlip))
			{
				T4AEFileRow newRow = new T4AEFileRow();

				newRow.CRAReportType = CRAReportFilter.cRAReportType.T4A;
				newRow.OrganizationID = table.OrganizationID;
				newRow.Year = table.Year;
				newRow.Revision = table.Revision;
				newRow.VAcctCD = node.SelectSingleNode("descendant::" + T4AEFileRow.vAcctCD.XML)?.InnerText;
				BAccount baccount = SelectFrom<BAccount>.Where<BAccount.acctCD.IsEqual<@P.AsString.ASCII>>.View.ReadOnly.Select(Base, newRow.VAcctCD);
				newRow.BAccountID = baccount.BAccountID;
				newRow.VendorName = node.SelectSingleNode("descendant::" + T4AEFileRow.vendorName.XML)?.InnerText;
				newRow.SIN = node.SelectSingleNode("descendant::" + CanadianVendor.socialInsNum.XML)?.InnerText;
				newRow.ProgramNumber = node.SelectSingleNode("descendant::" + CanadianVendor.t4AProgramNumber.XML)?.InnerText;
				newRow.Amount = decimal.Parse(node.SelectSingleNode("descendant::" + T4AEFileRow.amount.XML)?.InnerText);
				newRow.ReportType = node.SelectSingleNode("descendant::" + T4AMasterTable.filingType.XML)?.InnerText;
				newRow.T4ABox = node.SelectSingleNode("descendant::" + T4AEFileRow.t4ABox.XML)?.InnerText;

				//parsing xml for T4A slip pdf generation
				newRow.FirstName = node.SelectSingleNode("descendant::RCPNT_NM/snm")?.InnerText;
				newRow.LastName = node.SelectSingleNode("descendant::RCPNT_NM/gvn_nm")?.InnerText;
				newRow.Initial = node.SelectSingleNode("descendant::RCPNT_NM/init")?.InnerText;
				newRow.AddrLine1 = node.SelectSingleNode("descendant::RCPNT_ADDR/addr_l1_txt")?.InnerText;
				newRow.AddrLine2 = node.SelectSingleNode("descendant::RCPNT_ADDR/addr_l2_txt")?.InnerText;
				newRow.CityName = node.SelectSingleNode("descendant::RCPNT_ADDR/cty_nm")?.InnerText;
				newRow.ProvCD = node.SelectSingleNode("descendant::RCPNT_ADDR/prov_cd")?.InnerText;
				newRow.PostalCD = node.SelectSingleNode("descendant::RCPNT_ADDR/pstl_cd")?.InnerText;

				yield return newRow;
			}

			if (table.XmlCanceled != null)
			{
				doc = new XmlDocument();
				doc.LoadXml(table.XmlCanceled);

				foreach (XmlNode node in doc.SelectNodes('/' + Submission + '/' + Return + '/' + T4A + '/' + T4ASlip))
				{
					T4AEFileRow newRow = new T4AEFileRow();

					newRow.CRAReportType = CRAReportFilter.cRAReportType.T4A;
					newRow.OrganizationID = table.OrganizationID;
					newRow.Year = table.Year;
					newRow.Revision = table.Revision;
					newRow.VAcctCD = node.SelectSingleNode("descendant::" + T4AEFileRow.vAcctCD.XML)?.InnerText;
					BAccount baccount = SelectFrom<BAccount>.Where<BAccount.acctCD.IsEqual<@P.AsString.ASCII>>.View.ReadOnly.Select(Base, newRow.VAcctCD);
					newRow.BAccountID = baccount.BAccountID;
					newRow.VendorName = node.SelectSingleNode("descendant::" + T4AEFileRow.vendorName.XML)?.InnerText;
					newRow.SIN = node.SelectSingleNode("descendant::" + CanadianVendor.socialInsNum.XML)?.InnerText;
					newRow.ProgramNumber = node.SelectSingleNode("descendant::" + CanadianVendor.t4AProgramNumber.XML)?.InnerText;
					newRow.Amount = decimal.Parse(node.SelectSingleNode("descendant::" + T4AEFileRow.amount.XML)?.InnerText);
					newRow.ReportType = node.SelectSingleNode("descendant::" + T4AMasterTable.filingType.XML)?.InnerText;
					newRow.T4ABox = node.SelectSingleNode("descendant::" + T4AEFileRow.t4ABox.XML)?.InnerText;

					yield return newRow;
				}
			}
		}
		#endregion
	}
}
