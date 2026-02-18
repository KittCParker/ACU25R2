using PX.Data.BQL.Fluent;
using PX.Data;
using System;
using System.Collections;
using System.Collections.Generic;
using PX.Objects.Localizations.CA.Messages;
using PX.Objects.AP;
using PX.Data.BQL;
using PX.SM;
using PX.Common;
using System.Linq;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.SO;
using PX.Objects.AR;
using static PX.SM.EMailAccount;
using System.Threading;
using System.IO;
using static PX.Objects.PR.FormFileType;
using PX.Objects.PR.AUF;
using PX.Objects.CS;
using System.ComponentModel.Design;
using PX.Objects.CR.Extensions;
using static PX.SM.WZAddField.operation;
using PX.Objects.GL.FinPeriods.TableDefinition;


namespace PX.Objects.Localizations.CA
{
	public class T4ASlipsPrepare_ActivityDetailsExt : ActivityDetailsExt<T4ASlipsPrepare, T4ASlip, T4ASlip.noteID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		public override Type GetBAccountIDCommand() => typeof(Select<Vendor, Where<Vendor.bAccountID, Equal<Current<T4ASlip.vendorID>>>>);
	}

	public class T4ASlipsPrepare : PXGraph<T4ASlipsPrepare>
	{
		public PXFilter<T4ASlipFilter> Filter;
		public PXFilteredProcessing<T4ASlip, T4ASlipFilter> Slips;
		public PXCancel<T4ASlipFilter> Cancel;

		[PXViewName(CR.Messages.MainContact)]
		public PXSelect<Contact> DefaultCompanyContact;
		protected virtual IEnumerable defaultCompanyContact()
		{
			return OrganizationMaint.GetDefaultContactForCurrentOrganization(this);
		}

		private const string T4ASlipID = "T4A SLIP";

		public T4ASlipsPrepare()
		{
			Slips.SetSelected<T4ASlip.selected>();
			Slips.SetProcessCaption(T4AMessages.Process);
			Slips.SetProcessAllCaption(T4AMessages.ProcessAll);
		}

		protected virtual IEnumerable slips()
		{
			if (Filter.Current != null
				&& Filter.Current.OrgBAccountID.HasValue
				&& !string.IsNullOrEmpty(Filter.Current.Year))
			{
				PXResultset<T4AHistory> results = null;
				//T4ASlipFilter.orgBAccountID.FromCurrent does not work because of weird PxEntityAttribute.OnCommandPrepearing behavior
				results = SelectFrom<T4AHistory>.
						InnerJoin<T4AMasterTable>.
							On<T4AHistory.year.IsEqual<T4AMasterTable.year>.
							And<T4AHistory.revision.IsEqual<BqlCast<T4AMasterTable.revision, IBqlInt>>.
							And<Where<T4AHistory.branchID, Inside<@P.AsInt>>>.
							And<T4AMasterTable.orgBAccountID.IsEqual<@P.AsInt>>>>.
						LeftJoin<T4ASlip>.
							On<T4ASlip.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID>.
							And<T4AHistory.year.IsEqual<T4ASlip.year>>.
							And<T4AHistory.vendorID.IsEqual<T4ASlip.vendorID>.
							And<T4AHistory.boxNbr.IsEqual<T4ASlip.boxNbr>.
							And<T4AHistory.revision.IsEqual<T4ASlip.revision>>>>>.
						Where<T4AHistory.year.IsEqual<T4ASlipFilter.year.FromCurrent>.
							And<T4AMasterTable.revisionSubmitted.IsEqual<True>>>.
						//Assumption - vendor can report only under 1 box number
						AggregateTo<GroupBy<T4AHistory.year>, GroupBy<T4AHistory.revision>, GroupBy<T4AHistory.vendorID>, Sum<T4AHistory.histAmt>, Max<T4ASlip.amtToReport>>.
						OrderBy<T4AHistory.vendorID.Asc, T4AHistory.revision.Desc>.
						View.
						Select(this, Filter.Current?.OrgBAccountID, Filter.Current?.OrgBAccountID, Filter.Current?.OrgBAccountID);

				int? vendorID = null;

				PXCache<T4ASlip> slipsCache = this.Caches<T4ASlip>();

				foreach (PXResult<T4AHistory> item in results)
				{
					T4AHistory t4AHistory = item.GetItem<T4AHistory>();
					T4AMasterTable t4AMasterTable = item.GetItem<T4AMasterTable>();
					//Showing only one record per vendor - with latest revision
					if (vendorID == null || vendorID != t4AHistory.VendorID)
					{
						vendorID = t4AHistory.VendorID;
						//if amount from last revision is less than threshold, it means that submission has been cancelled for this vendor
						//T4A Slips should not be sent out for cancelled submissions
						if (t4AHistory.HistAmt < t4AMasterTable.ThresholdAmount)
						{
							continue;
						}
						T4ASlip t4ASlipsHistory = item.GetItem<T4ASlip>();
						if (
							//If Show All is checked - we don't care about other flags
							Filter.Current?.ShowAll != true &&
							(
								//If Show All is not checked - we show only records that have not been processd yet
								Filter.Current?.ActionType == T4ASlipFilter.actionType.Print && t4ASlipsHistory.Printed == true ||
								Filter.Current?.ActionType == T4ASlipFilter.actionType.Email && t4ASlipsHistory.Emailed == true
							))
						{
							continue;
						}
						Vendor vendor = Vendor.PK.Find(this, t4AHistory.VendorID);
						if (t4ASlipsHistory.OrgBAccountID != null)
						{
							//Selected column may have been updated in cache
							T4ASlip cachedRow = slipsCache.Locate(t4ASlipsHistory);
							if (cachedRow == null)
							{
								slipsCache.SetStatus(t4ASlipsHistory, PXEntryStatus.Held);
								yield return t4ASlipsHistory;
							}
							else
							{
								yield return cachedRow;
							}
						}
						else
						{
							T4ASlip newRow = new T4ASlip()
							{
								OrgBAccountID = Filter.Current.OrgBAccountID,
								VendorID = t4AHistory.VendorID,
								Year = t4AHistory.Year,
								BoxNbr = t4AHistory.BoxNbr,
								Revision = t4AHistory.Revision,
								AmtToReport = t4AHistory.HistAmt,
								Printed = false,
								Emailed = false
							};
							//Selected column may have been updated in cache
							T4ASlip cachedRow = slipsCache.Locate(newRow);
							if (cachedRow != null)
							{
								yield return cachedRow;
							}
							else
							{
								slipsCache.Insert(newRow);
								slipsCache.IsDirty = false;
								yield return newRow;
							}							
						}
					}
				}
			}
		}

		protected void _(Events.FieldDefaulting<T4ASlipFilter.year> e)
		{
			T4ASlipFilter row = e.Row as T4ASlipFilter;
			if (row == null) return;

			T4AMasterTable latestYear = SelectFrom<T4AMasterTable>.
				Where<T4AMasterTable.orgBAccountID.IsEqual<T4AMasterTable.orgBAccountID.AsOptional>
				.And<T4AMasterTable.revisionSubmitted.IsEqual<True>>>
				.AggregateTo<GroupBy<T4AMasterTable.year>>
				.OrderBy<T4AMasterTable.year.Desc>.View.ReadOnly.SelectSingleBound(this, null, row.OrgBAccountID);

			e.NewValue = latestYear?.Year;

			e.Cancel = true;
		}

		protected virtual void _(Events.RowSelected<T4ASlipFilter> e)
		{
			if (e.Row == null) return;
			Slips.SetProcessDelegate(list => ProcessT4ASlips(e.Row, list));

			T4ASlipFilter filter = e.Row as T4ASlipFilter;
			bool showPrintSettings = Filter.Current.ActionType == T4ASlipFilter.actionType.Print && PXAccess.FeatureInstalled<FeaturesSet.deviceHub>();

			PXUIFieldAttribute.SetVisible<T4ASlipFilter.printWithDeviceHub>(e.Cache, filter, showPrintSettings);
			PXUIFieldAttribute.SetVisible<T4ASlipFilter.definePrinterManually>(e.Cache, filter, showPrintSettings);
			PXUIFieldAttribute.SetVisible<T4ASlipFilter.printerID>(e.Cache, filter, showPrintSettings);
			PXUIFieldAttribute.SetEnabled<T4ASlipFilter.definePrinterManually>(e.Cache, filter, filter.PrintWithDeviceHub == true);
			PXUIFieldAttribute.SetEnabled<T4ASlipFilter.printerID>(e.Cache, filter, filter.PrintWithDeviceHub == true && filter.DefinePrinterManually == true);

			//Field is hidden and disabled until AC-349107 is fixed
			PXUIFieldAttribute.SetVisible<T4ASlipFilter.numberOfCopies>(e.Cache, filter, false);
			PXUIFieldAttribute.SetEnabled<T4ASlipFilter.numberOfCopies>(e.Cache, filter, false);
		}

		protected virtual void _(Events.FieldUpdated<T4ASlipFilter.definePrinterManually> e)
		{
			T4ASlipFilter filter = (T4ASlipFilter)e.Row;
			if (filter == null) return;

			if (filter.DefinePrinterManually == true)
			{
				var printerID = new NotificationUtility(this).SearchPrinter(APNotificationSource.Vendor, null, Accessinfo.BranchID);
				e.Cache.SetValueExt<T4ASlipFilter.printerID>(filter, printerID);
			}
		}

		protected static void ProcessT4ASlips(T4ASlipFilter filter, List<T4ASlip> list)
		{
			T4ASlipsPrepare graph = PXGraph.CreateInstance<T4ASlipsPrepare>();
			UploadFileMaintenance filegraph = PXGraph.CreateInstance<UploadFileMaintenance>();
			CRATaxReportProcessing reportGraph = PXGraph.CreateInstance<CRATaxReportProcessing>();
			PXCache<T4ASlip> slipsCache = graph.Caches<T4ASlip>();
			List<byte[]> slipList = new List<byte[]>();
			foreach (T4ASlip slip in list)
			{
				try
				{
					graph.Clear();
					bool vendorConsentError = false;
					byte[] pdf;
					using (PXTransactionScope ts = new PXTransactionScope())
					{
						switch (filter.ActionType)
						{
							case T4ASlipFilter.actionType.Print:
								if (slip.Printed != true) 
									slipsCache.SetValueExt<T4ASlip.printed>(slip, true);
								break;

							case T4ASlipFilter.actionType.Email:
								CanadianVendor canadianVendor = CanadianVendor.PK.Find(graph, slip.VendorID);
								if (canadianVendor.EmailT4AConsent == false)
								{
									vendorConsentError = true;
									break;
								}
								else
								{
									if (slip.Emailed != true)
										slipsCache.SetValueExt<T4ASlip.emailed>(slip, true);
									break;
								}
						}

						slipsCache.Update(slip);
						//PXNoteAttribute.SetFileNotes causes issues in case when T4ASlip is just inserted into cache and not yet present in db
						//To work around it we persist the record first and force clear graph caches.
						graph.Actions.PressSave();
						graph.Clear();

						Guid[] fileIDs = PXNoteAttribute.GetFileNotes(slipsCache, slip);
						if (fileIDs == null || fileIDs.Length == 0)
						{
							CRAReportFilter reportfilter = reportGraph.ReportFilter.Current;
							reportfilter.CRAReportType = CRAReportFilter.cRAReportType.T4A;
							reportfilter.OrgBAccountID = filter.OrgBAccountID;
							reportfilter.Year = filter.Year;
							reportfilter.Revision = slip.Revision.ToString();
							reportGraph.ReportFilter.Update(reportfilter);

							CRAReport reportRecord = reportGraph.Report.Current;

							T4ATaxReporting t4aGraph = reportGraph.GetExtension<T4ATaxReporting>();
							T4AEFileRow t4arow = t4aGraph.DetailsView.Select()
								.Where(result => result.GetItem<T4AEFileRow>().BAccountID == slip.VendorID).FirstOrDefault();

							pdf = T4APdfHelper.GetTaxFormPdf(graph, filter, slip, reportRecord, t4arow);
							string filename = $"T4ASlip-{filter.Year}-{slip.VendorID}.pdf";
                            PX.SM.FileInfo fileinfo = new PX.SM.FileInfo(filename, null, pdf);
							filegraph.SaveFile(fileinfo, FileExistsAction.CreateVersion);

							if (fileinfo.UID.HasValue)
							{
								PXNoteAttribute.SetFileNotes(slipsCache, slip, fileinfo.UID.Value);
							}

							graph.Actions.PressSave();
							slipList.Add(pdf);
						}
						else
						{
							slipList.Add(filegraph.GetFile(fileIDs[0]).BinData);
						}
						if (filter.ActionType == T4ASlipFilter.actionType.Email && !vendorConsentError)
						{
							NotificationUtility utility = new NotificationUtility(graph);

							Vendor vendor = Vendor.PK.Find(graph, slip.VendorID);
							var setup = utility.SearchSetup(APNotificationSource.Vendor, T4ASlipID, filter.BranchID);

							if (setup == (null, null))
							{
								throw new PXException(Messages.CA.MailingIdNotFound, T4ASlipID);
							}

							var nsIDs = new[] { setup.SetupWithBranch?.SetupID, setup.SetupWithoutBranch?.SetupID };

							NotificationSource ns = utility.GetSource(APNotificationSource.Vendor, vendor, nsIDs, filter.BranchID);

							if (ns == null)
							{
								throw new PXException(Messages.CA.CheckMailingOnVendor, vendor.AcctCD, T4ASlipID);
							}

							List<Guid?> slipFileIDs = new List<Guid?>();
							foreach (var fileID in PXNoteAttribute.GetFileNotes(slipsCache, slip)) slipFileIDs.Add(fileID);
							slipsCache.Current = slip;
							graph.GetExtension<T4ASlipsPrepare_ActivityDetailsExt>().SendNotification<T4ASlip>(APNotificationSource.Vendor, T4ASlipID, filter.BranchID, null, attachments: slipFileIDs);
						}
						ts.Complete();
					}

					PXProcessing.SetCurrentItem(slip);
					if (vendorConsentError)
						PXProcessing.SetError(list.IndexOf(slip), T4AMessages.T4AEmailConsentError);
					else
					{						
						PXProcessing.SetProcessed();
					}
				}
				catch (Exception e)
				{
					PXProcessing.SetError(list.IndexOf(slip), e.Message);
				}
			}

			if (filter.ActionType == T4ASlipFilter.actionType.Print)
			{
				graph.PrintCombinedPdf(filter, slipList, filegraph);
			}
			
		}

		private void PrintCombinedPdf(T4ASlipFilter filter, List<byte[]> slipList, UploadFileMaintenance filegraph)
		{
			PX.SM.FileInfo fileInfo = T4APdfHelper.GetCombinedPdfFile(slipList.ToArray(), filter.OrgBAccountID.ToString(), filter.Year);

			if (filter.PrintWithDeviceHub == false)
				throw new PXRedirectToFileException(fileInfo, false);
			else
			{
				filegraph.SaveFile(fileInfo, FileExistsAction.CreateVersion);

				if (fileInfo.UID.HasValue)
				{
					LongOperationManager.StartAsyncOperation(ct => SendToPrint(filter, fileInfo.UID.ToString(), ct));
				}
			}
		}

		public virtual async System.Threading.Tasks.Task SendToPrint(T4ASlipFilter filter, string fileUID, CancellationToken cancellationToken)
		{
			const string PdfFileDescription = "T4A slip pdf file";
			const string DummyReportID = "AA000000";

			Guid? printerID;

			if (filter.DefinePrinterManually != true)
			{
				printerID = new NotificationUtility(this).SearchPrinter(APNotificationSource.Vendor, DummyReportID, Accessinfo.BranchID);
			}
			else
				printerID = filter.PrinterID;

			if (printerID != null)
			{
				await SMPrintJobMaint.CreatePrintJobForRawFile(
					new PXAdapter(PXView.Dummy.For<T4ASlip>(this))
					{
						MassProcess = true,
						Arguments =
							{
								[nameof(IPrintable.PrintWithDeviceHub)] = filter.PrintWithDeviceHub,
								[nameof(IPrintable.DefinePrinterManually)] = filter.DefinePrinterManually,
								[nameof(IPrintable.PrinterID)] = printerID,
								[nameof(IPrintable.NumberOfCopies)] = filter.NumberOfCopies
							}
					},
					delegate { return printerID; },
					APNotificationSource.Vendor,
					DummyReportID,
					Accessinfo.BranchID,
					new Dictionary<string, string> { { "FILEID", fileUID } },
					PdfFileDescription, cancellationToken);
			}
		}
	}
}
