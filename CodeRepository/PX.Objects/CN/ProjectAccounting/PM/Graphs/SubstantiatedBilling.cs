using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CA;
using PX.Objects.CN.ProjectAccounting.PM.DAC;
using PX.Objects.GL;
using PX.Objects.GL.FinPeriods;
using PX.Objects.PM;
using PX.Reports;
using PX.Reports.Controls;
using PX.Reports.Data;
using PX.SM;

using CRMessages = PX.Objects.CR.Messages;

namespace PX.Objects.CN.ProjectAccounting.PM.Graphs
{
	public class SubstantiatedBilling : PXGraph<SubstantiatedBilling>
	{
		public static readonly HashSet<string> ValidImageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			".bmp",
			".gif",
			".jpeg",
			".jpg",
			".png",
			".tif",
			".tiff"
		};

		public const string PdfExtension = ".pdf";

		protected int queryTimeout;

		protected IDictionary<string, string> OrigDocTypes
			= new PMOrigDocType.ListAttribute().ValueLabelDic;

		protected IDictionary<string, string> APOrigDocTypes
			= new APDocType.ListAttribute().ValueLabelDic;

		[InjectDependency]
		protected IReportLoaderService ReportLoader { get; private set; }

		[InjectDependency]
		protected IReportRenderer ReportRenderer { get; private set; }

		[InjectDependency]
		public IFinPeriodRepository FinPeriodRepository { get; set; }

		#region Views

		public PXCancel<Substantial> Cancel;

		public PXFilter<Substantial> MasterView;

		public SelectFrom<PMTran>
			.InnerJoin<PMAccountGroup>
				.On<PMAccountGroup.groupID.IsEqual<PMTran.accountGroupID>>
			.LeftJoin<PMRegister>.On<
				PMRegister.module.IsEqual<PMTran.tranType>
				.And<PMRegister.refNbr.IsEqual<PMTran.refNbr>>>
			.LeftJoin<APRegister>.On<
				APRegister.docType.IsEqual<PMTran.origTranType>
				.And<APRegister.refNbr.IsEqual<PMTran.origRefNbr>>>
			.LeftJoin<CAAdj>.On<
				CAAdj.adjTranType.IsEqual<PMTran.origTranType>
				.And<CAAdj.adjRefNbr.IsEqual<PMTran.origRefNbr>>>
			.LeftJoin<CASplit>.On<
				CASplit.projectID.IsEqual<PMTran.projectID>
				.And<CASplit.adjTranType.IsEqual<CAAdj.adjTranType>>
				.And<CASplit.adjRefNbr.IsEqual<CAAdj.adjRefNbr>>
				.And<CASplit.lineNbr.IsEqual<PMTran.origLineNbr>>>
			.LeftJoin<Batch>.On<
				PMTran.origModule.IsEqual<BatchModule.moduleGL>
				.And<Batch.module.IsEqual<PMTran.origModule>>
				.And<Batch.batchNbr.IsEqual<PMTran.batchNbr>>>
			.LeftJoin<GLTran>.On<
				GLTran.module.IsEqual<Batch.module>
				.And<GLTran.batchNbr.IsEqual<Batch.batchNbr>>
				.And<GLTran.lineNbr.IsEqual<PMTran.origLineNbr>>>
			.LeftJoin<NoteDoc>.On<
				APRegister.noteID.IsEqual<NoteDoc.noteID>
				.Or<PMRegister.noteID.IsEqual<NoteDoc.noteID>>
				.Or<CAAdj.noteID.IsEqual<NoteDoc.noteID>>
				.Or<Batch.noteID.IsEqual<NoteDoc.noteID>>
				.Or<Brackets<
					Substantial.includeLineAttachments.FromCurrent.IsEqual<True>
					.And<PMTran.noteID.IsEqual<NoteDoc.noteID>>>>
				.Or<Brackets<
					Substantial.includeLineAttachments.FromCurrent.IsEqual<True>
					.And<GLTran.noteID.IsEqual<NoteDoc.noteID>>>>
				.Or<Brackets<
					Substantial.includeLineAttachments.FromCurrent.IsEqual<True>
					.And<CASplit.noteID.IsEqual<NoteDoc.noteID>>>>>
			.InnerJoin<UploadFile>
				.On<UploadFile.fileID.IsEqual<NoteDoc.fileID>>
			.Where<
				PMTran.projectID.IsEqual<Substantial.projectID.FromCurrent>
				.And<PMAccountGroup.type.IsEqual<AccountType.expense>>
				.And<Brackets<
					Brackets<
						Substantial.mode.FromCurrent.IsEqual<SubstantiatedBillingMode.dateOnly>
						.And<PMTran.tranDate.IsBetween<Substantial.fromDate.FromCurrent, Substantial.toDate.FromCurrent>>>
					.Or<Brackets<
						Substantial.mode.FromCurrent.IsEqual<SubstantiatedBillingMode.proFormaAndDate>
						.And<PMTran.tranDate.IsBetween<Substantial.fromDate.FromCurrent, Substantial.toDate.FromCurrent>>>>
					.Or<Brackets<
						Substantial.mode.FromCurrent.IsEqual<SubstantiatedBillingMode.proFormaOnly>
						.And<PMTran.proformaRefNbr.IsEqual<Substantial.proFormaRefNbr.FromCurrent>>>>
					.Or<Brackets<
						Substantial.mode.FromCurrent.IsEqual<SubstantiatedBillingMode.proFormaAndDate>
						.And<PMTran.proformaRefNbr.IsEqual<Substantial.proFormaRefNbr.FromCurrent>>>>>>
				.And<Brackets<
					Substantial.includeNonBillable.FromCurrent.IsEqual<True>
					.Or<PMTran.billable.IsEqual<True>>>>>
			.AggregateTo<
				GroupBy<PMTran.costCodeID>,
				GroupBy<PMTran.tranType>,
				GroupBy<PMTran.origRefNbr>,
				GroupBy<PMTran.refNbr>,
				GroupBy<UploadFile.fileID>>
			.OrderBy<
				PMTran.projectID.Asc,
				PMTran.costCodeID.Asc,
				PMTran.tranType.Asc,
				PMTran.origRefNbr.Asc,
				PMTran.refNbr.Asc>
			.View
			AttachmentsView;

		#endregion

		#region Timeout

		public class ReflectionMethods
		{
			public static void SetPrivatePropertyValue<T>(T obj, string propertyName, object newValue)
			{
				// add a check here that the object obj and propertyName string are not null
				foreach (FieldInfo fi in obj.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
				{
					if (fi.Name.ToLower().Contains(propertyName.ToLower()))
					{
						fi.SetValue(obj, newValue);
						break;
					}
				}
			}
		}

		#endregion

		protected virtual void _(Events.FieldDefaulting<Substantial, Substantial.fromDate> e)
		{
			if (e.Row == null)
				return;

			var organizationID = PXAccess.GetParentOrganizationID(Accessinfo.BranchID);
			var period = FinPeriodRepository.FindFinPeriodByDate(Accessinfo.BusinessDate, organizationID);
			var periodID = period?.FinPeriodID;
			if (!string.IsNullOrEmpty(periodID))
				e.NewValue = FinPeriodRepository.PeriodStartDate(periodID, organizationID);
		}

		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.SelectorVisible)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<PMProforma.description> e) { }

		#region Actions

		public PXAction<Substantial> GetFile;

		[PXButton]
		[PXUIField(DisplayName = "Download Report")]
		protected IEnumerable getFile(PXAdapter a)
		{
			Check();
			List<byte[]> reportBytes = new List<byte[]>();
			PX.SM.FileInfo file = null;

			using (Report report = ReportLoader.LoadReport("PM650000", incoming: null))
			{
				if (report == null)
					throw new Exception("Unable to access Acumatica report writter for specified report : " + "PM650000");

				Dictionary<string, string> prams = new Dictionary<string, string>();
				PMProject project = PXSelect<PMProject, Where<PMProject.contractID, Equal<Current<Substantial.projectID>>>>.Select(this);
				prams["ProjectID"] = project.ContractCD;
				prams["TranMode"] = MasterView.Current.Mode;
				prams["DateFrom"] = MasterView.Current.FromDate.ToString();
				prams["DateTo"] = MasterView.Current.ToDate.ToString();
				prams["ProFormaRefNbr"] = MasterView.Current.ProFormaRefNbr;
				prams["IncludeNonBillable"] = MasterView.Current.IncludeNonBillable.ToString();

				ReportLoader.InitDefaultReportParameters(report, prams);
				ReflectionMethods.SetPrivatePropertyValue(PXDatabase.Provider, "queryTimeout", 900);

				using (StreamManager streamMgr = new StreamManager())
				{
					ReportRenderer.Render(RenderType.FilterPdf, report, deviceInfo: null, streamMgr);
					string fileName = string.Format("SubstantiatedBilling #{0}.pdf", prams);
					file = new PX.SM.FileInfo(fileName, null, streamMgr.MainStream.GetBytes());
					reportBytes.Add(file.BinData);
				}
			}

			file = null;
			byte[] mergedBytes = MergePDFs(reportBytes);
			string date = DateTime.Today.ToShortDateString().Replace("/", "-");
			string fileNameSub = string.Format("SubstantiatedBilling_{0}.pdf", date);
			file = new PX.SM.FileInfo(fileNameSub, "", mergedBytes);
			if (file == null)
				return a.Get();

			throw new PXRedirectToFileException(file, true);
		}

		#endregion

		#region validation

		/// <summary>
		/// Validates the form on submit button click
		/// </summary>
		public void Check()
		{
			var current = MasterView.Current;

			if (current?.ProjectID == null
				|| ((current.Mode == SubstantiatedBillingMode.DateOnly || current.Mode == SubstantiatedBillingMode.ProFormaAndDate)
					&& (current.FromDate == null || current.ToDate == null))
				|| ((current.Mode == SubstantiatedBillingMode.ProFormaOnly || current.Mode == SubstantiatedBillingMode.ProFormaAndDate)
					&& current.ProFormaRefNbr == null))
					throw new Exception("Provide value into Paramaters");

			if (current.FromDate > current.ToDate)
				throw new Exception(CRMessages.EndDateLessThanStartDate);


		}

		#endregion

		#region Merging Pdf

		/// <summary>
		/// Creates pdf document based on the input list. PDF is generated with the list of invoice attachments listed in the report.
		/// </summary>
		/// <param name="reportBytes">The input List of type byte[] contains info related to the report PM650000 (Substantial Billing Report).</param>
		/// <returns>pdf document in byte array format</returns>
		public byte[] MergePDFs(List<byte[]> reportBytes)
		{
			var addedFileIds = new HashSet<Guid>();

			PdfDocument pdfDocument = new PdfDocument();
			PdfPage destinationPage = null;

			foreach (PdfPage page in PdfReader.Open(new MemoryStream(reportBytes[0]), PdfDocumentOpenMode.Import).Pages)
				destinationPage = pdfDocument.AddPage(page);

			PdfOutline pdfOutline = pdfDocument.Outlines.Add("Report Summary", pdfDocument.Pages[0], true, PdfOutlineStyle.Bold, XColors.DarkBlue);

			PreferencesEmail prefs = PXSelect<PreferencesEmail>.Select(this);
			string url = $"{prefs?.NotificationSiteUrl?.TrimEnd('/')}/(W(2))/Frames/GetFile.ashx?CompanyID={Accessinfo.CompanyName}&fileID=";

			var filesToUpload = new Dictionary<string, List<UploadFile>>();

			foreach (PXResult<PMTran, PMAccountGroup, PMRegister, APRegister, CAAdj, CASplit, Batch, GLTran, NoteDoc, UploadFile> pxResult in AttachmentsView.Select())
			{
				PMRegister pmRegister = pxResult;
				PMTran pmTran = pxResult;
				var tranType = pmTran.TranType;
				UploadFile uploadFile = pxResult;
				if (string.IsNullOrEmpty(pmTran.RefNbr) && string.IsNullOrEmpty(pmTran.OrigRefNbr))
					continue;

				var extension = Path.GetExtension(uploadFile.Name);
				if (!string.Equals(extension, PdfExtension, StringComparison.OrdinalIgnoreCase)
					&& !ValidImageExtensions.Contains(extension))
					continue;

				if (!addedFileIds.Add(uploadFile.FileID.GetValueOrDefault()))
					continue;

				var documentName = GetDocumentName(pmTran, pmRegister);
				if (!filesToUpload.TryGetValue(documentName, out var documentFiles))
				{
					documentFiles = new List<UploadFile>();
					filesToUpload[documentName] = documentFiles;
				}
				documentFiles.Add(uploadFile);
			}

			foreach (var documentName in filesToUpload.Keys.OrderBy(key => key, StringComparer.OrdinalIgnoreCase))
			{
				pdfOutline = pdfDocument.Outlines.Add(documentName, destinationPage, true, PdfOutlineStyle.Bold, XColors.DarkBlue);

				foreach (var uploadFile in filesToUpload[documentName].OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase))
				{
					UploadFileRevision uploadFileRevision = SelectFrom<UploadFileRevision>
						.Where<
							UploadFileRevision.fileID.IsEqual<P.AsGuid>
							.And<UploadFileRevision.fileRevisionID.IsEqual<P.AsInt>>>
						.View.ReadOnly
						.Select(this, uploadFile.FileID, uploadFile.LastRevisionID);
					if (uploadFileRevision == null)
						continue;

					var extension = Path.GetExtension(uploadFile.Name);
					if (string.Equals(extension, PdfExtension, StringComparison.OrdinalIgnoreCase))
					{
						try
						{
                                var pdfDoc = PdfReader.Open(new MemoryStream(uploadFileRevision.Data), PdfDocumentOpenMode.Import);
							foreach (PdfPage page in pdfDoc.Pages)
								destinationPage = pdfDocument.AddPage(page);
						}
						catch
						{
							PdfPage page = pdfDocument.AddPage();
							AddLink(page, "The PDF file that is available by the following link has a specific structure and cannot be displayed in this report:",
								uploadFile.Name, url + uploadFile.FileID.ToString());
						}
					}
					else
					{
						destinationPage = pdfDocument.AddPage();
                            AddImage(destinationPage, uploadFileRevision.Data);
					}
					pdfOutline.Outlines.Add(uploadFile.Name ?? "", destinationPage, true);
				}
			}

			using (MemoryStream memoryStream = new MemoryStream())
			{
				pdfDocument.Save(memoryStream, false);
				return memoryStream.ToArray();
			}
		}

		private string GetDocumentName(PMTran pmTran, PMRegister pmRegister)
		{
			if (pmTran == null)
				return string.Empty;

			var refNbr = pmTran.TranType == BatchModule.PM ? pmTran.RefNbr : pmTran.OrigRefNbr;

			if (pmTran.TranType == BatchModule.GL && string.IsNullOrEmpty(refNbr))
				return $"{BatchModule.GL} {pmTran.BatchNbr}";

			if (OrigDocTypes.TryGetValue(pmRegister?.OrigDocType ?? string.Empty, out var docType))
				return $"{docType} {refNbr}";

			if (pmTran.TranType == BatchModule.CA)
			{
				var index = Array.IndexOf(CATranType.Values, pmTran.OrigTranType ?? string.Empty);
				if (index >= 0)
					docType = CATranType.Labels[index];
			}
			else if (pmTran.TranType == BatchModule.AP
				&& APOrigDocTypes.TryGetValue(pmTran.OrigTranType ?? string.Empty, out var apTypeName))
			{
				docType = apTypeName;
			}
			else
			{
				docType = string.Empty;
			}

			return string.IsNullOrEmpty(docType) ? refNbr : $"{docType} {refNbr}";
		}

		private void AddLink(PdfPage page, string message, string name, string url)
		{
			XGraphics gfx = XGraphics.FromPdfPage(page);
			var xrect = new XRect(new XPoint(30, 30), new XSize(600, 30));
			var rect = gfx.Transformer.WorldToDefaultPage(xrect);
			var pdfrect = new PdfRectangle(rect);
			page.AddWebLink(pdfrect, url);
			gfx.DrawString(message, new XFont("Calibri", 10, XFontStyle.Regular), XBrushes.Red, xrect, XStringFormats.TopLeft);
			gfx.DrawString(name, new XFont("Calibri", 10, XFontStyle.Underline), XBrushes.Blue, xrect, XStringFormats.BottomLeft);
		}

		private void AddImage(PdfPage page, byte[] imageData)
		{
			XGraphics graphics = XGraphics.FromPdfPage(page);
			XImage image = XImage.FromStream(new MemoryStream(imageData));
			double scaleWidth = page.Width / image.PixelWidth;
			double scaleHeight = page.Height / image.PixelHeight;
			double scale = Math.Min(scaleWidth, scaleHeight);
			graphics.DrawImage(image, 0, 0, image.PixelWidth * scale, image.PixelHeight * scale);
		}

		#endregion

		#region Parameters

		[PXHidden]
		[Serializable]
		public class Substantial : PXBqlTable, IBqlTable
		{
			/// <summary>
			/// Project for which the report is displayed
			/// </summary>
			[PXDefault]
			[Project(
				typeof(Where<
					PMProject.baseType, Equal<CT.CTPRType.project>,
					And<PMProject.nonProject, NotEqual<True>>>),
				WarnIfCompleted = false)]
			public virtual int? ProjectID { get; set; }
			public abstract class projectID : BqlInt.Field<projectID> {}

			/// <summary>
			/// Transaction selection mode
			/// </summary>
			[PXString(1, IsFixed = true)]
			[PXUIField(DisplayName = "Select Transactions By", Required = true)]
			[SubstantiatedBillingMode.StringList]
			[PXUnboundDefault(SubstantiatedBillingMode.DateOnly)]
			public virtual string Mode { get; set; }
			public abstract class mode : BqlString.Field<mode> {}

			/// <summary>
			/// Start of the period
			/// </summary>
			[PXDBDate]
			[PXUIField(DisplayName = "Start Date", Visibility = PXUIVisibility.SelectorVisible)]
			public virtual DateTime? FromDate { get; set; }
			public abstract class fromDate : BqlDateTime.Field<fromDate> {}

			/// <summary>
			/// End of the period
			/// </summary>
			[PXDBDate]
			[PXDefault(typeof(AccessInfo.businessDate), PersistingCheck = PXPersistingCheck.Nothing)]
			[PXUIField(DisplayName = "End Date")]
			public virtual DateTime? ToDate { get; set; }
			public abstract class toDate : BqlDateTime.Field<toDate> {}

			/// <summary>
			/// The reference number of the pro forma invoice
			/// </summary>
			[PXString(PMProforma.refNbr.Length)]
			[PXUIField(DisplayName = "Pro Forma Invoice Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
			[PXSelector(
				typeof(SelectFrom<PMProforma>
					.Where<
						PMProforma.projectID.IsEqual<projectID.FromCurrent>
						.And<PMProforma.corrected.IsNotEqual<True>>>
					.OrderBy<PMProforma.refNbr.Desc>
					.SearchFor<PMProforma.refNbr>),
				DescriptionField = typeof(PMProforma.description))]
			public virtual string ProFormaRefNbr { get; set; }
			public abstract class proFormaRefNbr : BqlString.Field<proFormaRefNbr> {}

			/// <summary>
			/// Whether non-billable transactions should be included in the report
			/// </summary>
			[PXBool]
			[PXUIField(DisplayName = "Include Non-Billable Transactions")]
			[PXUnboundDefault(true)]
			public virtual bool? IncludeNonBillable { get; set; }
			public abstract class includeNonBillable : BqlBool.Field<includeNonBillable> {}

			[PXBool]
			[PXUIField(DisplayName = "Copy Line Attachments to Report")]
			[PXUnboundDefault(true)]
			public virtual bool? IncludeLineAttachments { get; set; }
			public abstract class includeLineAttachments : BqlBool.Field<includeLineAttachments> {}
		}

		#endregion
	}
}
