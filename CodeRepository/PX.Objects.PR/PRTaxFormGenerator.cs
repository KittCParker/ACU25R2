using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Pdf;
using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.IO;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.GL.DAC;
using PX.Payroll;
using PX.Payroll.Data;
using PX.Payroll.Data.Vertex;
using PX.Payroll.GovernmentSlips;
using PX.Payroll.Proxy;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace PX.Objects.PR
{
	public class PRTaxFormGenerator : PXGraph<PRTaxFormGenerator>
	{
		public const string T4AmountsTag = "T4_AMT";
		public const string RL1AmountsTag = "Montants";

		public const string CanFITTaxUniqueCode = "478_700000000";
		public const string QCPITTaxUniqueCode = "500_700190000";
		public const string CanCPPTaxUniqueCode = "474_700000000";
		public const string CanQPPTaxUniqueCode = "476_700000000";
		public const string CanEITaxUniqueCode = "472_700000000";
		public const string CanPPIPTaxUniqueCode = "448_700000000";

		public const string ProvinceIncomeTaxPrefix = "500_";

		public const string CheckMark = "X";

		[InjectDependency]
		protected IPayrollSettingsCache SettingsCache { get; set; }

		#region Views

		public SelectFrom<PRGovernmentSlip>
			.Where<PRGovernmentSlip.slipName.IsEqual<P.AsString>
				.And<PRGovernmentSlip.year.IsEqual<P.AsInt>>>.View GovernmentSlips;

		public SelectFrom<PRGovernmentSlipField>
			.Where<PRGovernmentSlipField.slipName.IsEqual<P.AsString>
				.And<PRGovernmentSlipField.year.IsEqual<P.AsInt>>>.View GovernmentSlipFields;

		public SelectFrom<PREmployeeAttribute>
			.Where<MatchPRCountry<PREmployeeAttribute.countryID>
				.And<PREmployeeAttribute.bAccountID.IsEqual<P.AsInt>>
				.And<PREmployeeAttribute.canadaReportMapping.IsEqual<P.AsInt>>>.View EmployeeAttributes;

		public SelectFrom<PRCompanyTaxAttribute>
			.Where<MatchPRCountry<PREmployeeAttribute.countryID>
				.And<PRCompanyTaxAttribute.canadaReportMapping.IsEqual<P.AsInt>>>.View CompanyAttributes;

		#endregion Views

		public static List<TaxFormFile> GetTaxFormFiles(TaxFormRequestParameters parameters)
		{
			PRTaxFormGenerator taxFormGenerator = PXGraph.CreateInstance<PRTaxFormGenerator>();

			Slip slip;
			switch (parameters.FormName)
			{
				case GovernmentSlipTypes.T4:
					slip = new T4Slip(taxFormGenerator, parameters);
					break;
				case GovernmentSlipTypes.RL1:
					slip = new RL1Slip(taxFormGenerator, parameters);
					break;
				default:
					throw new PXException(Messages.TaxFormIsNotSupported, parameters.FormName);
			}

			List<TaxFormFile> result = new List<TaxFormFile>();

			foreach (string formFileType in parameters.FormFileTypes)
			{
				if (formFileType == FormFileType.PDF)
				{
					result.Add(new TaxFormFile(FormFileType.PDF, taxFormGenerator.GetTaxFormPdfFile(slip, parameters)));
				}
				else if (formFileType == FormFileType.XML)
				{
					if (parameters.FormName == GovernmentSlipTypes.T4 && slip is T4Slip t4Slip)
					{
						result.Add(new TaxFormFile(FormFileType.XML, GetEmployeeT4SlipXmlTag(t4Slip)));
					}
					else if (parameters.FormName == GovernmentSlipTypes.RL1 && slip is RL1Slip rl1Slip)
					{
						result.Add(new TaxFormFile(FormFileType.XML, GetEmployeeRL1SlipXmlTag(rl1Slip)));
					}
				}
				else
				{
					throw new PXException(Messages.ImpossibleToGenerateTaxForm, parameters.FormName, formFileType);
				}
			}

			return result;
		}

		public static PX.SM.FileInfo GetCombinedPdfFile(PRTaxFormBatch taxFormBatch, PREmployeeTaxFormData[] employeeTaxForms)
		{
			PdfDocument combinedPdfDocument = new PdfDocument();

			foreach (PREmployeeTaxFormData employeeTaxForm in employeeTaxForms)
			{
				if (employeeTaxForm.FormFileType != FormFileType.PDF)
				{
					continue;
				}

				PdfDocument currentPdfDocument;
				using (MemoryStream memoryStream = new MemoryStream())
				{
					byte[] documentData = Convert.FromBase64String(employeeTaxForm.FormData);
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
					return new PX.SM.FileInfo(string.Format("{0}-{1}.pdf", taxFormBatch.FormType, taxFormBatch.BatchID), null, data);
				}
			}

			throw new Exception(errorMessage);
		}

		public static PX.SM.FileInfo GetCombinedT4XmlFile(PRTaxFormBatch taxFormBatch, PREmployeeTaxFormData[] employeeTaxForms)
		{
			PRTaxFormGenerator taxFormGenerator = PXGraph.CreateInstance<PRTaxFormGenerator>();

			T619 t619 = new T619(taxFormGenerator, taxFormBatch);
			XmlDocument xmlDocument = new XmlDocument();

			XmlDeclaration xmlDeclaration = xmlDocument.CreateXmlDeclaration("1.0", "UTF-8", "");
			xmlDocument.AppendChild(xmlDeclaration);

			XmlElement submissionTag = xmlDocument.CreateElement("Submission");
			submissionTag.SetAttribute("xmlns:xsi", "http://www.w3.org/2001/XMLSchema-instance");
			XmlAttribute noNamespaceSchemaLocationAttribute = xmlDocument.CreateAttribute("xsi", "noNamespaceSchemaLocation", "http://www.w3.org/2001/XMLSchema-instance");
			noNamespaceSchemaLocationAttribute.Value = "T619_T4.xsd";
			submissionTag.SetAttributeNode(noNamespaceSchemaLocationAttribute);

			XmlElement t619Tag = xmlDocument.CreateElement("T619");

			XmlElement transmitterAccountNumberTag = xmlDocument.CreateElement("TransmitterAccountNumber");
			AppendNode(xmlDocument, transmitterAccountNumberTag, GetCRAAccountType(t619.PayrollAccountNumber), t619.PayrollAccountNumber);
			t619Tag.AppendChild(transmitterAccountNumberTag);

			AppendNode(xmlDocument, t619Tag, "sbmt_ref_id", t619.SubmissionRefID);
			AppendNode(xmlDocument, t619Tag, "summ_cnt", t619.SummaryRecordsNumber);
			AppendNode(xmlDocument, t619Tag, "lang_cd", t619.Language);

			XmlElement transmitterNameTag = xmlDocument.CreateElement("TransmitterName");
			AppendNode(xmlDocument, transmitterNameTag, "l1_nm", t619.TransmitterNameLine1);
			t619Tag.AppendChild(transmitterNameTag);

			AppendNode(xmlDocument, t619Tag, "TransmitterCountryCode", t619.TransmitterCountryCode);

			XmlElement contactNameTag = xmlDocument.CreateElement("CNTC");
			AppendNode(xmlDocument, contactNameTag, "cntc_nm", t619.ContactName);
			AppendNode(xmlDocument, contactNameTag, "cntc_area_cd", t619.ContactAreaCode);
			AppendNode(xmlDocument, contactNameTag, "cntc_phn_nbr", t619.ContactTelephoneNumber);
			AppendNode(xmlDocument, contactNameTag, "cntc_extn_nbr", t619.ContactExtensionNumber, false);
			AppendNode(xmlDocument, contactNameTag, "cntc_email_area", t619.ContactEmailAddress);
			AppendNode(xmlDocument, contactNameTag, "sec_cntc_email_area", t619.ContactEmailAddress2, false);
			t619Tag.AppendChild(contactNameTag);

			submissionTag.AppendChild(t619Tag);

			XmlElement returnTag = xmlDocument.CreateElement("Return");
			XmlElement t4Tag = xmlDocument.CreateElement("T4");

			Dictionary<string, decimal> t4SummaryAccumulatedTotals = new Dictionary<string, decimal>
			{
				{ "tot_empt_incamt", 0m },
				{ "tot_empe_cpp_amt", 0m },
				{ "tot_empe_cppe_amt", 0m },
				{ "tot_empe_eip_amt", 0m },
				{ "tot_rpp_cntrb_amt", 0m },
				{ "tot_itx_ddct_amt", 0m },
				{ "tot_padj_amt", 0m }
			};

			Dictionary<string, string> t4SummaryTotalsMapping = new Dictionary<string, string>
			{
				{ "cpp_cntrb_amt", "tot_empe_cpp_amt" },
				{ "cppe_cntrb_amt", "tot_empe_cppe_amt" },
			};

			List<int?> employeeIDs = new List<int?>();
			foreach (PREmployeeTaxFormData employeeTaxForm in employeeTaxForms)
			{
				if (employeeTaxForm.FormFileType != FormFileType.XML)
				{
					continue;
				}

				string t4SlipEmployeeData = employeeTaxForm.FormData;
				XmlNode t4SlipNode = xmlDocument.ReadNode(new XmlTextReader(new System.IO.StringReader(t4SlipEmployeeData)));
				t4Tag.AppendChild(t4SlipNode);

				foreach (XmlNode sectionNode in t4SlipNode.ChildNodes)
				{
					if (sectionNode.Name == T4AmountsTag)
					{
						foreach (XmlNode amountsNode in sectionNode.ChildNodes)
						{
							string accumulatedTag = "tot_" + amountsNode.Name;

							if (!string.IsNullOrWhiteSpace(accumulatedTag) && !t4SummaryAccumulatedTotals.ContainsKey(accumulatedTag))
							{
								t4SummaryTotalsMapping.TryGetValue(amountsNode.Name, out accumulatedTag);
							}

							if (!string.IsNullOrWhiteSpace(accumulatedTag) && t4SummaryAccumulatedTotals.ContainsKey(accumulatedTag) && Decimal.TryParse(amountsNode.InnerText, out decimal employeeAmount))
							{
								t4SummaryAccumulatedTotals[accumulatedTag] += employeeAmount;
							}							
						}
					}
				}
				employeeIDs.Add(employeeTaxForm.EmployeeID);
			}

			T4SummaryInfo t4Summary = new T4SummaryInfo(taxFormGenerator, taxFormBatch, employeeIDs);
			XmlElement t4SummaryTag = xmlDocument.CreateElement("T4Summary");
			AppendNode(xmlDocument, t4SummaryTag, "bn", t4Summary.PayrollAccountNumber);

			XmlElement employerNameTag = xmlDocument.CreateElement("EMPR_NM");
			AppendNode(xmlDocument, employerNameTag, "l1_nm", t4Summary.EmployerNameLine1?.Replace("&", "&amp;")); // if "&" is used in the name area enter as "&amp;"
			AppendNode(xmlDocument, employerNameTag, "l2_nm", t4Summary.EmployerNameLine2, false);
			AppendNode(xmlDocument, employerNameTag, "l3_nm", t4Summary.EmployerNameLine3, false);
			t4SummaryTag.AppendChild(employerNameTag);

			XmlElement employerAddressTag = xmlDocument.CreateElement("EMPR_ADDR");
			AppendNode(xmlDocument, employerAddressTag, "addr_l1_txt", t4Summary.EmployerAddressLine1, false);
			AppendNode(xmlDocument, employerAddressTag, "addr_l2_txt", t4Summary.EmployerAddressLine2, false);
			AppendNode(xmlDocument, employerAddressTag, "cty_nm", t4Summary.EmployerCity, false);
			AppendNode(xmlDocument, employerAddressTag, "prov_cd", t4Summary.EmployerProvince, false);
			AppendNode(xmlDocument, employerAddressTag, "cntry_cd", t4Summary.EmployerCountry, false);
			AppendNode(xmlDocument, employerAddressTag, "pstl_cd", t4Summary.EmployerPostalCode, false);
			t4SummaryTag.AppendChild(employerAddressTag);

			XmlElement summaryContactNameTag = xmlDocument.CreateElement("CNTC");
			AppendNode(xmlDocument, summaryContactNameTag, "cntc_nm", t4Summary.ContactName);
			AppendNode(xmlDocument, summaryContactNameTag, "cntc_area_cd", t4Summary.ContactAreaCode);
			AppendNode(xmlDocument, summaryContactNameTag, "cntc_phn_nbr", t4Summary.ContactTelephoneNumber);
			AppendNode(xmlDocument, summaryContactNameTag, "cntc_extn_nbr", t4Summary.ContactExtension, false);
			t4SummaryTag.AppendChild(summaryContactNameTag);

			AppendNode(xmlDocument, t4SummaryTag, "tx_yr", t4Summary.TaxationYear);
			AppendNode(xmlDocument, t4SummaryTag, "slp_cnt", t4Summary.T4SlipRecordsNumber.ToString());

			XmlElement proprietorTag = xmlDocument.CreateElement("PPRTR_SIN");
			AppendNode(xmlDocument, proprietorTag, "pprtr_1_sin", t4Summary.Proprietor1SIN);
			AppendNode(xmlDocument, proprietorTag, "pprtr_2_sin", t4Summary.Proprietor2SIN, false);
			t4SummaryTag.AppendChild(proprietorTag);

			AppendNode(xmlDocument, t4SummaryTag, "rpt_tcd", t4Summary.ReportTypeCode);
			AppendNode(xmlDocument, t4SummaryTag, "fileramendmentnote", t4Summary.FilerAmendmentNote, false);

			XmlElement t4AmountsTag = xmlDocument.CreateElement("T4_TAMT");
			foreach (KeyValuePair<string, decimal> tagValuePair in t4SummaryAccumulatedTotals)
			{
				AppendNode(xmlDocument, t4AmountsTag, tagValuePair.Key, FormatDecimal(tagValuePair.Value));
			}

			AppendNode(xmlDocument, t4AmountsTag, "tot_empr_cpp_amt", FormatDecimal(t4Summary.TotalEmployersCPPContributions));
			AppendNode(xmlDocument, t4AmountsTag, "tot_empr_cppe_amt", FormatDecimal(t4Summary.TotalEmployersCPPTier2Contributions));
			AppendNode(xmlDocument, t4AmountsTag, "tot_empr_eip_amt", FormatDecimal(t4Summary.TotalEmployersEIremiums));
			t4SummaryTag.AppendChild(t4AmountsTag);

			t4Tag.AppendChild(t4SummaryTag);

			returnTag.AppendChild(t4Tag);
			submissionTag.AppendChild(returnTag);

			xmlDocument.AppendChild(submissionTag);
			byte[] xmlData = Encoding.UTF8.GetBytes(xmlDocument.OuterXml);

			return new PX.SM.FileInfo(string.Format("{0}-{1}.xml", taxFormBatch.FormType, taxFormBatch.BatchID), null, xmlData);
		}

		public static PX.SM.FileInfo GetCombinedRL1XmlFile(PRTaxFormBatch taxFormBatch, PREmployeeTaxFormData[] employeeTaxForms)
		{
			PRTaxFormGenerator taxFormGenerator = PXGraph.CreateInstance<PRTaxFormGenerator>();
			XmlDocument xmlDocument = new XmlDocument();

			XmlDeclaration xmlDeclaration = xmlDocument.CreateXmlDeclaration("1.0", "UTF-8", "");
			xmlDocument.AppendChild(xmlDeclaration);

			XmlElement transmissionTag = xmlDocument.CreateElement("Transmission");
			transmissionTag.SetAttribute("VersionSchema", "2020.1");
			transmissionTag.SetAttribute("xmlns", "http://www.mrq.gouv.qc.ca/T5");

			Production production = new Production(taxFormGenerator, taxFormBatch);
			XmlElement productionTag = xmlDocument.CreateElement("P");
			AppendNode(xmlDocument, productionTag, "Annee", production.SubmissionYear);
			string transmissionType;
			if (production.ReportTypeCode == TaxFormBatchType.OriginalRL1)
			{
				transmissionType = "1";
			}
			else if (production.ReportTypeCode == TaxFormBatchType.AmendmentRL1)
			{
				transmissionType = "4";
			}
			else
			{
				transmissionType = "6";
			}
			AppendNode(xmlDocument, productionTag, "TypeEnvoi", transmissionType);

			RL1EmployerInfo employerInfo = new RL1EmployerInfo(taxFormGenerator, taxFormBatch);
			XmlElement transmitterTag = xmlDocument.CreateElement("Preparateur");
			AppendNode(xmlDocument, transmitterTag, "No", employerInfo.TransmitterNumber);
			AppendNode(xmlDocument, transmitterTag, "Type", production.TransmitterTypeIndicator, false);
			AppendNode(xmlDocument, transmitterTag, "Nom1", production.TransmitterNameLine1);
			AppendNode(xmlDocument, transmitterTag, "Nom2", production.TransmitterNameLine2, false);

			if (!string.IsNullOrWhiteSpace(production.TransmitterAddressLine1))
			{
				XmlElement transmitterAddressTag = xmlDocument.CreateElement("Adresse");
				AppendNode(xmlDocument, transmitterAddressTag, "Ligne1", production.TransmitterAddressLine1);
				AppendNode(xmlDocument, transmitterAddressTag, "Ligne2", production.TransmitterAddressLine2, false);
				AppendNode(xmlDocument, transmitterAddressTag, "Ville", production.TransmitterCity, false);
				AppendNode(xmlDocument, transmitterAddressTag, "Province", production.TransmitterProvinceCode, false);
				AppendNode(xmlDocument, transmitterAddressTag, "CodePostal", production.TransmitterPostalCode, false);
				transmitterTag.AppendChild(transmitterAddressTag);
			}

			productionTag.AppendChild(transmitterTag);

			if (!string.IsNullOrWhiteSpace(production.ContactName))
			{
				XmlElement informationTag = xmlDocument.CreateElement("Informatique");
				AppendNode(xmlDocument, informationTag, "Nom", production.ContactName, false);
				AppendNode(xmlDocument, informationTag, "IndRegional", production.ContactAreaCode, false);
				AppendNode(xmlDocument, informationTag, "Tel", production.ContactTelephoneNumber, false);
				productionTag.AppendChild(informationTag);
			}

			AppendNode(xmlDocument, productionTag, "NoCertification", "RQ-20-99-999");
			AppendNode(xmlDocument, productionTag, "NomLogiciel", "Acumatica");
			AppendNode(xmlDocument, productionTag, "VersionLogiciel", PXVersionInfo.AcumaticaBuildVersion);
			AppendNode(xmlDocument, productionTag, "IdPartenaireReleves", "XXXXXXXXXXXXXXXX");
			AppendNode(xmlDocument, productionTag, "IdProduitsReleves", "XXXXXXXXXXXXXXXX");

			transmissionTag.AppendChild(productionTag);

			XmlElement rl1Tag = xmlDocument.CreateElement("Groupe01");

			foreach (PREmployeeTaxFormData employeeTaxForm in employeeTaxForms)
			{
				if (employeeTaxForm.FormFileType != FormFileType.XML)
				{
					continue;
				}

				XmlNode oldEmployeeDataNode = null;
				XmlNode rl1SlipNode = xmlDocument.ReadNode(new XmlTextReader(new System.IO.StringReader(employeeTaxForm.FormData)));
				XmlElement batchTypeTag = xmlDocument.CreateElement(production.ReportTypeCode);

				if (production.ReportTypeCode == TaxFormBatchType.OriginalRL1)
				{
					rl1Tag.AppendChild(rl1SlipNode);
				}
				else
				{
					string oldBatchID = PRTaxFormBatchMaint
						.GetEmployeeBatches(taxFormGenerator, taxFormBatch.Year, taxFormBatch.OrgBAccountID, employeeTaxForm.EmployeeID, taxFormBatch.FormType, taxFormBatch.ProvinceOfEmployment)
						.FirstOrDefault()?.BatchID;
					if (oldBatchID != null)
					{
						PREmployeeTaxFormData oldTaxForm = SelectFrom<PREmployeeTaxFormData>
							.Where<PREmployeeTaxFormData.batchID.IsEqual<P.AsString>
								.And<PREmployeeTaxFormData.employeeID.IsEqual<P.AsInt>>
								.And<PREmployeeTaxFormData.formFileType.IsEqual<P.AsString>>>.View.Select(taxFormGenerator, oldBatchID, employeeTaxForm.EmployeeID, FormFileType.XML).FirstOrDefault();
						oldEmployeeDataNode = oldTaxForm != null ? xmlDocument.ReadNode(new XmlTextReader(new System.IO.StringReader(oldTaxForm.FormData))) : null;
					}
					if (oldEmployeeDataNode != null)
					{
						if (production.ReportTypeCode == TaxFormBatchType.AmendmentRL1)
						{
							string oldFileNumber = ((XmlNode)oldEmployeeDataNode.SelectNodes("NoReleve").FirstOrDefault_()).Value;
							AppendNode(xmlDocument, rl1SlipNode, "NoReleveDerniereTrans", oldFileNumber);
							batchTypeTag.InnerXml = rl1SlipNode.InnerXml;
						}
						else
						{
							XmlNode amountsNode = (XmlNode)oldEmployeeDataNode.SelectNodes(RL1AmountsTag).FirstOrDefault_();
							oldEmployeeDataNode.RemoveChild(amountsNode);
							batchTypeTag.InnerXml = oldEmployeeDataNode.InnerXml;
						}
					}
					rl1Tag.AppendChild(batchTypeTag);
				}
			}

			XmlElement totalsTag = xmlDocument.CreateElement("T");
			AppendNode(xmlDocument, totalsTag, "Annee", production.SubmissionYear);
			AppendNode(xmlDocument, totalsTag, "NbReleves", taxFormBatch.NumberOfEmployees.ToString());

			XmlElement employerTag = xmlDocument.CreateElement("Employeur");
			AppendNode(xmlDocument, employerTag, "NoId", employerInfo.EmployerID);
			AppendNode(xmlDocument, employerTag, "TypeDossier", employerInfo.FileType);
			AppendNode(xmlDocument, employerTag, "NoDossier", employerInfo.FileNumber);
			AppendNode(xmlDocument, employerTag, "NEQ", employerInfo.NEQ);
			AppendNode(xmlDocument, employerTag, "Nom1", employerInfo.EmployerNameLine1);

			XmlElement addressTag = xmlDocument.CreateElement("Adresse");
			AppendNode(xmlDocument, addressTag, "Ligne1", employerInfo.EmployerAddressLine1);
			AppendNode(xmlDocument, addressTag, "Ligne2", employerInfo.EmployerAddressLine2, false);
			AppendNode(xmlDocument, addressTag, "Ville", employerInfo.EmployerCity);
			AppendNode(xmlDocument, addressTag, "Province", employerInfo.EmployerProvince);
			AppendNode(xmlDocument, addressTag, "CodePostal", employerInfo.EmployerPostalCode);

			employerTag.AppendChild(addressTag);
			totalsTag.AppendChild(employerTag);
			rl1Tag.AppendChild(totalsTag);
			transmissionTag.AppendChild(rl1Tag);
			xmlDocument.AppendChild(transmissionTag);

			byte[] xmlData = Encoding.UTF8.GetBytes(xmlDocument.OuterXml);
			return new PX.SM.FileInfo(string.Format("{0}-{1}.xml", taxFormBatch.FormType, taxFormBatch.BatchID), null, xmlData);
		}

		/// <summary>
		/// Retrieves BranchIDs related to the Business Account.
		/// </summary>
		/// <returns>Depending on the settings the method will return one BranchID or all BranchIDs in the Organization</returns>
		public static int[] GetBranchIDsByBusinessAccount(int? bAccountID)
		{
			List<PXAccess.MasterCollection.Branch> organizationBranches = PXAccess.GetOrganizationByBAccountID(bAccountID)?.ChildBranches;
			if (organizationBranches != null)
			{
				return organizationBranches.Select(item => item.BranchID).ToArray();
			}

			PXAccess.MasterCollection.Branch branch = PXAccess.GetBranchByBAccountID(bAccountID);

			return branch != null ? new[] { branch.BranchID } : new int[0];
		}

		public static IEnumerable<PropertyInfo> GetT4Properties()
		{
			return typeof(T4Slip).GetProperties().Where(p => Attribute.IsDefined(p, typeof(T4XmlNodeAttribute)));
		}

		private string GetTaxFormPdfFile(Slip slip, TaxFormRequestParameters parameters)
		{
			SlipInfo slipInfo = GetSlipInfo(parameters.FormName, parameters.Year);
			Dictionary<string, string> slipFieldValues = slip.GetPdfFieldValuePairs();
			Dictionary<string, Dictionary<int, string>> additionalSlipFieldValues = slip.GetAdditionalPdfFieldValuePairs();

			PdfDocument pdfDocument;
			using (MemoryStream memoryStream = new MemoryStream())
			{
				memoryStream.Write(slipInfo.SlipData, 0, slipInfo.SlipData.Length);
				pdfDocument = PdfReader.Open(memoryStream, PdfDocumentOpenMode.Modify);
			}

			bool fillableFieldsExist = false;

			foreach (SlipField slipField in slipInfo.SlipFields)
			{
				if (!slipFieldValues.TryGetValue(slipField.FieldName, out string valueToAdd))
				{
					continue;
				}

				if (slipField.Fillable)
				{
					fillableFieldsExist = true;
				}

				using (XGraphics slipPage = XGraphics.FromPdfPage(pdfDocument.Pages[slipField.Page]))
				{
					FillSlipPageField(pdfDocument, slipPage, slipField, valueToAdd);
				}
			}

			if (slip.PagesToInsert > 0)
			{
				using (MemoryStream memoryStream = new MemoryStream())
				{
					pdfDocument.Save(memoryStream);
					pdfDocument = PdfReader.Open(memoryStream, PdfDocumentOpenMode.Import);
					for (int i = 0; i < slip.PagesToInsert; i++)
					{
						pdfDocument.InsertPage(i + 1, (PdfPage)pdfDocument.Pages[0].Clone());
					}
					pdfDocument.Save(memoryStream);
					pdfDocument = PdfReader.Open(memoryStream, PdfDocumentOpenMode.Modify);
				}
			}

			foreach (SlipField slipField in slipInfo.SlipFields)
			{
				if (!additionalSlipFieldValues.TryGetValue(slipField.FieldName, out Dictionary<int, string> pageIndexesAndValues))
				{
					continue;
				}

				foreach (KeyValuePair<int, string> pageIndexAndValueToAdd in pageIndexesAndValues)
				{					
					if (slipField.Fillable)
					{
						fillableFieldsExist = true;
					}

					using (XGraphics slipPage = XGraphics.FromPdfPage(pdfDocument.Pages[slipField.Page + pageIndexAndValueToAdd.Key]))
					{
						FillSlipPageField(pdfDocument, slipPage, slipField, pageIndexAndValueToAdd.Value);
					}
				}
			}

			if (parameters.IncludeUnreleasedPaychecks)
			{
				AddWatermark(pdfDocument);
			}

			if (fillableFieldsExist)
			{
				pdfDocument.Flatten();
			}

			string errorMessage = null;
			if (pdfDocument.CanSave(ref errorMessage))
			{
				using (MemoryStream memoryStream = new MemoryStream())
				{
					pdfDocument.Save(memoryStream, false);
					byte[] data = memoryStream.ToArray();
					return Convert.ToBase64String(data);
				}
			}

			throw new Exception(errorMessage);
		}

		private SlipInfo GetSlipInfo(string governmentSlipName, int year)
		{
			PRGovernmentSlip governmentSlip = GovernmentSlips.SelectSingle(governmentSlipName, year);
			PRGovernmentSlipField[] slipFields = GovernmentSlipFields.Select<PRGovernmentSlipField>(governmentSlipName, year);

			PRWebServiceRestClient restClient = new PRWebServiceRestClient();
			DateTime actualTimestamp = restClient.GetSlipTimestamp(governmentSlipName, year);

			SlipInfo slipInfo;
			if (governmentSlip == null || governmentSlip.Timestamp != actualTimestamp)
			{
				slipInfo = restClient.GetSlipInfo(governmentSlipName, year);

				if (governmentSlip != null)
				{
					foreach (PRGovernmentSlipField slipField in slipFields)
					{
						GovernmentSlipFields.Delete(slipField);
					}

					GovernmentSlips.Delete(governmentSlip);
				}

				PRGovernmentSlip newGovernmentSlip = slipInfo.GetPRGovernmentSlip(year);
				GovernmentSlips.Insert(newGovernmentSlip);

				foreach (SlipField slipField in slipInfo.SlipFields)
				{
					PRGovernmentSlipField governmentSlipField = slipField.GetPRGovernmentSlipField(slipInfo.SlipName, year);
					GovernmentSlipFields.Insert(governmentSlipField);
				}
				Actions.PressSave();
			}
			else
			{
				slipInfo = GovernmentSlipExtensions.GetSlipInfo(governmentSlip, slipFields);
			}

			return slipInfo;
		}

		private static void FillSlipPageField(PdfDocument pdfDocument, XGraphics slipPage, SlipField slipField, string valueToAdd)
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
					valueToAdd = bool.TryParse(valueToAdd, out bool boolValue) && boolValue ? CheckMark : null;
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

		private static void AddWatermark(PdfDocument pdfDocument)
		{
			string watermarkMessage = Messages.IncludesUnreleasedPaychecks;
			XFont watermarkFont = new XFont("Arial", 45, XFontStyle.Bold);
			XStringFormat format = new XStringFormat();
			format.Alignment = XStringAlignment.Near;
			format.LineAlignment = XLineAlignment.Near;
			XBrush brush = new XSolidBrush(XColor.FromArgb(128, 255, 0, 0));

			foreach (PdfPage page in pdfDocument.Pages)
			{
				using (XGraphics graphics = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
				{
					XSize size = graphics.MeasureString(watermarkMessage, watermarkFont);
					graphics.TranslateTransform(page.Width / 2, page.Height / 2);
					graphics.RotateTransform(Math.Atan(page.Height / page.Width) * 180 / Math.PI);
					graphics.TranslateTransform(-page.Width / 2, -page.Height / 2);
					graphics.DrawString(watermarkMessage, watermarkFont, brush,
						new XPoint((page.Width - size.Width) / 2, (page.Height - size.Height) / 2), format);
				}
			}
		}

		private static string GetEmployeeT4SlipXmlTag(T4Slip t4Slip)
		{
			XmlDocument xmlDocument = new XmlDocument();
			XmlElement t4SlipTag = xmlDocument.CreateElement("T4Slip");

			XmlElement employeeNameTag = xmlDocument.CreateElement("EMPE_NM");
			AppendNode(xmlDocument, employeeNameTag, "snm", t4Slip.EmployeeLastName);
			AppendNode(xmlDocument, employeeNameTag, "gvn_nm", t4Slip.EmployeeFirstName, false);
			AppendNode(xmlDocument, employeeNameTag, "init", t4Slip.EmployeeInitial, false);
			t4SlipTag.AppendChild(employeeNameTag);

			XmlElement employeeAddressTag = xmlDocument.CreateElement("EMPE_ADDR");
			AppendNode(xmlDocument, employeeAddressTag, "addr_l1_txt", t4Slip.EmployeeAddressLine1, false);
			AppendNode(xmlDocument, employeeAddressTag, "addr_l2_txt", t4Slip.EmployeeAddressLine2, false);
			AppendNode(xmlDocument, employeeAddressTag, "cty_nm", t4Slip.EmployeeCity);
			AppendNode(xmlDocument, employeeAddressTag, "prov_cd", t4Slip.EmployeeProvince);
			AppendNode(xmlDocument, employeeAddressTag, "cntry_cd", t4Slip.EmployeeCountry);
			AppendNode(xmlDocument, employeeAddressTag, "pstl_cd", t4Slip.EmployeePostalCode);
			t4SlipTag.AppendChild(employeeAddressTag);

			AppendNode(xmlDocument, t4SlipTag, "sin", t4Slip.SocialInsuranceNumber);
			AppendNode(xmlDocument, t4SlipTag, "empe_nbr", t4Slip.EmployeeNumber, false);
			AppendNode(xmlDocument, t4SlipTag, "bn", t4Slip.EmployersAccountNumberBox54);
			AppendNode(xmlDocument, t4SlipTag, "rpp_dpsp_rgst_nbr", t4Slip.RPPDPSPRegistrationNumberBox50, false);
			AppendNode(xmlDocument, t4SlipTag, "cpp_qpp_xmpt_cd", t4Slip.ExemptCPPQPPBox28 ? "1" : "0");
			AppendNode(xmlDocument, t4SlipTag, "ei_xmpt_cd", t4Slip.ExemptEIBox28 ? "1" : "0");
			AppendNode(xmlDocument, t4SlipTag, "prov_pip_xmpt_cd", t4Slip.ExemptPPIPBox28 ? "1" : "0");
			AppendNode(xmlDocument, t4SlipTag, "empt_cd", t4Slip.EmploymentCodeBox29, false);
			AppendNode(xmlDocument, t4SlipTag, "rpt_tcd", t4Slip.ReportTypeCode);
			AppendNode(xmlDocument, t4SlipTag, "empt_prov_cd", t4Slip.ProvinceOfEmploymentBox10);
			AppendNode(xmlDocument, t4SlipTag, "empr_dntl_ben_rpt_cd", t4Slip.EmployerOfferedDentalBenefitsBox45);

			XmlElement t4AmountsTag = xmlDocument.CreateElement(T4AmountsTag);
			foreach (PropertyInfo t4Property in GetT4Properties())
			{
				T4XmlNodeAttribute attr = (T4XmlNodeAttribute)t4Property.GetCustomAttribute(typeof(T4XmlNodeAttribute));
				AppendNode(xmlDocument, t4AmountsTag, attr.NodeName, FormatDecimal((Decimal?)typeof(T4Slip).GetProperty(t4Property.Name).GetValue(t4Slip, null)), attr.Required);
			}
			t4SlipTag.AppendChild(t4AmountsTag);

			XmlElement otherInfoTag = xmlDocument.CreateElement("OTH_INFO");
			foreach (KeyValuePair<string, decimal> tagValuePair in t4Slip.GetOtherInfoSectionXmlNodes())
			{
				AppendNode(xmlDocument, otherInfoTag, tagValuePair.Key, FormatDecimal(tagValuePair.Value));
			}
			t4SlipTag.AppendChild(otherInfoTag);

			return t4SlipTag.OuterXml;
		}

		private static string GetEmployeeRL1SlipXmlTag(RL1Slip rl1Slip)
		{
			XmlDocument xmlDocument = new XmlDocument();

			XmlElement rl1SlipTag = xmlDocument.CreateElement("R");
			AppendNode(xmlDocument, rl1SlipTag, "Annee", rl1Slip.Year.ToString());
			AppendNode(xmlDocument, rl1SlipTag, "NoReleve", rl1Slip.ReferenceNumber);

			XmlElement identificationTag = xmlDocument.CreateElement("Identification");

			XmlElement employeeTag = xmlDocument.CreateElement("Employe");
			AppendNode(xmlDocument, employeeTag, "NAS", rl1Slip.SocialInsuranceNumber);
			AppendNode(xmlDocument, employeeTag, "NomFamille", rl1Slip.EmployeeLastName);
			AppendNode(xmlDocument, employeeTag, "Prenom", rl1Slip.EmployeeFirstName);

			identificationTag.AppendChild(employeeTag);
			rl1SlipTag.AppendChild(identificationTag);

			if (!string.IsNullOrWhiteSpace(rl1Slip.EmployeeApartementHouseStreet))
			{
				XmlElement addressTag = xmlDocument.CreateElement("Adresse");
				AppendNode(xmlDocument, addressTag, "Ligne1", rl1Slip.EmployeeApartementHouseStreet);
				AppendNode(xmlDocument, addressTag, "Ville", rl1Slip.EmployeeCity, false);
				AppendNode(xmlDocument, addressTag, "Province", rl1Slip.EmployeeProvince, false);
				AppendNode(xmlDocument, addressTag, "CodePostal", rl1Slip.EmployeePostalCode, false);
				rl1SlipTag.AppendChild(addressTag);
			}

			XmlElement amountsTag = xmlDocument.CreateElement(RL1AmountsTag);
			AppendNode(xmlDocument, amountsTag, "A_RevenuEmploi", FormatDecimal(rl1Slip.EmploymentIncomeBoxA), false);
			if (rl1Slip.Year <= 2023) // In the XML document before the 2023 year, the <B_CotisationRRQ> tag should be used.
			{
				AppendNode(xmlDocument, amountsTag, "B_CotisationRRQ", FormatDecimal(rl1Slip.QPPContributionsBoxB), false);
			}
			else
			{
				AppendNode(xmlDocument, amountsTag, "BA_CotisationRRQ", FormatDecimal(rl1Slip.QPPContributionsBoxBA), false);
				AppendNode(xmlDocument, amountsTag, "BB_CotisationRRQSuppl", FormatDecimal(rl1Slip.QPPContributionsBoxBB), false);
			}

			AppendNode(xmlDocument, amountsTag, "C_CotisationAssEmploi", FormatDecimal(rl1Slip.EIPremiumsBoxC), false);
			AppendNode(xmlDocument, amountsTag, "D_CotisationRPA", FormatDecimal(rl1Slip.RPPContributionsBoxD), false);
			AppendNode(xmlDocument, amountsTag, "E_ImpotQue", FormatDecimal(rl1Slip.QuebecIncomeTaxBoxE), false);
			AppendNode(xmlDocument, amountsTag, "F_CotisationSyndicale", FormatDecimal(rl1Slip.UnionDuesBoxF), false);
			AppendNode(xmlDocument, amountsTag, "G_SalaireAdmisRRQ", FormatDecimal(rl1Slip.PensionableSalaryQPPBoxG), false);
			AppendNode(xmlDocument, amountsTag, "H_CotisationRQAP", FormatDecimal(rl1Slip.QPIPPremiumBoxH), false);
			AppendNode(xmlDocument, amountsTag, "I_SalaireAdmisRQAP", FormatDecimal(rl1Slip.EligibleSalaryQPIPBoxI), false);
			AppendNode(xmlDocument, amountsTag, "J_RegimeAssMaladie", FormatDecimal(rl1Slip.PrivateHealthServicesPlanBoxJ), false);
			AppendNode(xmlDocument, amountsTag, "K_Voyage", FormatDecimal(rl1Slip.RemoteAreaTripsBoxK), false);
			AppendNode(xmlDocument, amountsTag, "L_AutreAvantage", FormatDecimal(rl1Slip.OtherBenefitsBoxL), false);
			AppendNode(xmlDocument, amountsTag, "M_Commission", FormatDecimal(rl1Slip.CommissionsBoxM), false);
			AppendNode(xmlDocument, amountsTag, "N_DonBienfaisance", FormatDecimal(rl1Slip.CharitableDonationsBoxN), false);
			if (rl1Slip.OtherIncomeBoxO != null)
			{
				XmlElement otherIncomeTag = xmlDocument.CreateElement("O_AutreRevenu");
				AppendNode(xmlDocument, otherIncomeTag, "MontantCaseO", FormatDecimal(rl1Slip.OtherIncomeBoxO));
				AppendNode(xmlDocument, otherIncomeTag, "SourceCaseO", rl1Slip.CodeCaseO);
				amountsTag.AppendChild(otherIncomeTag);
			}
			AppendNode(xmlDocument, amountsTag, "P_RegimeAssInterEntr", FormatDecimal(rl1Slip.ContrToMultiEmployerInsPlanBoxP), false);
			AppendNode(xmlDocument, amountsTag, "Q_SalaireDiffere", FormatDecimal(rl1Slip.DeferredSalaryBoxQ), false);
			if (rl1Slip.Year <= 2023) // In the XML document before the 2023 year, the <R_RevenuIndien> tag should be used.
			{
				AppendNode(xmlDocument, amountsTag, "R_RevenuIndien", FormatDecimal(rl1Slip.IncomeSituatedOnAReserveBoxR), false);
			}
			else
			{
				AppendNode(xmlDocument, amountsTag, "R_RevenuReserveOuLocal", FormatDecimal(rl1Slip.IncomeSituatedOnAReserveBoxR), false);
			}
			AppendNode(xmlDocument, amountsTag, "S_PourboireRecu", FormatDecimal(rl1Slip.TipsBoxS), false);
			AppendNode(xmlDocument, amountsTag, "T_PourboireAttribue", FormatDecimal(rl1Slip.TipsAllocatedByTheEmployerBoxT), false);
			AppendNode(xmlDocument, amountsTag, "U_RetraiteProgressive", FormatDecimal(rl1Slip.PhasedRetirementBoxU), false);
			AppendNode(xmlDocument, amountsTag, "V_NourritureLogement", FormatDecimal(rl1Slip.MealsAndLodgingBoxV), false);
			AppendNode(xmlDocument, amountsTag, "W_Vehicule", FormatDecimal(rl1Slip.MotorVehicleBoxW), false);
			rl1SlipTag.AppendChild(amountsTag);
			foreach (KeyValuePair<string, decimal> tagValuePair in rl1Slip.GetOtherInfoSectionXmlNodes())
			{
				XmlElement otherInfoTag = xmlDocument.CreateElement("CaseRensCompl");
				AppendNode(xmlDocument, otherInfoTag, "CodeRensCompl", tagValuePair.Key);
				AppendNode(xmlDocument, otherInfoTag, "DonneeRensCompl", FormatDecimal(tagValuePair.Value));
				rl1SlipTag.AppendChild(otherInfoTag);
			}

			return rl1SlipTag.OuterXml;
		}

		protected string GetSettingValue(PXGraph graph, PRCompanyTaxAttribute companyAttribute, int? employeeID)
		{
			int? entityID = TaxSettingHelper.GetEntityID(Caches[typeof(Organization)], Caches[typeof(BAccount)], companyAttribute.SettingLevel, employeeID);

			if (entityID != null)
			{
				var companyTaxAttribute = PREntityCompanyTaxAttribute.PK.Find(graph, entityID, companyAttribute.SettingName);

				if (companyTaxAttribute != null)
				{
					return companyTaxAttribute.Value;
				}
				else
				{
					return companyAttribute.Value;
				}
			}

			return null;
		}

		#region Helper Methods

		private static void AppendNode(XmlDocument xmlDocument, XmlNode parentNode, string nodeName, string nodeValue, bool required = true)
		{
			if (!required && string.IsNullOrWhiteSpace(nodeValue) || string.IsNullOrWhiteSpace(nodeName))
			{
				return;
			}

			XmlNode xmlNode = xmlDocument.CreateElement(nodeName);
			xmlNode.InnerText = nodeValue;
			parentNode.AppendChild(xmlNode);
		}

		private static string FormatDecimal(decimal? value)
		{
			if (value == null)
			{
				return string.Empty;
			}

			return value.Value.ToString("0.00");
		}

		private static string GetAddressLine1AndLine2(Address address)
		{
			StringBuilder result = new StringBuilder();

			if (!string.IsNullOrWhiteSpace(address.AddressLine1))
			{
				result.Append(address.AddressLine1);
			}
			if (!string.IsNullOrWhiteSpace(address.AddressLine1) && !string.IsNullOrWhiteSpace(address.AddressLine2))
			{
				result.Append(", ");
			}
			if (!string.IsNullOrWhiteSpace(address.AddressLine2))
			{
				result.Append(address.AddressLine2);
			}

			return result.ToString();
		}

		private static string GetEmployerNameAndAddress(string employerName, Address employerAddress, string employmentCountry)
		{
			StringBuilder result = new StringBuilder();
			AppendLineIfNotEmpty(result, employerName);
			if (!string.Equals(employerName, employerAddress.AddressLine1, StringComparison.OrdinalIgnoreCase))
			{
				AppendLineIfNotEmpty(result, employerAddress.AddressLine1);
			}
			AppendLineIfNotEmpty(result, employerAddress.AddressLine2);
			AppendLineIfNotEmpty(result, employerAddress.AddressLine3);
			AppendLineIfNotEmpty(result, employerAddress.City);
			AppendLineIfNotEmpty(result, string.Format("{0} {1}", employerAddress.State, employerAddress.PostalCode).Trim());
			AppendLineIfNotEmpty(result, employmentCountry ?? employerAddress.CountryID);

			return result.ToString();
		}

		private static void AppendLineIfNotEmpty(StringBuilder stringBuilder, string text)
		{
			if (!string.IsNullOrEmpty(text))
			{
				stringBuilder.AppendLine(text);
			}
		}

		private static string GetEmployeeAddress(Address residenceAddress)
		{
			StringBuilder employeeAddress = new StringBuilder();

			employeeAddress.AppendLine(GetAddressLine1AndLine2(residenceAddress));
			employeeAddress.AppendLine(residenceAddress.AddressLine3);

			employeeAddress.AppendLine();
			employeeAddress.Append(residenceAddress.City);
			employeeAddress.Append(", ");
			employeeAddress.Append(residenceAddress.State);
			employeeAddress.Append(", ");
			employeeAddress.Append(residenceAddress.CountryID);
			employeeAddress.Append(", ");
			employeeAddress.Append(residenceAddress.PostalCode);

			return employeeAddress.ToString();
		}

		private static string GetProvinceCode(string province, string countryID)
		{
			if (countryID == LocationConstants.CanadaCountryCode || countryID == LocationConstants.USCountryCode)
			{
				return province;
			}

			return "ZZ";
		}

		private static string GetCountryCode(string countryID)
		{
			if (countryID == LocationConstants.CanadaCountryCode)
			{
				return "CAN";
			}
			else if (countryID == LocationConstants.USCountryCode)
			{
				return "USA";
			}

			return countryID;
		}

		public virtual decimal GetFirstTierTax(PensionPlanTierDetails pensionPlanTierDetails, decimal totalPensionPlanContribution)
		{
			if (pensionPlanTierDetails == null)
			{
				return totalPensionPlanContribution;
			}

			return Math.Min(totalPensionPlanContribution, pensionPlanTierDetails.FirstTierMaxTax);
		}

		public virtual decimal GetSecondTierTax(PensionPlanTierDetails pensionPlanTierDetails, decimal totalPensionPlanContribution)
		{
			if (pensionPlanTierDetails == null)
			{
				return 0m;
			}

			return Math.Max(totalPensionPlanContribution - pensionPlanTierDetails.FirstTierMaxTax, 0m);
		}

		public virtual decimal GetPensionableEarnings(PensionPlanTierDetails pensionPlanTierDetails, decimal totalPlanPensionableEarnings)
		{
			if (pensionPlanTierDetails == null)
			{
				return totalPlanPensionableEarnings;
			}

			return Math.Min(totalPlanPensionableEarnings, pensionPlanTierDetails.SecondEarningsCeiling);
		}

		public virtual PensionTiersContainer GetPensionTiers(List<PXResult<PRPaymentTax, PRTaxCode>> pensionTaxes, PensionPlanTierDetails canadaPensionPlan, PensionPlanTierDetails quebecPensionPlan)
		{
			PensionTiers cppTiers = new PensionTiers(canadaPensionPlan);
			PensionTiers qppTiers = new PensionTiers(quebecPensionPlan);

			foreach (PXResult<PRPaymentTax, PRTaxCode> record in pensionTaxes)
			{
				PRTaxCode taxCode = record;
				PRPaymentTax pensionTax = record;

				decimal taxAmount = pensionTax.TaxAmount.GetValueOrDefault();
				decimal wageBaseGrossAmount = pensionTax.WageBaseGrossAmt.GetValueOrDefault();

				decimal pensionableWages = cppTiers.Wages + qppTiers.Wages;

				if (taxCode.TaxUniqueCode == CanCPPTaxUniqueCode)
				{
					cppTiers.UpdateTax(pensionableWages, taxAmount, wageBaseGrossAmount);
				}
				else if (taxCode.TaxUniqueCode == CanQPPTaxUniqueCode)
				{
					qppTiers.UpdateTax(pensionableWages, taxAmount, wageBaseGrossAmount);
				}
			}

			return new PensionTiersContainer(cppTiers, qppTiers);
		}

		public static string GetCRAAccountType(string CRAAccountNumber)
		{
			if (string.IsNullOrWhiteSpace(CRAAccountNumber))
			{
				return string.Empty;
			}

			switch (CRAAccountNumber)
			{
				case var _ when new Regex(@"^([0-9]){9}$").IsMatch(CRAAccountNumber):
					return "bn9";
				case var _ when new Regex(@"^([0-9]){9}([A-Z]){2}([0-9]){4}$").IsMatch(CRAAccountNumber):
					return "bn15";
				case var _ when new Regex(@"^([A-Z]){1}([0-9]){8}$").IsMatch(CRAAccountNumber):
					return "trust";
				case var _ when new Regex(@"^([A-Z]){3}([0-9]){6}$").IsMatch(CRAAccountNumber):
					return "nr4";
				default:
					return "bn15";
			}
		}

		public static string GetFormattedNationalPhoneNumber(string phoneNumber)
		{
			if (string.IsNullOrWhiteSpace(phoneNumber))
			{
				return string.Empty;
			}

			string sanitizedPhoneNumber = string.Concat(phoneNumber.Where(Char.IsDigit));
			return sanitizedPhoneNumber.TrimStart(PhoneNumberConstants.NorthAmericanCountryCode);
		}
		#endregion Helper Methods

		#region Helper Classes

		// Class for the T619 section of the T4 XML document
		private class T619
		{
			public string SubmissionRefID { get; private set; }
			public string ReportTypeCode { get; private set; }
			public string TransmitterNumber { get; private set; }
			public string TransmitterTypeIndicator { get; private set; }
			public string SummaryRecordsNumber { get; private set; }
			public string Language { get; private set; }
			public string TransmitterNameLine1 { get; private set; }
			public string TransmitterNameLine2 { get; private set; }

			public string TransmitterAddressLine1 { get; private set; }
			public string TransmitterAddressLine2 { get; private set; }
			public string TransmitterCity { get; private set; }
			public string TransmitterProvinceCode { get; private set; }
			public string TransmitterCountryCode { get; private set; }
			public string TransmitterPostalCode { get; private set; }

			public string ContactName  { get; private set; }
			public string ContactAreaCode { get; private set; }
			public string ContactTelephoneNumber { get; private set; }
			public string ContactExtensionNumber { get; private set; }
			public string ContactEmailAddress { get; private set; }
			public string ContactEmailAddress2 { get; private set; }
			public string PayrollAccountNumber { get; private set; }

			public T619(PXGraph graph, PRTaxFormBatch taxFormBatch)
			{
				SubmissionRefID = taxFormBatch.BatchID;
				ReportTypeCode = taxFormBatch.DocType == TaxFormBatchType.Original ? TaxFormBatchType.Original : TaxFormBatchType.Amendment;
				TransmitterNumber = "MM555555";
				TransmitterTypeIndicator = "3";
				SummaryRecordsNumber = "1";
				Language = "E";

				BAccount businessAccount = SelectFrom<BAccountR>.Where<BAccountR.bAccountID.IsEqual<P.AsInt>>.View.Select(graph, taxFormBatch.OrgBAccountID);
				Address businessAddress = SelectFrom<Address>.Where<Address.addressID.IsEqual<P.AsInt>>.View.Select(graph, businessAccount.DefAddressID);
				PRTaxReportingAccount taxReportingAccount = PRTaxReportingAccount.PK.Find(graph, businessAccount.BAccountID);
				int? contactID = taxReportingAccount?.T4ContactID ?? businessAccount.DefContactID;
				Contact businessContact = SelectFrom<Contact>.Where<Contact.contactID.IsEqual<P.AsInt>>.View.Select(graph, contactID);

				PayrollAccountNumber = taxReportingAccount?.CRAPayrollAccountNumber;

				int accountNameMaxLength = 30;
				string accountName = businessAccount.AcctName.Trim();
				TransmitterNameLine1 = accountName;
				TransmitterNameLine2 = string.Empty;

				if (TransmitterNameLine1.Length > accountNameMaxLength)
				{
					TransmitterNameLine1 = accountName.Substring(0, accountNameMaxLength);
					TransmitterNameLine2 = accountName.Substring(accountNameMaxLength);
					if (TransmitterNameLine2.Length > accountNameMaxLength)
					{
						TransmitterNameLine2 = TransmitterNameLine2.Substring(0, accountNameMaxLength);
					}
				}

				TransmitterAddressLine1 = businessAddress.AddressLine1;
				TransmitterAddressLine2 = businessAddress.AddressLine2;
				TransmitterCity = businessAddress.City;
				TransmitterProvinceCode = GetProvinceCode(businessAddress.State, businessAddress.CountryID);
				TransmitterCountryCode = GetCountryCode(businessAddress.CountryID);
				TransmitterPostalCode = businessAddress.PostalCode;

				ContactName = businessContact.DisplayName;
				string phoneNumber = GetFormattedNationalPhoneNumber(businessContact.Phone1);
				if (phoneNumber.Length >= 3)
				{
					ContactAreaCode = phoneNumber.Substring(0, 3);
				}
				if (phoneNumber.Length >= 10)
				{
					ContactTelephoneNumber = string.Concat(phoneNumber.Substring(3, 3), "-", phoneNumber.Substring(6, 4));
				}
				ContactEmailAddress = businessContact.EMail;
			}
		}

		private class Production
		{
			public string SubmissionYear { get; private set; }
			public string ReportTypeCode { get; private set; }
			public string TransmitterNumber { get; private set; }
			public string TransmitterTypeIndicator { get; private set; }
			public string TransmitterNameLine1 { get; private set; }
			public string TransmitterNameLine2 { get; private set; }

			public string TransmitterAddressLine1 { get; private set; }
			public string TransmitterAddressLine2 { get; private set; }
			public string TransmitterCity { get; private set; }
			public string TransmitterProvinceCode { get; private set; }
			public string TransmitterPostalCode { get; private set; }

			public string ContactName { get; private set; }
			public string ContactAreaCode { get; private set; }
			public string ContactTelephoneNumber { get; private set; }

			public Production(PXGraph graph, PRTaxFormBatch taxFormBatch)
			{
				SubmissionYear = taxFormBatch.Year;
				ReportTypeCode = TaxFormBatchType.GetRL1TypeCode(taxFormBatch.DocType);
				TransmitterNumber = "NPXXXXXX";
				TransmitterTypeIndicator = "3";

				BAccount businessAccount = SelectFrom<BAccountR>.Where<BAccountR.bAccountID.IsEqual<P.AsInt>>.View.Select(graph, taxFormBatch.OrgBAccountID);
				Address businessAddress = SelectFrom<Address>.Where<Address.addressID.IsEqual<P.AsInt>>.View.Select(graph, businessAccount.DefAddressID);
				Contact businessContact = SelectFrom<Contact>.Where<Contact.contactID.IsEqual<P.AsInt>>.View.Select(graph, businessAccount.DefContactID);

				int accountNameMaxLength = 30;
				string accountName = businessAccount.AcctCD.Trim();
				TransmitterNameLine1 = accountName;
				TransmitterNameLine2 = string.Empty;

				if (TransmitterNameLine1.Length > accountNameMaxLength)
				{
					TransmitterNameLine1 = accountName.Substring(0, accountNameMaxLength);
					TransmitterNameLine2 = accountName.Substring(accountNameMaxLength);
					if (TransmitterNameLine2.Length > accountNameMaxLength)
					{
						TransmitterNameLine2 = TransmitterNameLine2.Substring(0, accountNameMaxLength);
					}
				}
				TransmitterAddressLine1 = businessAddress.AddressLine1;
				TransmitterAddressLine2 = businessAddress.AddressLine2;
				TransmitterCity = businessAddress.City;
				TransmitterProvinceCode = GetProvinceCode(businessAddress.State, businessAddress.CountryID);
				TransmitterPostalCode = businessAddress.PostalCode;

				ContactName = businessContact.FullName;
				if (businessContact.Phone1?.Length >= 3)
				{
					ContactAreaCode = businessContact.Phone1.Substring(0, 3);
				}
				ContactTelephoneNumber = businessContact.Phone1;
			}
		}

		private abstract class Slip
		{
			public abstract int AdditionalFieldsPerPage { get; }
			public abstract string OtherInformationBoxName { get; }
			public abstract string OtherInformationAmountName { get; }
			public int PagesToInsert { get; private set; }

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
						valueToDisplay = FormatDecimal((decimal)value);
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

			public virtual Dictionary<string, Dictionary<int, string>> GetAdditionalPdfFieldValuePairs()
			{
				Dictionary<string, Dictionary<int, string>> result = new Dictionary<string, Dictionary<int, string>>();

				int otherFieldIndex = 0;
				int pageIndex = -1;
				foreach (KeyValuePair<string, decimal> boxWithAmount in GetOtherInfoSectionPdfFields())
				{
					otherFieldIndex++;

					if (otherFieldIndex == 1)
					{
						pageIndex++;
					}

					string otherInformationBox = OtherInformationBoxName + otherFieldIndex;
					string otherInformationAmount = OtherInformationAmountName + otherFieldIndex;

					if (!result.TryGetValue(otherInformationBox, out Dictionary<int, string> pageIndexAndBoxName))
					{
						pageIndexAndBoxName = new Dictionary<int, string>();
						result[otherInformationBox] = pageIndexAndBoxName;
					}
					if (!result.TryGetValue(otherInformationAmount, out Dictionary<int, string> pageIndexAndBoxValue))
					{
						pageIndexAndBoxValue = new Dictionary<int, string>();
						result[otherInformationAmount] = pageIndexAndBoxValue;
					}

					pageIndexAndBoxName.Add(pageIndex, boxWithAmount.Key);
					pageIndexAndBoxValue.Add(pageIndex, FormatDecimal(boxWithAmount.Value));

					if (otherFieldIndex >= AdditionalFieldsPerPage)
					{
						otherFieldIndex = 0;
					}
				}

				PagesToInsert = pageIndex;

				return result;
			}

			public abstract Dictionary<string, decimal> GetOtherInfoSectionPdfFields();

			public abstract Dictionary<string, decimal> GetOtherInfoSectionXmlNodes();

			protected abstract string FormatSIN(string socialInsuranceNumber);
		}

		// Class for the T4Slip section of the T4 XML document and for all the fields of the T4 PDF document
		private class T4Slip : Slip
		{
			public override int AdditionalFieldsPerPage => 6;
			public override string OtherInformationBoxName => T4FieldNames.OtherInformationBox;
			public override string OtherInformationAmountName => T4FieldNames.OtherInformationAmount;

			public int Year { get; private set; }
			public string EmployerNameAndAddress { get; private set; }
			public string EmployeeLastName { get; private set; }
			public string EmployeeFirstName { get; private set; }
			public string EmployeeInitial { get; private set; }
			public string EmployeeAddress { get; private set; }
			public string EmployeeAddressLine1 { get; private set; }
			public string EmployeeAddressLine2 { get; private set; }
			public string EmployeeCity { get; private set; }
			public string EmployeeProvince { get; private set; }
			public string EmployeeCountry { get; private set; }
			public string EmployeePostalCode { get; private set; }
			/// <summary>
			/// Social Insurance Number without spaces (e.g. '123456789') for the XML document.
			/// </summary>
			public string SocialInsuranceNumber { get; private set; }
			/// <summary>
			/// Social Insurance Number with spaces (e.g. '123 456 789') for the PDF document.
			/// </summary>
			public string SocialInsuranceNumberBox12 { get; private set; }
			public string EmployeeNumber { get; private set; }
			public string EmployersAccountNumberBox54 { get; private set; }
			public string RPPDPSPRegistrationNumberBox50 { get; private set; }
			public bool ExemptCPPQPPBox28 { get; private set; }
			public bool ExemptEIBox28 { get; private set; }
			public bool ExemptPPIPBox28 { get; private set; }
			public string EmploymentCodeBox29 { get; private set; }
			public string ReportTypeCode { get; private set; }
			public string ProvinceOfEmploymentBox10 { get; private set; }
			public string EmployerOfferedDentalBenefitsBox45 { get; private set; }
			[T4XmlNode(NodeName = "empt_incamt", BoxName = "Box 14: Employment Income", Required = false)]
			public decimal? EmploymentIncomeBox14 { get; private set; }
			[T4XmlNode(NodeName = "cpp_cntrb_amt", BoxName = "Box 16: CPP Contributions", Required = false)]
			public decimal? CPPContributionsBox16 { get; private set; }
			[T4XmlNode(NodeName = "cppe_cntrb_amt", BoxName = "Box 16A: Second CPP Contributions", Required = false)]
			public decimal? CPPSecondContributionsBox16A { get; private set; }
			[T4XmlNode(NodeName = "qpp_cntrb_amt", BoxName = "Box 17: QPP Contributions", Required = false)]
			public decimal? QPPContributionsBox17 { get; private set; }
			[T4XmlNode(NodeName = "qppe_cntrb_amt", BoxName = "Box 17A: Second QPP Contributions", Required = false)]
			public decimal? QPPSecondContributionsBox17A { get; private set; }
			[T4XmlNode(NodeName = "empe_eip_amt", BoxName = "Box 18: EI Premiums", Required = false)]
			public decimal? EIPremiumsBox18 { get; private set; }
			[T4XmlNode(NodeName = "rpp_cntrb_amt", BoxName = "Box 20: RPP Contributions", Required = false)]
			public decimal? RPPContributionsBox20 { get; private set; }
			[T4XmlNode(NodeName = "itx_ddct_amt", BoxName = "Box 22: Income Tax Deducted", Required = false)]
			public decimal? IncomeTaxDeductedBox22 { get; private set; }
			[T4XmlNode(NodeName = "ei_insu_ern_amt", BoxName = "Box 24: EI Insurable Earnings", Required = true)]
			public decimal? EIInsurableEarningsBox24 { get; private set; }
			[T4XmlNode(NodeName = "cpp_qpp_ern_amt", BoxName = "Box 26: Pensionable Earnings", Required = true)]
			public decimal? PensionableEarningsBox26 { get; private set; }
			[T4XmlNode(NodeName = "unn_dues_amt", BoxName = "Box 44: Union Dues", Required = false)]
			public decimal? UnionDuesBox44 { get; private set; }
			[T4XmlNode(NodeName = "chrty_dons_amt", BoxName = "Box 46: Charitable Donations", Required = false)]
			public decimal? CharitableDonationsBox46 { get; private set; }
			[T4XmlNode(NodeName = "padj_amt", BoxName = "Box 52: Pension Adjustment", Required = false)]
			public decimal? PensionAdjustmentBox52 { get; private set; }
			[T4XmlNode(NodeName = "prov_pip_amt", BoxName = "Box 55: Employee PPIP Premiums", Required = false)]
			public decimal? EmployeesPPIPPremiumsBox55 { get; private set; }
			[T4XmlNode(NodeName = "prov_insu_ern_amt", BoxName = "Box 56: PPIP Insurable Earnings", Required = false)]
			public decimal? PPIPInsurableEarningsBox56 { get; private set; }

			private Dictionary<string, decimal> _OtherInfoSectionXmlNodes = new Dictionary<string, decimal>();
			private Dictionary<string, decimal> _OtherInfoSectionPdfFields = new Dictionary<string, decimal>();

			public T4Slip(PRTaxFormGenerator graph, TaxFormRequestParameters parameters)
			{
				PREmployee employee = PREmployee.PK.Find(graph, parameters.EmployeeID);
				Contact employeeContact = PXSelectorAttribute.Select<PREmployee.defContactID>(graph.Caches[typeof(PREmployee)], employee) as Contact;
				Address residenceAddress = PXSelectorAttribute.Select<PREmployee.defAddressID>(graph.Caches[typeof(PREmployee)], employee) as Address;
				int? businessAccountID = employee.ParentBAccountID;

				Branch branch = SelectFrom<Branch>.Where<Branch.bAccountID.IsEqual<P.AsInt>>.View.Select(graph, businessAccountID);
				if (branch != null)
				{
					Organization organization = Organization.PK.Find(graph, branch.OrganizationID);
					if (organization?.FileTaxesByBranches == false)
					{
						businessAccountID = organization?.BAccountID;
					}
				}

				BAccount businessAccount = SelectFrom<BAccountR>.Where<BAccountR.bAccountID.IsEqual<P.AsInt>>.View.Select(graph, businessAccountID);
				Address employmentAddress = PXSelectorAttribute.Select<BAccountR.defAddressID>(graph.Caches[typeof(BAccountR)], businessAccount) as Address;
				string employmentCountry = CS.Country.PK.Find(graph, employmentAddress.CountryID)?.Description;

				string payrollAccountNumber = PRTaxReportingAccount.PK.Find(graph, businessAccount.BAccountID)?.CRAPayrollAccountNumber;

				string socialInsuranceNumber = graph.EmployeeAttributes.Select(employee.BAccountID, CanadaReportField.EMP.SocialInsuranceNumber).TopFirst?.Value;
				string employmentCode = graph.EmployeeAttributes.Select(employee.BAccountID, CanadaReportField.EMP.EmploymentCode).TopFirst?.Value;

				int[] branchIDs = GetBranchIDsByBusinessAccount(parameters.OrgBAccountID);
				PRPayment[] allPayments = SelectFrom<PRPayment>
					.Where<PRPayment.branchID.IsIn<P.AsInt>
						.And<PRPayment.employeeID.IsEqual<P.AsInt>>
						.And<P.AsBool.IsEqual<True>
							.Or<PRPayment.released.IsEqual<True>
								.And<PRPayment.voided.IsEqual<False>>
								.And<PRPayment.docType.IsNotEqual<PayrollType.voidCheck>>>>
						.And<Where<DatePart<DatePart.year, PRPayment.transactionDate>, Equal<P.AsInt>>>>
						.View.Select(graph, branchIDs, employee.BAccountID, parameters.IncludeUnreleasedPaychecks, parameters.Year).FirstTableItems.ToArray();

				decimal totalIncome = 0;
				decimal totalTax = 0;

				decimal totalEI = 0;
				decimal totalEIEarnings = 0;
				decimal totalPPIPPremiums = 0;
				decimal totalPPIPEarnings = 0;
				decimal totalCPPEarnings = 0;
				decimal totalQPPEarnings = 0;

				Dictionary<int, ReportingType> reportingTypes = PRTaxWebServiceDataSlot.GetData(LocationConstants.CanadaCountryCode).ReportingTypes;
				List<PrepareTaxFormHelper.PensionPlanTaxDetails> pensionPlanDetails = new List<PrepareTaxFormHelper.PensionPlanTaxDetails>();

				foreach (PRPayment payment in allPayments)
				{
					var paymentEarnings = SelectFrom<PRPaymentEarning>
						.InnerJoin<EPEarningType>
							.On<PRPaymentEarning.FK.EarningType>
						.Where<PRPaymentEarning.docType.IsEqual<P.AsString>
							.And<PRPaymentEarning.refNbr.IsEqual<P.AsString>>>
						.OrderBy<PRPaymentEarning.hours.Desc>
						.View.Select(graph, payment.DocType, payment.RefNbr).ToArray();

					var paymentTaxes = SelectFrom<PRPaymentTax>
						.InnerJoin<PRTaxCode>
							.On<PRPaymentTax.FK.TaxCode>
						.InnerJoin<PRPayment>
							.On<PRPaymentTax.FK.Payment>
						.Where<PRPaymentTax.docType.IsEqual<P.AsString>
							.And<PRPaymentTax.refNbr.IsEqual<P.AsString>>
							.And<PRTaxCode.taxUniqueCode.StartsWith<P.AsString>
								.Or<PRTaxCode.taxUniqueCode.IsIn<P.AsString>>>>
						.OrderBy<PRPayment.transactionDate.Asc>
						.View.Select(graph, payment.DocType, payment.RefNbr, ProvinceIncomeTaxPrefix, new string[] { CanFITTaxUniqueCode, CanCPPTaxUniqueCode, CanQPPTaxUniqueCode, CanEITaxUniqueCode, CanPPIPTaxUniqueCode }).ToArray();

					var paymentEarningsArray = paymentEarnings.Select(x => x.GetItem<PRPaymentEarning>()).ToArray();

					string paycheckProvince = PrepareTaxFormHelper.GetPaycheckPITProvince(graph, employee, paymentEarningsArray);

					bool isPaycheckMatchingProvince = (paycheckProvince == parameters.ProvinceOfEmployment);

					PrepareTaxFormHelper.AddPensionPlanDetailsForPaymentTaxes(parameters, paycheckProvince, payment, paymentTaxes, pensionPlanDetails);

					if (!isPaycheckMatchingProvince)
					{
						continue;
					}

					var paymentDeductionsContributions = SelectFrom<PRPaymentDeduct>
						.InnerJoin<PRDeductCode>
							.On<PRPaymentDeduct.FK.DeductionCode>
						.Where<PRPaymentDeduct.docType.IsEqual<P.AsString>
							.And<PRPaymentDeduct.refNbr.IsEqual<P.AsString>>
							.And<PRDeductCode.cntReportTypeCAN.IsGreater<Zero>
								.Or<PRDeductCode.dedReportTypeCAN.IsGreater<Zero>>>>
						.View.Select(graph, payment.DocType, payment.RefNbr).ToArray();

					foreach (PXResult<PRPaymentTax, PRTaxCode> record in paymentTaxes)
					{
						PRTaxCode taxCode = record;
						PRPaymentTax paymentTax = record;

						if (taxCode.TaxUniqueCode == CanFITTaxUniqueCode)
						{
							totalTax += (paymentTax.TaxAmount ?? 0m);
						}
						if (taxCode.TaxUniqueCode.StartsWith(ProvinceIncomeTaxPrefix))
						{
							totalTax += (paymentTax.TaxAmount ?? 0m);
						}
						if (taxCode.TaxUniqueCode == CanEITaxUniqueCode)
						{
							totalEI += (paymentTax.TaxAmount ?? 0m);
							totalEIEarnings += (paymentTax.WageBaseAmount ?? 0m);
						}
						if (taxCode.TaxUniqueCode == CanPPIPTaxUniqueCode)
						{
							totalPPIPEarnings += (paymentTax.TaxAmount ?? 0m);
							totalPPIPPremiums += (paymentTax.WageBaseGrossAmt ?? 0m);
						}
					}

					bool hasIndianEmploymentEarning = false;

					foreach (PXResult<PRPaymentEarning, EPEarningType> record in paymentEarnings)
					{
						PRPaymentEarning paymentEarning = record;
						EPEarningType earningType = record;

						PREarningType prEarningType = earningType?.GetExtension<PREarningType>();

						if (reportingTypes.TryGetValue(prEarningType.ReportTypeCAN.Value, out ReportingType reportingType))
						{
							if (reportingType.TypeName != ReportingType.ExcludeFromBox14 && reportingType.TypeName != ReportingCodesForT4OtherSection.SpecialWorkSite)
							{
								totalIncome += paymentEarning.Amount.GetValueOrDefault();
							}
							if (reportingType.TypeID == 0)
							{
								continue;
							}

							if (!hasIndianEmploymentEarning && reportingType.TypeName == ReportingType.IndianEmployment)
							{
								hasIndianEmploymentEarning = true;
							}

							if (!string.IsNullOrWhiteSpace(reportingType.T4OtherInfoXmlTag))
							{
								if (!_OtherInfoSectionXmlNodes.ContainsKey(reportingType.T4OtherInfoXmlTag))
								{
									_OtherInfoSectionXmlNodes[reportingType.T4OtherInfoXmlTag] = 0;
								}

								_OtherInfoSectionXmlNodes[reportingType.T4OtherInfoXmlTag] += paymentEarning.Amount.GetValueOrDefault();

								string boxNumber = reportingType.TypeName.Replace("Box", string.Empty);
								if (!_OtherInfoSectionPdfFields.ContainsKey(boxNumber))
								{
									_OtherInfoSectionPdfFields[boxNumber] = 0;
								}

								_OtherInfoSectionPdfFields[boxNumber] += paymentEarning.Amount.GetValueOrDefault();

								if (reportingType.TypeName == ReportingType.IndianEmployment)
								{
									totalIncome -= paymentEarning.Amount.GetValueOrDefault();
								}
							}

							if (reportingType.TypeName == ReportingType.PensionAdjustment)
							{
								PensionAdjustmentBox52 = PensionAdjustmentBox52.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
							}
						}
					}

					foreach (PXResult<PRPaymentDeduct, PRDeductCode> record in paymentDeductionsContributions)
					{
						PRPaymentDeduct paymentDeduct = record;
						PRDeductCode deductCode = record;

						if (deductCode.ContribType != ContributionType.EmployeeDeduction && deductCode.CntReportTypeCAN > 0 &&
							reportingTypes.TryGetValue(deductCode.CntReportTypeCAN.Value, out ReportingType cntReportingType))
						{
							if (!string.IsNullOrWhiteSpace(cntReportingType.T4OtherInfoXmlTag))
							{
								if (!_OtherInfoSectionXmlNodes.ContainsKey(cntReportingType.T4OtherInfoXmlTag))
								{
									_OtherInfoSectionXmlNodes[cntReportingType.T4OtherInfoXmlTag] = 0;
								}

								string boxNumber = cntReportingType.TypeName.Replace("Box", string.Empty);
								if (!_OtherInfoSectionPdfFields.ContainsKey(boxNumber))
								{
									_OtherInfoSectionPdfFields[boxNumber] = 0;
								}

								_OtherInfoSectionXmlNodes[cntReportingType.T4OtherInfoXmlTag] += paymentDeduct.CntAmount.GetValueOrDefault();
								_OtherInfoSectionPdfFields[boxNumber] += paymentDeduct.CntAmount.GetValueOrDefault();

								// Refer to https://www.canada.ca/en/revenue-agency/services/forms-publications/publications/rc4120/employers-guide-filing-t4-slip-summary.html#fn1-0-rf
								List<string> listOfReportingTypesWhichAffectEmploymentIncome = new List<string>
								{
									ReportingCodesForT4OtherSection.BoardAndLodging,
									ReportingCodesForT4OtherSection.TravelInPrescribedZone,
									ReportingCodesForT4OtherSection.PersonalUseOfVehicle,
									ReportingCodesForT4OtherSection.LowInterestLoans,
									ReportingCodesForT4OtherSection.SecurityOptionsBenefits,
									ReportingCodesForT4OtherSection.OtherTaxableAllowances,
									ReportingCodesForT4OtherSection.EmploymentCommissions,
									ReportingCodesForT4OtherSection.CanadianArmedForcesPersonnelAndPoliceDeduction
								};

								if (listOfReportingTypesWhichAffectEmploymentIncome.Contains(cntReportingType.TypeName))
								{
									totalIncome += paymentDeduct.CntAmount.GetValueOrDefault();
								}
							}

							if (cntReportingType.TypeName == "Box14")
							{
								totalIncome += paymentDeduct.CntAmount.GetValueOrDefault();
							}

							if (cntReportingType.TypeName == ReportingType.PensionAdjustment)
							{
								PensionAdjustmentBox52 = PensionAdjustmentBox52.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							}
						}

						if (deductCode.ContribType != ContributionType.EmployerContribution && deductCode.DedReportTypeCAN > 0 &&
							reportingTypes.TryGetValue(deductCode.DedReportTypeCAN.Value, out ReportingType dedReportingType))
						{
							if ((dedReportingType.TypeName == ReportingType.IndianRPPContributions || dedReportingType.TypeName == ReportingType.IndianUnionsDues) &&
								!hasIndianEmploymentEarning)
							{
								continue;
							}

							if (dedReportingType.TypeName == ReportingType.RPPcontributions)
							{
								RPPContributionsBox20 = RPPContributionsBox20.GetValueOrDefault() + paymentDeduct.DedAmount.GetValueOrDefault();
							}
							else if (dedReportingType.TypeName == ReportingType.UnionDues)
							{
								UnionDuesBox44 = UnionDuesBox44.GetValueOrDefault() + paymentDeduct.DedAmount.GetValueOrDefault();
							}
							else if (dedReportingType.TypeName == ReportingType.CharitableDonations)
							{
								CharitableDonationsBox46 = CharitableDonationsBox46.GetValueOrDefault() + paymentDeduct.DedAmount.GetValueOrDefault();
							}
							else if (dedReportingType.TypeName == ReportingType.PensionAdjustment)
							{
								PensionAdjustmentBox52 = PensionAdjustmentBox52.GetValueOrDefault() + paymentDeduct.DedAmount.GetValueOrDefault();
							}
							else if (!string.IsNullOrWhiteSpace(dedReportingType.T4OtherInfoXmlTag))
							{
								if (!_OtherInfoSectionXmlNodes.ContainsKey(dedReportingType.T4OtherInfoXmlTag))
								{
									_OtherInfoSectionXmlNodes[dedReportingType.T4OtherInfoXmlTag] = 0;
								}

								_OtherInfoSectionXmlNodes[dedReportingType.T4OtherInfoXmlTag] += paymentDeduct.DedAmount.GetValueOrDefault();

								string boxNumber = dedReportingType.TypeName.Replace("Box", string.Empty);
								if (!_OtherInfoSectionPdfFields.ContainsKey(boxNumber))
								{
									_OtherInfoSectionPdfFields[boxNumber] = 0;
								}

								_OtherInfoSectionPdfFields[boxNumber] += paymentDeduct.DedAmount.GetValueOrDefault();
							}
						}
					}
				}

				Year = parameters.Year;

				EmployerNameAndAddress = GetEmployerNameAndAddress(businessAccount.AcctName, employmentAddress, employmentCountry);

				EmployeeLastName = employeeContact.LastName;
				EmployeeFirstName = employeeContact.FirstName;
				EmployeeInitial = employeeContact.MidName;

				EmployeeAddress = GetEmployeeAddress(residenceAddress);
				EmployeeAddressLine1 = residenceAddress.AddressLine1;
				EmployeeAddressLine2 = residenceAddress.AddressLine2;
				EmployeeCity = residenceAddress.City;
				EmployeeProvince = GetProvinceCode(residenceAddress.State, residenceAddress.CountryID);
				EmployeeCountry = GetCountryCode(residenceAddress.CountryID);
				EmployeePostalCode = residenceAddress.PostalCode;

				ProvinceOfEmploymentBox10 = GetProvinceCode(parameters.ProvinceOfEmployment, employmentAddress?.CountryID);

				PRCompanyTaxAttribute companyEmployerOfferedDentalBenefits = graph.CompanyAttributes.Select(CanadaReportField.EMP.EmployerOfferedDentalBenefits).TopFirst;

				EmployerOfferedDentalBenefitsBox45 = companyEmployerOfferedDentalBenefits.SettingLevel != SettingLevel.Global ?
					graph.GetSettingValue(graph, companyEmployerOfferedDentalBenefits, employee.BAccountID) : companyEmployerOfferedDentalBenefits?.Value;

				SocialInsuranceNumber = socialInsuranceNumber;
				SocialInsuranceNumberBox12 = FormatSIN(socialInsuranceNumber);
				EmployeeNumber = employee.AcctCD;

				EmployersAccountNumberBox54 = payrollAccountNumber;
				PRCompanyTaxAttribute companyRPPDPSP = graph.CompanyAttributes.Select(CanadaReportField.EMP.RPPDPSPRegistrationNumber).TopFirst;
				PREmployeeAttribute employeeRPPDPSP = graph.EmployeeAttributes.Select(employee.BAccountID, CanadaReportField.EMP.RPPDPSPRegistrationNumber).TopFirst;

				RPPDPSPRegistrationNumberBox50 = companyRPPDPSP.SettingLevel != SettingLevel.Global ? graph.GetSettingValue(graph, companyRPPDPSP, employee.BAccountID) : companyRPPDPSP?.Value;

				EmploymentCodeBox29 = employmentCode;

				ReportTypeCode = parameters.ReportTypeCode;
				bool exemptEmployment =
					employmentCode == EmploymentCodes.PlacementAgencyWorker ||
					employmentCode == EmploymentCodes.TaxiDrivers ||
					employmentCode == EmploymentCodes.Barbers ||
					employmentCode == EmploymentCodes.Fishers;
				if (!exemptEmployment)
				{
					EmploymentIncomeBox14 = totalIncome;
				}

				//ToDo AC-329809: Remove 'as PayrollSettingsCache' in 2025r2Beta
				PensionPlanTierDetails canadianPensionPlan = (graph.SettingsCache as PayrollSettingsCache).GetCanadianPensionPlanTierDetails(parameters.Year);
				PensionPlanTierDetails quebecPensionPlan = (graph.SettingsCache as PayrollSettingsCache).GetQuebecPensionPlanTierDetails(parameters.Year);

				// Calculate all pension data in one pass
				var pensionCalculationResult = PrepareTaxFormHelper.CalculateAllPensionData(pensionPlanDetails, canadianPensionPlan, quebecPensionPlan, GovernmentSlipTypes.T4, parameters.ProvinceOfEmployment);
				totalCPPEarnings = pensionCalculationResult.CppProvinceEarnings;
				totalQPPEarnings = pensionCalculationResult.QppProvinceEarnings;

				EIPremiumsBox18 = totalEI;

				IncomeTaxDeductedBox22 = totalTax;

				EIInsurableEarningsBox24 = totalEIEarnings;

				if (ProvinceOfEmploymentBox10 == PRPrepareTaxFormsMaint.StateOfQuebecCode)
				{
					PensionableEarningsBox26 = totalQPPEarnings;

					QPPContributionsBox17 = pensionCalculationResult.QppTier1;
					QPPSecondContributionsBox17A = pensionCalculationResult.QppTier2;
				}
				else
				{
					PensionableEarningsBox26 = totalCPPEarnings;

					CPPContributionsBox16 = pensionCalculationResult.CppTier1;
					CPPSecondContributionsBox16A = pensionCalculationResult.CppTier2;
				}

				EmployeesPPIPPremiumsBox55 = totalPPIPEarnings;
				PPIPInsurableEarningsBox56 = totalPPIPPremiums;
				ExemptCPPQPPBox28 = !(CPPContributionsBox16 > 0 || QPPContributionsBox17 > 0 || PensionableEarningsBox26 > 0);
				ExemptEIBox28 = !(EIPremiumsBox18 > 0 || EIInsurableEarningsBox24 > 0);
				ExemptPPIPBox28 = !(EmployeesPPIPPremiumsBox55 > 0 || PPIPInsurableEarningsBox56 > 0);
			}

			protected override string FormatSIN(string socialInsuranceNumber)
			{
				if (!string.IsNullOrWhiteSpace(socialInsuranceNumber) && socialInsuranceNumber.Length == 9)
				{
					return socialInsuranceNumber.Insert(6, " ").Insert(3, " ");
				}

				return socialInsuranceNumber;
			}

			public override Dictionary<string, decimal> GetOtherInfoSectionPdfFields()
			{
				return _OtherInfoSectionPdfFields;
			}

			public override Dictionary<string, decimal> GetOtherInfoSectionXmlNodes()
			{
				return _OtherInfoSectionXmlNodes;
			}
		}

		private class SummaryPensionInfo
		{
			public decimal TotalEmployerCPP { get; set; }
			public decimal TotalEmployerQPP { get; set; }
			public List<PXResult<PRPaymentTax, PRTaxCode>> PensionTaxes { get; set; }

			public SummaryPensionInfo()
			{
				TotalEmployerCPP = 0m;
				TotalEmployerQPP = 0m;
				PensionTaxes = new List<PXResult<PRPaymentTax, PRTaxCode>>();
			}
		}

		// Class for the T4Summary section of the T4 XML document
		private class T4SummaryInfo
		{
			private const string CanCPPEmployerTaxUniqueCode = "475_700000000";
			private const string CanQPPEmployerTaxUniqueCode = "477_700000000";
			private const string CanEIEmployerTaxUniqueCode = "473_700000000";

			public string PayrollAccountNumber { get; private set; }

			public string EmployerNameLine1 { get; private set; }
			public string EmployerNameLine2 { get; private set; } // No mapping
			public string EmployerNameLine3 { get; private set; } // No mapping

			public string EmployerAddressLine1 { get; private set; }
			public string EmployerAddressLine2 { get; private set; }
			public string EmployerCity { get; private set; }
			public string EmployerProvince { get; private set; }
			public string EmployerCountry { get; private set; }
			public string EmployerPostalCode { get; private set; }

			public string ContactName { get; private set; }
			public string ContactAreaCode { get; private set; }
			public string ContactTelephoneNumber { get; private set; }
			public string ContactExtension { get; private set; }    // No mapping

			public string TaxationYear { get; private set; }
			public int T4SlipRecordsNumber { get; private set; }

			public string Proprietor1SIN { get; private set; }
			public string Proprietor2SIN { get; private set; }

			public string ReportTypeCode { get; private set; }
			public string FilerAmendmentNote { get; private set; }  // No mapping

			#region Total Amounts
			public decimal TotalEmploymentIncome { get; private set; }  // No mapping
			public decimal TotalCPPContributions { get; private set; }  // No mapping
			public decimal TotalEIPremiums { get; private set; }        // No mapping
			public decimal TotalRPPContributions { get; private set; }  // No mapping
			public decimal TotalIncomeTaxDeducted { get; private set; } // No mapping
			public decimal TotalPensionAdjustment { get; private set; } // No mapping
			public decimal TotalEmployersCPPContributions { get; private set; }
			public decimal TotalEmployersCPPTier2Contributions { get; private set; }
			public decimal TotalEmployersEIremiums { get; private set; }
			#endregion Total Amounts

			public T4SummaryInfo(PRTaxFormGenerator graph, PRTaxFormBatch taxFormBatch, List<int?> employeeIDs)
			{
				BAccount businessAccount = SelectFrom<BAccountR>.Where<BAccountR.bAccountID.IsEqual<P.AsInt>>.View.Select(graph, taxFormBatch.OrgBAccountID);
				Address employerAddress = PXSelectorAttribute.Select<BAccountR.defAddressID>(graph.Caches[typeof(BAccountR)], businessAccount) as Address;
				PRTaxReportingAccount taxReportingAccount = PRTaxReportingAccount.PK.Find(graph, businessAccount.BAccountID);
				int? contactID = taxReportingAccount?.T4ContactID ?? businessAccount.DefContactID;
				Contact businessContact = SelectFrom<Contact>.Where<Contact.contactID.IsEqual<P.AsInt>>.View.Select(graph, contactID);

				PayrollAccountNumber = taxReportingAccount?.CRAPayrollAccountNumber;

				EmployerNameLine1 = businessAccount.AcctName;

				EmployerAddressLine1 = employerAddress.AddressLine1;
				EmployerAddressLine2 = employerAddress.AddressLine2;
				EmployerCity = employerAddress.City;
				EmployerProvince = GetProvinceCode(employerAddress.State, employerAddress.CountryID);
				EmployerCountry = GetCountryCode(employerAddress.CountryID);
				EmployerPostalCode = employerAddress.PostalCode;

				ContactName = businessContact.DisplayName;
				string phoneNumber = GetFormattedNationalPhoneNumber(businessContact.Phone1);
				if (phoneNumber.Length >= 3)
				{
					ContactAreaCode = phoneNumber.Substring(0, 3);
				}
				if (phoneNumber.Length >= 10)
				{
					ContactTelephoneNumber = string.Concat(phoneNumber.Substring(3, 3), "-", phoneNumber.Substring(6, 4));
				}

				TaxationYear = taxFormBatch.Year;
				T4SlipRecordsNumber = employeeIDs.Count;

				Proprietor1SIN = graph.CompanyAttributes.Select(CanadaReportField.CMP.SocialInsuranceNumberProprietor1).TopFirst?.Value;
				Proprietor2SIN = graph.CompanyAttributes.Select(CanadaReportField.CMP.SocialInsuranceNumberProprietor2).TopFirst?.Value;

				ReportTypeCode = taxFormBatch.DocType == TaxFormBatchType.Original ? TaxFormBatchType.Original : TaxFormBatchType.Amendment;

				var paymentTaxes = SelectFrom<PRPaymentTax>
					.InnerJoin<PRTaxCode>
						.On<PRPaymentTax.FK.TaxCode>
					.InnerJoin<PRPayment>
						.On<PRPaymentTax.FK.Payment>
					.Where<PRPayment.released.IsEqual<True>
						.And<PRPayment.voided.IsEqual<False>>
						.And<PRPayment.docType.IsNotEqual<PayrollType.voidCheck>>
						.And<Where<DatePart<DatePart.year, PRPayment.transactionDate>, Equal<P.AsInt>>>
						.And<PRPayment.employeeID.IsIn<P.AsInt>>
						.And<PRTaxCode.taxUniqueCode.IsIn<P.AsString>>
						.And<PRTaxCode.isDeleted.IsEqual<False>>>
					.OrderBy<PRPayment.transactionDate.Asc>
					.View.Select(graph, taxFormBatch.Year, employeeIDs, new string[] { CanCPPEmployerTaxUniqueCode, CanQPPEmployerTaxUniqueCode, CanEIEmployerTaxUniqueCode }).ToArray();

				Dictionary<int, SummaryPensionInfo> employeePensionInfo = new Dictionary<int, SummaryPensionInfo>();

				foreach (PXResult<PRPaymentTax, PRTaxCode, PRPayment> record in paymentTaxes)
				{
					PRTaxCode taxCode = record;
					PRPaymentTax paymentTax = record;
					PRPayment payment = record;

					if (taxCode.TaxUniqueCode == CanCPPEmployerTaxUniqueCode || taxCode.TaxUniqueCode == CanQPPEmployerTaxUniqueCode)
					{
						if (!employeePensionInfo.TryGetValue(payment.EmployeeID.Value, out SummaryPensionInfo pensionInfo))
						{
							pensionInfo = new SummaryPensionInfo();
							employeePensionInfo[payment.EmployeeID.Value] = pensionInfo;
						}

					if (taxCode.TaxUniqueCode == CanCPPEmployerTaxUniqueCode)
					{
							pensionInfo.TotalEmployerCPP += (paymentTax.TaxAmount ?? 0m);
						}
						if (taxCode.TaxUniqueCode == CanQPPEmployerTaxUniqueCode)
						{
							pensionInfo.TotalEmployerQPP += (paymentTax.TaxAmount ?? 0m);
						}
						pensionInfo.PensionTaxes.Add(record);
					}
					if (taxCode.TaxUniqueCode == CanEIEmployerTaxUniqueCode)
					{
						TotalEmployersEIremiums += (paymentTax.TaxAmount ?? 0m);
					}
				}

				int year = int.Parse(taxFormBatch.Year);
				PensionPlanTierDetails canadianPensionPlan = (graph.SettingsCache as PayrollSettingsCache).GetCanadianPensionPlanTierDetails(year);
				PensionPlanTierDetails quebecPensionPlan = (graph.SettingsCache as PayrollSettingsCache).GetQuebecPensionPlanTierDetails(year);

				foreach (SummaryPensionInfo pensionInfo in employeePensionInfo.Values)
				{
					if (pensionInfo.TotalEmployerCPP > 0 && pensionInfo.TotalEmployerQPP == 0)
					{
						TotalEmployersCPPContributions += graph.GetFirstTierTax(canadianPensionPlan, pensionInfo.TotalEmployerCPP);
						TotalEmployersCPPTier2Contributions += graph.GetSecondTierTax(canadianPensionPlan, pensionInfo.TotalEmployerCPP);
					}
					else if (pensionInfo.TotalEmployerCPP > 0 && pensionInfo.TotalEmployerQPP > 0)
					{
						PensionTiersContainer pensionTiersContainer = GetEmployerPensionTiers(pensionInfo.PensionTaxes, canadianPensionPlan, quebecPensionPlan);

						if (taxFormBatch.ProvinceOfEmployment != PRPrepareTaxFormsMaint.StateOfQuebecCode)
						{
							TotalEmployersCPPContributions += pensionTiersContainer.CppTiers.Tier1Tax;
							TotalEmployersCPPTier2Contributions += pensionTiersContainer.CppTiers.Tier2Tax;
						}
					}
				}
			}

			private PensionTiersContainer GetEmployerPensionTiers(List<PXResult<PRPaymentTax, PRTaxCode>> pensionTaxes, PensionPlanTierDetails canadaPensionPlan, PensionPlanTierDetails quebecPensionPlan)
			{
				PensionTiers cppTiers = new PensionTiers(canadaPensionPlan);
				PensionTiers qppTiers = new PensionTiers(quebecPensionPlan);

				foreach (PXResult<PRPaymentTax, PRTaxCode> record in pensionTaxes)
				{
					PRTaxCode taxCode = record;
					PRPaymentTax pensionTax = record;

					decimal taxAmount = pensionTax.TaxAmount.GetValueOrDefault();
					decimal wageBaseGrossAmount = pensionTax.WageBaseGrossAmt.GetValueOrDefault();

					decimal pensionableWages = cppTiers.Wages + qppTiers.Wages;

					if (taxCode.TaxUniqueCode == CanCPPEmployerTaxUniqueCode)
					{
						cppTiers.UpdateTax(pensionableWages, taxAmount, wageBaseGrossAmount);
					}
					else if (taxCode.TaxUniqueCode == CanQPPEmployerTaxUniqueCode)
					{
						qppTiers.UpdateTax(pensionableWages, taxAmount, wageBaseGrossAmount);
					}
				}

				return new PensionTiersContainer(cppTiers, qppTiers);
			}
		}

		private class RL1Slip : Slip
		{
			public override int AdditionalFieldsPerPage => 4;
			public override string OtherInformationBoxName => RL1FieldNames.AdditionalInformationBox;
			public override string OtherInformationAmountName => RL1FieldNames.AdditionalInformationAmount;

			public int Year { get; private set; }		
			public string StatementCode { get; private set; }
			public string SocialInsuranceNumber { get; private set; }
			public string ReferenceNumber { get; private set; }

			public string EmployeeLastAndFirstName { get; private set; }
			public string EmployeeLastName { get; private set; }
			public string EmployeeFirstName { get; private set; }
			public string EmployeeApartementHouseStreet { get; private set; }
			public string EmployeeCity { get; private set; }
			public string EmployeeProvinceAndPostalCode { get; private set; }
			public string EmployeeProvince { get; private set; }
			public string EmployeePostalCode { get; private set; }

			public string EmployerLastAndFirstName { get; private set; }
			public string EmployerApartementHouseStreet { get; private set; }
			public string EmployerCity  { get; private set; }
			public string EmployerProvinceAndPostalCode { get; private set; }

			public decimal? EmploymentIncomeBoxA { get; private set; }
			public decimal? QPPContributionsBoxB { get; private set; }
			public decimal? QPPContributionsBoxBA { get; private set; }
			public decimal? QPPContributionsBoxBB { get; private set; }

			public decimal? EIPremiumsBoxC { get; private set; }
			public decimal? RPPContributionsBoxD { get; private set; }
			public decimal? QuebecIncomeTaxBoxE { get; private set; }
			public decimal? UnionDuesBoxF { get; private set; }
			public decimal? PensionableSalaryQPPBoxG { get; private set; }
			public decimal? QPIPPremiumBoxH { get; private set; }
			public decimal? EligibleSalaryQPIPBoxI { get; private set; }
			public decimal? CommissionsBoxM { get; private set; }
			public decimal? CharitableDonationsBoxN { get; private set; }
			public decimal? OtherIncomeBoxO { get; private set; }
			public decimal? DeferredSalaryBoxQ { get; private set; }
			public decimal? IncomeSituatedOnAReserveBoxR { get; private set; }
			public decimal? TipsBoxS { get; private set; }
			public decimal? TipsAllocatedByTheEmployerBoxT { get; private set; }
			public decimal? PhasedRetirementBoxU { get; private set; }

			public decimal? PrivateHealthServicesPlanBoxJ { get; private set; }
			public decimal? RemoteAreaTripsBoxK { get; private set; }
			public decimal? OtherBenefitsBoxL { get; private set; }
			public decimal? ContrToMultiEmployerInsPlanBoxP { get; private set; }
			public decimal? MealsAndLodgingBoxV { get; private set; }
			public decimal? MotorVehicleBoxW { get; private set; }
			public string CodeCaseO { get; private set; }

			private Dictionary<string, decimal> _AdditionalInformationBoxFields = new Dictionary<string, decimal>();

			private Regex letterDashDigitRegex = new Regex("^[A-Z][-][0-9]+$");
			private Regex threeDigitRegex = new Regex("^[0-9]{3}$");
			private Regex codeCaseORegex = new Regex("^[A-Z]{2}$");

			private const string codeCaseOPrefix = "RZ-";
			private const string CPPContribution = "B-1";
			private const string AdditionalCPPContribution = "B-2";

			public RL1Slip(PRTaxFormGenerator graph, TaxFormRequestParameters parameters)
			{
				PREmployee employee = PREmployee.PK.Find(graph, parameters.EmployeeID);
				Contact employeeContact = PXSelectorAttribute.Select<PREmployee.defContactID>(graph.Caches[typeof(PREmployee)], employee) as Contact;
				Address residenceAddress = PXSelectorAttribute.Select<PREmployee.defAddressID>(graph.Caches[typeof(PREmployee)], employee) as Address;
				BAccount businessAccount = SelectFrom<BAccountR>.Where<BAccountR.bAccountID.IsEqual<P.AsInt>>.View.Select(graph, employee.ParentBAccountID);
				Address employmentAddress = PXSelectorAttribute.Select<BAccountR.defAddressID>(graph.Caches[typeof(BAccountR)], businessAccount) as Address;

				string payrollAccountNumber = PRTaxReportingAccount.PK.Find(graph, businessAccount.BAccountID)?.CRAPayrollAccountNumber;

				string socialInsuranceNumber = graph.EmployeeAttributes.Select(employee.BAccountID, CanadaReportField.EMP.SocialInsuranceNumber).TopFirst?.Value;
				string employmentCode = graph.EmployeeAttributes.Select(employee.BAccountID, CanadaReportField.EMP.EmploymentCode).TopFirst?.Value;

				int[] branchIDs = GetBranchIDsByBusinessAccount(parameters.OrgBAccountID);
				PRPayment[] allPayments = SelectFrom<PRPayment>
					.Where<PRPayment.branchID.IsIn<P.AsInt>
						.And<PRPayment.employeeID.IsEqual<P.AsInt>>
						.And<P.AsBool.IsEqual<True>
							.Or<PRPayment.released.IsEqual<True>
								.And<PRPayment.voided.IsEqual<False>>
								.And<PRPayment.docType.IsNotEqual<PayrollType.voidCheck>>>>
						.And<Where<DatePart<DatePart.year, PRPayment.transactionDate>, Equal<P.AsInt>>>>
						.View.Select(graph, branchIDs, employee.BAccountID, parameters.IncludeUnreleasedPaychecks, parameters.Year).FirstTableItems.ToArray();

				Dictionary<int, ReportingType> reportingTypes = PRTaxWebServiceDataSlot.GetData(LocationConstants.CanadaCountryCode).ReportingTypes;
				Dictionary<int, ReportingType> qcReportingTypes = PRTaxWebServiceDataSlot.GetData(LocationConstants.CanadaCountryCode).QuebecReportingTypes;

				var taxesPerYearIncludingAllProvinces = new List<PXResult<PRPaymentTax, PRTaxCode>>();

				List<PrepareTaxFormHelper.PensionPlanTaxDetails> pensionPlanDetails = new List<PrepareTaxFormHelper.PensionPlanTaxDetails>();

				// The following collections are only for payments where Quebec is the main PIT (Personal Income Tax) province.
				var taxesPerYear = new List<PXResult<PRPaymentTax, PRTaxCode>>();
				var earningsPerYear = new List<PXResult<PRPaymentEarning, EPEarningType>>();
				var deductionsAndBenefitsPerYear = new List<PXResult<PRPaymentDeduct, PRDeductCode>>();

				var employmentIncomeBoxA = 0m;

				foreach (PRPayment payment in allPayments)
				{
					PXResult<PRPaymentTax, PRTaxCode>[] paymentTaxes = SelectFrom<PRPaymentTax>
						.InnerJoin<PRTaxCode>
							.On<PRPaymentTax.FK.TaxCode>
						.InnerJoin<PRPayment>
							.On<PRPaymentTax.FK.Payment>
						.Where<PRPaymentTax.docType.IsEqual<P.AsString>
							.And<PRPaymentTax.refNbr.IsEqual<P.AsString>>
							.And<PRTaxCode.taxUniqueCode.IsIn<P.AsString>>
							.And<PRTaxCode.isDeleted.IsEqual<False>>>
						.OrderBy<PRPayment.transactionDate.Asc>
						.View.Select(graph, payment.DocType, payment.RefNbr, new string[] { QCPITTaxUniqueCode, CanCPPTaxUniqueCode, CanQPPTaxUniqueCode, CanEITaxUniqueCode, CanPPIPTaxUniqueCode })
						.Select(item => (PXResult<PRPaymentTax, PRTaxCode>)item).ToArray();


					var earningsForCurrentPayment = SelectFrom<PRPaymentEarning>
						.Where<PRPaymentEarning.docType.IsEqual<P.AsString>
							.And<PRPaymentEarning.refNbr.IsEqual<P.AsString>>>
						.OrderBy<PRPaymentEarning.hours.Desc>
						.View.Select(graph, payment.DocType, payment.RefNbr).FirstTableItems.ToArray();

					taxesPerYearIncludingAllProvinces.AddRange(paymentTaxes);

					string paycheckProvince = PrepareTaxFormHelper.GetPaycheckPITProvince(graph, employee, earningsForCurrentPayment);

					bool isPaycheckMatchingProvince = (paycheckProvince == ProvinceOfEmployment.Quebec);

					PrepareTaxFormHelper.AddPensionPlanDetailsForPaymentTaxes(parameters, paycheckProvince, payment, paymentTaxes, pensionPlanDetails);

					if (!isPaycheckMatchingProvince)
					{
						continue;
					}

					// Box A must include only earnings from payments where Quebec is the main PIT (Personal Income Tax) province.
					employmentIncomeBoxA += payment.TotalEarnings.Value;

					PXResult<PRPaymentEarning, EPEarningType>[] paymentEarnings = SelectFrom<PRPaymentEarning>
						.InnerJoin<EPEarningType>
							.On<PRPaymentEarning.FK.EarningType>
						.Where<PRPaymentEarning.docType.IsEqual<P.AsString>
							.And<PRPaymentEarning.refNbr.IsEqual<P.AsString>>
							.And<PREarningType.reportTypeCAN.IsGreater<Zero>
								.Or<PREarningType.quebecReportTypeCAN.IsGreater<Zero>>>>
						.View.Select(graph, payment.DocType, payment.RefNbr)
						.Select(item => (PXResult<PRPaymentEarning, EPEarningType>)item).ToArray();

					PXResult<PRPaymentDeduct, PRDeductCode>[] paymentDeductionsContributions = SelectFrom<PRPaymentDeduct>
						.InnerJoin<PRDeductCode>
							.On<PRPaymentDeduct.FK.DeductionCode>
						.Where<PRPaymentDeduct.docType.IsEqual<P.AsString>
							.And<PRPaymentDeduct.refNbr.IsEqual<P.AsString>>
							.And<PRDeductCode.cntReportTypeCAN.IsGreater<Zero>
								.Or<PRDeductCode.dedReportTypeCAN.IsGreater<Zero>>
								.Or<PRDeductCode.cntQuebecReportTypeCAN.IsGreater<Zero>>
								.Or<PRDeductCode.dedQuebecReportTypeCAN.IsGreater<Zero>>>>
						.View.Select(graph, payment.DocType, payment.RefNbr)
						.Select(item => (PXResult<PRPaymentDeduct, PRDeductCode>)item).ToArray();

					taxesPerYear.AddRange(paymentTaxes);
					earningsPerYear.AddRange(paymentEarnings);
					deductionsAndBenefitsPerYear.AddRange(paymentDeductionsContributions);
				}

				EmploymentIncomeBoxA = employmentIncomeBoxA;

				// Use all paychecks for CPP/QPP calculation
				ProcessCPPAndQPPPaymentTaxes(graph, parameters, taxesPerYearIncludingAllProvinces, pensionPlanDetails);

				// Use only Quebec PIT paychecks for other taxes
				ProcessOtherPaymentTaxes(graph, parameters, taxesPerYear);

				ProcessPaymentEarnings(earningsPerYear, qcReportingTypes);
				ProcessPaymentDeductionsContributions(deductionsAndBenefitsPerYear, reportingTypes, qcReportingTypes);

				Year = parameters.Year;

				StatementCode = TaxFormBatchType.GetRL1TypeCode(parameters.ReportTypeCode);
				SocialInsuranceNumber = FormatSIN(socialInsuranceNumber);

				EmployeeLastName = employeeContact.LastName;
				EmployeeFirstName = employeeContact.FirstName;
				EmployeeLastAndFirstName = GetFullName();
				EmployeeApartementHouseStreet = GetApartementHouseStreet(residenceAddress);
				EmployeeCity = residenceAddress.City;
				EmployeeProvince = residenceAddress.State;
				EmployeePostalCode = residenceAddress.PostalCode;
				EmployeeProvinceAndPostalCode = GetProvinceAndPostalCode(residenceAddress);

				EmployerLastAndFirstName = businessAccount.AcctName;
				EmployerApartementHouseStreet = GetApartementHouseStreet(employmentAddress);
				EmployerCity = employmentAddress.City;
				EmployerProvinceAndPostalCode = GetProvinceAndPostalCode(employmentAddress);
			}

			private void ProcessOtherPaymentTaxes(PRTaxFormGenerator graph,
				TaxFormRequestParameters parameters,
				List<PXResult<PRPaymentTax, PRTaxCode>> paymentTaxes)
			{
				decimal qcIncomeTax = 0;

				decimal totalEI = 0;
				decimal totalEIEarnings = 0;
				decimal totalPPIPPremiums = 0;
				decimal totalPPIPEarnings = 0;

				foreach (PXResult<PRPaymentTax, PRTaxCode> record in paymentTaxes)
				{
					PRTaxCode taxCode = record;
					PRPaymentTax paymentTax = record;

					if (taxCode.TaxUniqueCode == QCPITTaxUniqueCode)
					{
						qcIncomeTax += (paymentTax.TaxAmount ?? 0m);
					}
					if (taxCode.TaxUniqueCode == CanEITaxUniqueCode)
					{
						totalEI += (paymentTax.TaxAmount ?? 0m);
						totalEIEarnings += (paymentTax.WageBaseGrossAmt ?? 0m);
					}
					if (taxCode.TaxUniqueCode == CanPPIPTaxUniqueCode)
					{
						totalPPIPPremiums += (paymentTax.TaxAmount ?? 0m);
						totalPPIPEarnings += (paymentTax.WageBaseGrossAmt ?? 0m);
					}
				}

				EIPremiumsBoxC = totalEI;

				QuebecIncomeTaxBoxE = qcIncomeTax;
				QPIPPremiumBoxH = totalPPIPPremiums;
				EligibleSalaryQPIPBoxI = totalPPIPEarnings;
			}

			private void ProcessCPPAndQPPPaymentTaxes(PRTaxFormGenerator graph,
				TaxFormRequestParameters parameters,
				List<PXResult<PRPaymentTax, PRTaxCode>> paymentTaxes,
				List<PrepareTaxFormHelper.PensionPlanTaxDetails> pensionPlanDetails)
			{
				//ToDo AC-329809: Remove 'as PayrollSettingsCache' in 2025r2Beta
				PensionPlanTierDetails quebecPensionPlan = (graph.SettingsCache as PayrollSettingsCache).GetQuebecPensionPlanTierDetails(parameters.Year);
				PensionPlanTierDetails canadaPensionPlan = (graph.SettingsCache as PayrollSettingsCache).GetCanadianPensionPlanTierDetails(parameters.Year);

				var totals = PrepareTaxFormHelper.CalculateAllPensionData(pensionPlanDetails, canadaPensionPlan, quebecPensionPlan, GovernmentSlipTypes.RL1, ProvinceOfEmployment.Quebec);

				// RL-1 specific outputs
				QPPContributionsBoxB = totals.QppTotalContribution;
				QPPContributionsBoxBA = totals.QppTier1;
				QPPContributionsBoxBB = totals.QppTier2;
				PensionableSalaryQPPBoxG = totals.QppTotalEarnings;

				// Additional info nodes for CPP contributions remain here (presentation concern)
				if (totals.CppTier1 > 0 || totals.CppTier2 > 0)
				{
					AddAdditionalInfoNode(CPPContribution, totals.CppTier1);
					AddAdditionalInfoNode(AdditionalCPPContribution, totals.CppTier2);
				}
			}

			private void ProcessPaymentEarnings(List<PXResult<PRPaymentEarning, EPEarningType>> paymentEarnings,
				Dictionary<int, ReportingType> quebecReportingTypes)
			{
				foreach (PXResult<PRPaymentEarning, EPEarningType> record in paymentEarnings)
				{
					PRPaymentEarning paymentEarning = record;
					EPEarningType earningType = record;

					PREarningType prEarningType = earningType?.GetExtension<PREarningType>();

					if (prEarningType.QuebecReportTypeCAN > 0 &&
						quebecReportingTypes.TryGetValue(prEarningType.QuebecReportTypeCAN.Value, out ReportingType quebecReportingType))
					{
						if (quebecReportingType.TypeName.StartsWith("L-"))
						{
							OtherBenefitsBoxL = OtherBenefitsBoxL.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
						}
						if (quebecReportingType.TypeName == ReportingType.Commissions)
						{
							CommissionsBoxM = CommissionsBoxM.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
						}
						if (quebecReportingType.TypeName == ReportingType.DeferredSalaryOrWages)
						{
							DeferredSalaryBoxQ = DeferredSalaryBoxQ.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
						}
						if (quebecReportingType.TypeName == ReportingType.IncomeReserveOrPremises)
						{
							IncomeSituatedOnAReserveBoxR = IncomeSituatedOnAReserveBoxR.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
						}
						if (quebecReportingType.TypeName == ReportingType.Tips)
						{
							TipsBoxS = TipsBoxS.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
						}
						if (quebecReportingType.TypeName == ReportingType.PhasedRetirement)
						{
							PhasedRetirementBoxU = PhasedRetirementBoxU.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
						}
						if (quebecReportingType.TypeName == ReportingType.MealsAndLodging)
						{
							MealsAndLodgingBoxV = MealsAndLodgingBoxV.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
						}
						if (quebecReportingType.TypeName == ReportingType.MotorVehicle)
						{
							MotorVehicleBoxW = MotorVehicleBoxW.GetValueOrDefault() + paymentEarning.Amount.GetValueOrDefault();
						}
						ProcessCodeCaseO(quebecReportingType);

						if (letterDashDigitRegex.IsMatch(quebecReportingType.TypeName) || threeDigitRegex.IsMatch(quebecReportingType.TypeName))
						{
							AddAdditionalInfoNode(quebecReportingType.TypeName, paymentEarning.Amount.GetValueOrDefault());
						}
						else if (codeCaseORegex.IsMatch(quebecReportingType.TypeName))
						{
							AddAdditionalInfoNode(string.Concat(codeCaseOPrefix, quebecReportingType.TypeName), paymentEarning.Amount.GetValueOrDefault());
						}
					}
				}
			}

			private void ProcessPaymentDeductionsContributions(List<PXResult<PRPaymentDeduct, PRDeductCode>> paymentDeductionsContributions,
				Dictionary<int, ReportingType> reportingTypes,
				Dictionary<int, ReportingType> qcReportingTypes)
			{
				foreach (PXResult<PRPaymentDeduct, PRDeductCode> record in paymentDeductionsContributions)
				{
					PRPaymentDeduct paymentDeduct = record;
					PRDeductCode deductCode = record;

					if (deductCode.DedQuebecReportTypeCAN > 0 &&
						qcReportingTypes.TryGetValue(deductCode.DedQuebecReportTypeCAN.Value, out ReportingType dedQuebecReportingType))
					{
						if (dedQuebecReportingType.TypeName == ReportingType.QuebecRPPContributions)
						{
							RPPContributionsBoxD = RPPContributionsBoxD.GetValueOrDefault() + paymentDeduct.DedAmount.GetValueOrDefault();
						}
						if (dedQuebecReportingType.TypeName == ReportingType.QuebecUnionDues)
						{
							UnionDuesBoxF = UnionDuesBoxF.GetValueOrDefault() + paymentDeduct.DedAmount.GetValueOrDefault();
						}
						if (dedQuebecReportingType.TypeName == ReportingType.CharitableDonationsAndGift)
						{
							CharitableDonationsBoxN = CharitableDonationsBoxN.GetValueOrDefault() + paymentDeduct.DedAmount.GetValueOrDefault();
						}

						if (letterDashDigitRegex.IsMatch(dedQuebecReportingType.TypeName) || threeDigitRegex.IsMatch(dedQuebecReportingType.TypeName))
						{
							AddAdditionalInfoNode(dedQuebecReportingType.TypeName, paymentDeduct.DedAmount.GetValueOrDefault());
						}
						else if (codeCaseORegex.IsMatch(dedQuebecReportingType.TypeName))
						{
							OtherIncomeBoxO = OtherIncomeBoxO.GetValueOrDefault() + paymentDeduct.DedAmount.GetValueOrDefault();
							AddAdditionalInfoNode(string.Concat(codeCaseOPrefix, dedQuebecReportingType.TypeName), paymentDeduct.DedAmount.GetValueOrDefault());
						}
					}

					if (deductCode.CntQuebecReportTypeCAN > 0 &&
						qcReportingTypes.TryGetValue(deductCode.CntQuebecReportTypeCAN.Value, out ReportingType cntQuebecReportType))
					{
						if (cntQuebecReportType.BenefitPaymentType == BenefitPaymentType.PaidInCash)
						{
							PensionableSalaryQPPBoxG = PensionableSalaryQPPBoxG.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							EligibleSalaryQPIPBoxI = EligibleSalaryQPIPBoxI.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							OtherBenefitsBoxL = OtherBenefitsBoxL.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}
						if (cntQuebecReportType.BenefitPaymentType == BenefitPaymentType.PaidInKind)
						{
							PensionableSalaryQPPBoxG = PensionableSalaryQPPBoxG.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							OtherBenefitsBoxL = OtherBenefitsBoxL.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}
						if (cntQuebecReportType.TypeName == ReportingType.GroupInsurancePlanContributions)
						{
							PrivateHealthServicesPlanBoxJ = PrivateHealthServicesPlanBoxJ.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}
						if (cntQuebecReportType.TypeName == ReportingType.TripsToRemoteArea)
						{
							RemoteAreaTripsBoxK = RemoteAreaTripsBoxK.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}
						if (cntQuebecReportType.TypeName.StartsWith("L-") || cntQuebecReportType.TypeName == "G-1")
						{
							if (cntQuebecReportType.TypeName == "L-3")
							{
								PensionableSalaryQPPBoxG = PensionableSalaryQPPBoxG.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
								EligibleSalaryQPIPBoxI = EligibleSalaryQPIPBoxI.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							}
							OtherBenefitsBoxL = OtherBenefitsBoxL.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}
						if (cntQuebecReportType.TypeName == ReportingType.Commissions)
						{
							CommissionsBoxM = CommissionsBoxM.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
						}
						if (cntQuebecReportType.TypeName == ReportingType.CharitableDonationsAndGift)
						{
							CharitableDonationsBoxN = CharitableDonationsBoxN.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
						}
						if (cntQuebecReportType.TypeName == ReportingType.LowInterestLoanToShareholder ||
							cntQuebecReportType.TypeName == ReportingType.TuitionFeesPaidInCash ||
							cntQuebecReportType.TypeName == ReportingType.TuitionFeesPaidInKind)
						{
							OtherIncomeBoxO = OtherIncomeBoxO.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
						}
						if (cntQuebecReportType.TypeName == ReportingType.MultiEmployerInsurance)
						{
							ContrToMultiEmployerInsPlanBoxP = ContrToMultiEmployerInsPlanBoxP.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}
						if (cntQuebecReportType.TypeName == ReportingType.DeferredSalaryOrWages)
						{
							DeferredSalaryBoxQ = DeferredSalaryBoxQ.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
						}
						if (cntQuebecReportType.TypeName == ReportingType.Tips)
						{
							TipsBoxS = TipsBoxS.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
						}
						if (cntQuebecReportType.TypeName == ReportingType.TipsAllocatedByEmployer)
						{
							TipsAllocatedByTheEmployerBoxT = TipsAllocatedByTheEmployerBoxT.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
						}
						if (cntQuebecReportType.TypeName == ReportingType.PhasedRetirement)
						{
							PhasedRetirementBoxU = PhasedRetirementBoxU.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
						}
						if (cntQuebecReportType.TypeName == ReportingType.MealsAndLodging)
						{
							MealsAndLodgingBoxV = MealsAndLodgingBoxV.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}
						if (cntQuebecReportType.TypeName == ReportingType.MotorVehicle)
						{
							MotorVehicleBoxW = MotorVehicleBoxW.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}

						if (cntQuebecReportType.TypeName == "BoxA")
						{
							AddBenefitToEmploymentIncome(paymentDeduct.CntAmount.GetValueOrDefault());
						}

						if (letterDashDigitRegex.IsMatch(cntQuebecReportType.TypeName) || threeDigitRegex.IsMatch(cntQuebecReportType.TypeName))
						{
							AddAdditionalInfoNode(cntQuebecReportType.TypeName, paymentDeduct.CntAmount.GetValueOrDefault());
						}
						else if (codeCaseORegex.IsMatch(cntQuebecReportType.TypeName))
						{
							OtherIncomeBoxO = OtherIncomeBoxO.GetValueOrDefault() + paymentDeduct.CntAmount.GetValueOrDefault();
							AddAdditionalInfoNode(string.Concat(codeCaseOPrefix, cntQuebecReportType.TypeName), paymentDeduct.CntAmount.GetValueOrDefault());
						}
					}
				}
			}

			private void ProcessCodeCaseO(ReportingType quebecReportingType)
			{
				if (quebecReportingType.TypeName.Length == 2 &&
					quebecReportingType.TypeName.StartsWith("C") &&
					quebecReportingType.TypeName.StartsWith("R"))
				{
					if (string.IsNullOrEmpty(CodeCaseO))
					{
						CodeCaseO = quebecReportingType.TypeName;
					}
					else if (CodeCaseO != quebecReportingType.TypeName)
					{
						CodeCaseO = "RZ";
					}
				}
			}

			private string GetFullName()
			{
				if (!string.IsNullOrWhiteSpace(EmployeeLastName) && !string.IsNullOrWhiteSpace(EmployeeFirstName))
				{
					return string.Format("{0} {1}", EmployeeLastName, EmployeeFirstName);
				}
				if (!string.IsNullOrWhiteSpace(EmployeeLastName))
				{
					return EmployeeLastName;
				}
				if (!string.IsNullOrWhiteSpace(EmployeeFirstName))
				{
					return EmployeeFirstName;
				}

				return string.Empty;
			}

			private string GetApartementHouseStreet(Address address)
			{
				string line1AndLine2 = GetAddressLine1AndLine2(address);

				if (!string.IsNullOrEmpty(line1AndLine2) && !string.IsNullOrWhiteSpace(address.AddressLine3))
				{
					return string.Format("{0}, {1}", line1AndLine2, address.AddressLine3);
				}
				if (!string.IsNullOrEmpty(line1AndLine2))
				{
					return line1AndLine2;
				}
				if (!string.IsNullOrWhiteSpace(address.AddressLine3))
				{
					return address.AddressLine3;
				}

				return string.Empty;
			}

			private string GetProvinceAndPostalCode(Address address)
			{
				string province = GetProvinceCode(address.State, address.CountryID);
				string postalCode = address.PostalCode;

				if (!string.IsNullOrEmpty(province) && !string.IsNullOrWhiteSpace(postalCode))
				{
					return string.Format("{0} {1}", province, postalCode);
				}
				if (!string.IsNullOrEmpty(province))
				{
					return province;
				}
				if (!string.IsNullOrWhiteSpace(postalCode))
				{
					return postalCode;
				}

				return string.Empty;
			}

			protected override string FormatSIN(string socialInsuranceNumber)
			{
				if (!string.IsNullOrWhiteSpace(socialInsuranceNumber) && socialInsuranceNumber.Length == 9)
				{
					string spaces = new string(' ', 9);
					return socialInsuranceNumber.Insert(6, spaces).Insert(3, spaces);
				}

				return socialInsuranceNumber;
			}

			public override Dictionary<string, decimal> GetOtherInfoSectionPdfFields()
			{
				return _AdditionalInformationBoxFields;
			}

			public override Dictionary<string, decimal> GetOtherInfoSectionXmlNodes()
			{
				return _AdditionalInformationBoxFields;
			}

			public void AddAdditionalInfoNode(string fieldName, decimal amount)
			{
				if (!_AdditionalInformationBoxFields.ContainsKey(fieldName))
				{
					_AdditionalInformationBoxFields[fieldName] = 0;
				}
				_AdditionalInformationBoxFields[fieldName] += amount;
			}

			public void AddBenefitToEmploymentIncome(decimal amount)
			{
				EmploymentIncomeBoxA += amount;
			}
		}

		private class RL1EmployerInfo
		{
			public string EmployerNameLine1 { get; private set; }

			public string EmployerAddressLine1 { get; private set; }
			public string EmployerAddressLine2 { get; private set; }
			public string EmployerCity { get; private set; }
			public string EmployerProvince { get; private set; }
			public string EmployerPostalCode { get; private set; }

			public string FileType = "RS";
			public string EmployerID { get; private set; }
			public string FileNumber { get; private set; }
			public string NEQ { get; private set; }
			public string TransmitterNumber { get; private set; }

			public RL1EmployerInfo(PRTaxFormGenerator graph, PRTaxFormBatch taxFormBatch)
			{
				BAccount businessAccount = SelectFrom<BAccountR>.Where<BAccountR.bAccountID.IsEqual<P.AsInt>>.View.Select(graph, taxFormBatch.OrgBAccountID);
				Address employerAddress = PXSelectorAttribute.Select<BAccountR.defAddressID>(graph.Caches[typeof(BAccountR)], businessAccount) as Address;
				PRTaxReportingAccount taxReportingAccount = PRTaxReportingAccount.PK.Find(graph, taxFormBatch.OrgBAccountID);

				EmployerNameLine1 = businessAccount.AcctCD;

				EmployerAddressLine1 = employerAddress.AddressLine1;
				EmployerAddressLine2 = employerAddress.AddressLine2;
				EmployerCity = employerAddress.City;
				EmployerProvince = GetProvinceCode(employerAddress.State, employerAddress.CountryID);
				EmployerPostalCode = employerAddress.PostalCode;

				if (taxReportingAccount != null)
				{
					EmployerID = taxReportingAccount.RL1IdentificationNumber;
					FileNumber = taxReportingAccount.RL1FileNumber;
					NEQ = taxReportingAccount.RL1QuebecEnterpriseNumber;
					TransmitterNumber = taxReportingAccount.RL1QuebecTransmitterNumber;
				}
			}
		}

		#endregion Helper Classes
	}

	public class TaxFormFile
	{
		public TaxFormFile(string fileType, string data)
		{
			FileType = fileType;
			Data = data;
		}

		public string FileType { get; private set; }
		public string Data { get; private set; }
	}

	public class TaxFormRequestParameters
	{
		public string FormName { get; private set; }
		public string[] FormFileTypes { get; private set; }
		public int Year { get; private set; }
		public int? OrgBAccountID { get; private set; }
		public int? EmployeeID { get; private set; }
		public bool IncludeUnreleasedPaychecks { get; private set; }
		public string ProvinceOfEmployment { get; private set; }
		public string ReportTypeCode { get; private set; }

		public TaxFormRequestParameters(string formName, string[] formFileTypes, int year, int? orgBAccountID, int? employeeID, bool includeUnreleasedPaychecks, string provinceOfEmployment = null, string reportTypeCode = TaxFormBatchType.Original)
		{
			FormName = formName;
			FormFileTypes = formFileTypes;
			Year = year;
			OrgBAccountID = orgBAccountID;
			EmployeeID = employeeID;
			IncludeUnreleasedPaychecks = includeUnreleasedPaychecks;
			ProvinceOfEmployment = provinceOfEmployment;
			ReportTypeCode = reportTypeCode;
		}
	}

	public class T4XmlNodeAttribute : Attribute
	{
		public string NodeName;
		public string BoxName;
		public bool Required;
	}
}
