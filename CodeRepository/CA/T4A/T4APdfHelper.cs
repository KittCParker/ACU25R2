using System;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.CS;
using PX.Data.BQL.Fluent;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.GL;
using PX.Objects.Localizations.CA.Messages;
using PX.Objects.PR;
using PX.Objects.AP;
using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf.IO;
using PdfSharp.Pdf;
using PX.Payroll.GovernmentSlips;
using System.IO;
using PdfSharp.Drawing.Layout;
using PdfSharp.Pdf.AcroForms;
using PX.Data.BQL;
using PX.Common;
using PX.Api;

namespace PX.Objects.Localizations.CA
{
	public class T4APdfSlip
	{
		public int Year { get; set; }
		public string PayerName { get; set; }
		public string RecipientAccountNumberBox13 { get; set; }
		public string RecipientLastName { get; set; }
		public string RecipientFirstName { get; set; }
		public string RecipientInitial { get; set; }
		public string RecipientAddress { get; set; }
		public string RecipientSIN {  get; set; }
		public string Box20 { get; set; }
		public string Box48 { get; set; }
		public string Box28 { get; set; }
		public string Box28Amount { get; set; }

		public virtual Dictionary<string, string> GetPdfFieldValuePairs()
		{
			Dictionary<string, string> result = new Dictionary<string, string>();
			System.Reflection.PropertyInfo[] properties = this.GetType().GetProperties();

			foreach (System.Reflection.PropertyInfo property in properties)
			{
				object value = property.GetValue(this);
				string valueToDisplay;
				if (property.PropertyType == typeof(decimal?) && value != null)
				{
					valueToDisplay = T4APdfHelper.FormatDecimal((decimal)value);
				}
				else if (value != null)
				{
					valueToDisplay = value.ToString();
				}
				else
				{
					valueToDisplay = string.Empty;
				}

				result.Add(property.Name, valueToDisplay);
			}

			return result;
		}
	}

	public class T4APdfHelper
	{
		public static byte[] GetTaxFormPdf(PXGraph graph, T4ASlipFilter filter, T4ASlip slip, CRAReport reportRecord, T4AEFileRow t4aow)
		{
			if (filter == null || slip == null)
			{
				return null;
			}

			T4APdfSlip t4APdfSlip = new T4APdfSlip();

			t4APdfSlip.Year = int.Parse(filter.Year);
			t4APdfSlip.PayerName = reportRecord.AcctName;

			bool isIndividual = !(String.IsNullOrEmpty(t4aow.SIN) || t4aow.SIN == "000000000");

			if (isIndividual)
			{
				t4APdfSlip.RecipientSIN = FormatSIN(t4aow.SIN);
				t4APdfSlip.RecipientLastName = t4aow.LastName;
				t4APdfSlip.RecipientFirstName = t4aow.FirstName;
				t4APdfSlip.RecipientInitial = t4aow.Initial;
			}
			else
			{
				t4APdfSlip.RecipientAccountNumberBox13 = t4aow.ProgramNumber;
				t4APdfSlip.RecipientAddress = t4aow.VendorName + "\n";
			}

			if (!string.IsNullOrEmpty(t4aow.AddrLine1))
				t4APdfSlip.RecipientAddress += "\n" + t4aow.AddrLine1;

			if (!string.IsNullOrEmpty(t4aow.AddrLine2))
				t4APdfSlip.RecipientAddress += ", " + t4aow.AddrLine2;

			if (!string.IsNullOrEmpty(t4aow.CityName))
				t4APdfSlip.RecipientAddress += "\n" + t4aow.CityName;

			if (!string.IsNullOrEmpty(t4aow.ProvCD))
				t4APdfSlip.RecipientAddress += " " + t4aow.ProvCD;

			if (!string.IsNullOrEmpty(t4aow.PostalCD))
				t4APdfSlip.RecipientAddress += "  " + t4aow.PostalCD;

			switch (slip.BoxNbr)
			{
				case T4ABoxListAttribute.Box20:
					t4APdfSlip.Box20 = FormatAmtToReport(slip.AmtToReport);
					break;
				case T4ABoxListAttribute.Box28:
					t4APdfSlip.Box28 = "28";
					t4APdfSlip.Box28Amount = FormatAmtToReport(slip.AmtToReport);
					break;
				case T4ABoxListAttribute.Box48:
					t4APdfSlip.Box48 = FormatAmtToReport(slip.AmtToReport);
					break;
			}

			return GetTaxFormPdfFile(graph, t4APdfSlip, filter.Year);
		}

		public static byte[] GetTaxFormPdfFile(PXGraph graph, T4APdfSlip slip, string year)
		{
			SlipInfo slipInfo = GetSlipInfo(graph, T4AMessages.T4A, int.Parse(year));
			Dictionary<string, string> slipFieldValues = slip.GetPdfFieldValuePairs();

			PdfDocument pdfDocument;
			using (MemoryStream memoryStream = new MemoryStream())
			{
				memoryStream.Write(slipInfo.SlipData, 0, slipInfo.SlipData.Length);
				pdfDocument = PdfReader.Open(memoryStream, PdfDocumentOpenMode.Modify);
			}

			foreach (SlipField slipField in slipInfo.SlipFields)
			{
				if (!slipFieldValues.TryGetValue(slipField.FieldName, out string valueToAdd))
				{
					continue;
				}

				using (XGraphics slipPage = XGraphics.FromPdfPage(pdfDocument.Pages[slipField.Page]))
				{
					FillSlipPageField(pdfDocument, slipPage, slipField, valueToAdd);
				}
			}

			string errorMessage = null;
			if (pdfDocument.CanSave(ref errorMessage))
			{
				using (MemoryStream memoryStream = new MemoryStream())
				{
					pdfDocument.Save(memoryStream, false);
					byte[] data = memoryStream.ToArray();
					return data;
				}
			}

			throw new PXException(errorMessage);
		}

		public static SlipInfo GetSlipInfo(PXGraph graph,string governmentSlipName, int year)
		{
			PRGovernmentSlip governmentSlip = SelectFrom<PRGovernmentSlip>
				.Where<PRGovernmentSlip.slipName.IsEqual<P.AsString>
					.And<PRGovernmentSlip.year.IsLessEqual<P.AsInt>>>.OrderBy<PRGovernmentSlip.year.Desc>
				.View.SelectSingleBound(graph, null, governmentSlipName, year);
			if (governmentSlip?.Year == null)
			{
				//if no slips found - take the earliest available version
				governmentSlip = SelectFrom<PRGovernmentSlip>
					.Where<PRGovernmentSlip.slipName.IsEqual<P.AsString>>
						.OrderBy<PRGovernmentSlip.year.Asc>
					.View.SelectSingleBound(graph, null, governmentSlipName);
				if (governmentSlip?.Year == null)
				{
					throw new PXException(T4AMessages.T4APdfFormNotFound);
				}
			}
			PRGovernmentSlipField[] slipFields = SelectFrom<PRGovernmentSlipField>
				.Where<PRGovernmentSlipField.slipName.IsEqual<P.AsString>
					.And<PRGovernmentSlipField.year.IsEqual<P.AsInt>>>
				.View.Select(graph, governmentSlipName, governmentSlip.Year)
				.Select<PXResult<PRGovernmentSlipField>, PRGovernmentSlipField>(res => res.GetItem<PRGovernmentSlipField>()).ToArray();
			SlipInfo slipInfo = GovernmentSlipExtensions.GetSlipInfo(governmentSlip, slipFields);

			return slipInfo;
		}

		public static void FillSlipPageField(PdfDocument pdfDocument, XGraphics slipPage, SlipField slipField, string valueToAdd)
		{
			if (slipField.Fillable)
			{
				PdfAcroForm pdfAcroForm = pdfDocument.AcroForm;

				PdfAcroField pdfAcroField = pdfAcroForm.Fields[slipField.FieldCode];
				pdfAcroField.Value = new PdfString(valueToAdd);
			}
			else
			{
				XRect fieldRectangle = new XRect(slipField.LeftX.Value, slipField.TopY.Value, slipField.Width.Value, slipField.Height.Value);
				XBrush brush = Enum.TryParse(slipField.Color, out XKnownColor knownColor) ? new XSolidBrush(XColor.FromKnownColor(knownColor)) : XBrushes.Black;

				if (slipField.DataType == SlipFieldType.CheckBox)
				{
					valueToAdd = bool.TryParse(valueToAdd, out bool boolValue) && boolValue ? "X" : null;
				}

				if (valueToAdd != null)
				{
					XPdfFontOptions fontOptions = new XPdfFontOptions(PdfFontEncoding.Unicode);
					XFont font = new XFont(slipField.FontName, slipField.FontSize.Value, XFontStyle.Regular, fontOptions);
					XStringFormat stringFormat = new XStringFormat();
					if (slipField.Alignment == SlipFieldAlignment.Left)
					{
						stringFormat.Alignment = XStringAlignment.Near;
					}
					else if (slipField.Alignment == SlipFieldAlignment.Center)
					{
						stringFormat.Alignment = XStringAlignment.Center;
					}
					else
					{
						stringFormat.Alignment = XStringAlignment.Far;
					}

					if (slipField.Multiline)
					{
						XTextFormatter textFormatter = new XTextFormatter(slipPage);
						textFormatter.DrawString(valueToAdd, font, brush, fieldRectangle, stringFormat);
					}
					else
					{
						slipPage.DrawString(valueToAdd, font, brush, fieldRectangle, stringFormat);
					}
				}
			}
		}

		public static PX.SM.FileInfo GetCombinedPdfFile(byte[][] pdfSlips, string payerName, string year)
		{
			PdfDocument combinedPdfDocument = new PdfDocument();

			foreach (byte[] slip in pdfSlips)
			{
				PdfDocument currentPdfDocument;
				using (MemoryStream memoryStream = new MemoryStream())
				{
					byte[] documentData = slip;
					memoryStream.Write(documentData, 0, documentData.Length);
					currentPdfDocument = PdfReader.Open(memoryStream, PdfDocumentOpenMode.Import);
				}

				foreach (PdfPage page in currentPdfDocument.Pages)
				{
					combinedPdfDocument.AddPage(page);
				}
			}

			string errorMessage = null;
			if (combinedPdfDocument.CanSave(ref errorMessage))
			{
				using (MemoryStream memoryStream = new MemoryStream())
				{
					combinedPdfDocument.Save(memoryStream, false);
					byte[] data = memoryStream.ToArray();
					return new PX.SM.FileInfo(string.Format("T4A-Slips-{0}-{1}.pdf", payerName, year), null, data);
				}
			}

			throw new PXException(errorMessage);
		}

		public static string FormatDecimal(decimal? value)
		{
			if (value == null)
			{
				return string.Empty;
			}

			return value.Value.ToString("0.00");
		}

		public static string FormatAmtToReport(decimal? value)
		{
			if (value == null)
			{
				return string.Empty;
			}

			return value.Value.ToString("N", CultureInfo.CurrentCulture.NumberFormat);
		}

		public static string FormatSIN(string socialInsuranceNumber)
		{
			if (!string.IsNullOrWhiteSpace(socialInsuranceNumber) && socialInsuranceNumber.Length == 9)
			{
				return socialInsuranceNumber.Insert(6, " ").Insert(3, " ");
			}

			return socialInsuranceNumber;
		}
	}
}
