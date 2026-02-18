using PX.Common;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.TX;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public class ProjectBalanceARDatasourceExt : ProjectARHistoryBase<ProjectBalanceValidationProcess>
	{
		private Dictionary<string, Tuple<ARRegister, List<PXResult<ARTran>>>> invoices;
		Dictionary<string, Tuple<long, long>> tranCuryInfo;
		private PMProject project;
		private bool processing;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectDataCollection>();
		}

		[PXOverride]
		public virtual void RecalculateProjectARHistory(PMProject project, Action<PMProject> baseMethod)
		{
			processing = true;

			try
			{
				this.RecalculateProjectARHistoryProc(project);
			}
			finally
			{
				processing = false;
			}

			ClearTaxes();
		}

		private void RecalculateProjectARHistoryProc(PMProject project)
		{
			this.project = project;
			this.tranCuryInfo = new Dictionary<string, Tuple<long, long>>();
			this.invoices = new Dictionary<string, Tuple<ARRegister, List<PXResult<ARTran>>>>();

			//preselect curryInfos from PMTrans
			var selectProjectTran = new PXSelectGroupBy<PMTran,
					Where<PMTran.projectID, Equal<Required<PMTran.projectID>>,
					And<PMTran.released, Equal<True>,
					And<PMTran.tranType, Equal<BatchModule.moduleAR>,
					And<PMTran.projectCuryID, IsNotNull,
					And<PMTran.baseCuryInfoID, IsNotNull>>>>>,
					Aggregate<GroupBy<PMTran.origModule,
					GroupBy<PMTran.origTranType,
					GroupBy<PMTran.origRefNbr,
					Max<PMTran.projectCuryInfoID,
					Max<PMTran.baseCuryInfoID>>>>>>>(Base);

			using (new PXFieldScope(selectProjectTran.View
			, typeof(PMTran.tranID)
			, typeof(PMTran.tranType)
			, typeof(PMTran.projectID)
			, typeof(PMTran.released)
			, typeof(PMTran.origModule)
			, typeof(PMTran.origTranType)
			, typeof(PMTran.origRefNbr)
			, typeof(PMTran.projectCuryInfoID)
			, typeof(PMTran.baseCuryInfoID)))
			{
				foreach (PMTran tran in selectProjectTran.Select(project.ContractID))
				{
					string key = GetDocKey(tran.OrigTranType, tran.OrigRefNbr);
					tranCuryInfo.Add(key, new Tuple<long, long>(tran.ProjectCuryInfoID.Value, tran.BaseCuryInfoID.Value));
				}
			}


			//Invoices:

			var selectInvoices = new PXSelectReadonly2<ARTran,
				InnerJoin<ARRegister, On<ARRegister.docType, Equal<ARTran.tranType>,
				And<ARRegister.refNbr, Equal<ARTran.refNbr>>>,
				LeftJoin<ARTax,
					On<ARTax.tranType, Equal<ARTran.tranType>,
					And<ARTax.refNbr, Equal<ARTran.refNbr>,
					And<ARTax.lineNbr, Equal<ARTran.lineNbr>>>>,
				LeftJoin<Tax,
					On<Tax.taxID, Equal<ARTax.taxID>>,
				LeftJoin<TaxTran,
					On<TaxTran.module, Equal<BatchModule.moduleAR>,
					And<TaxTran.tranType, Equal<ARTax.tranType>,
					And<TaxTran.refNbr, Equal<ARTax.refNbr>,
					And<TaxTran.taxID, Equal<ARTax.taxID>>>>>>>>>,
				Where<ARTran.projectID, Equal<Required<ARTran.projectID>>,
				And<ARRegister.isRetainageDocument, Equal<False>,
				And<ARRegister.docType, NotIn<Required<ARRegister.docType>>,
				And<ARTran.released, Equal<True>>>>>>(Base);

			IEqualityComparer<ARTran> tranComparer = new FieldSubsetEqualityComparer<ARTran>(
				selectInvoices.Cache,
				typeof(ARTran.tranType),
				typeof(ARTran.refNbr));

			var excludedDocTypes = GetExcludedDocTypes();

			List<PXResult<ARTran>> docLines = selectInvoices
				.Select(project.ProjectID, excludedDocTypes)
				.ToList();

			var groups = docLines.AsEnumerable().GroupBy(row => (ARTran)row, tranComparer);

			foreach (var group in groups)
			{
				ARTran n = group.Key;
				ARRegister doc = PXResult.Unwrap<ARRegister>(group.First());

				var list = group.ToList();
				ReleaseInvoiceDocument(doc, list);
				invoices.Add(GetDocKey(doc.DocType, doc.RefNbr), new Tuple<ARRegister, List<PXResult<ARTran>>>(doc, list));
			}

			//Retainage Invoices:
			
			var selectRetainageInvoices = new PXSelectReadonly2<ARTran,
				InnerJoin<ARInvoice, On<ARInvoice.docType, Equal<ARTran.tranType>,
				And<ARInvoice.refNbr, Equal<ARTran.refNbr>>>,
				LeftJoin<ARTax,
					On<ARTax.tranType, Equal<ARTran.tranType>,
					And<ARTax.refNbr, Equal<ARTran.refNbr>,
					And<ARTax.lineNbr, Equal<ARTran.lineNbr>>>>,
				LeftJoin<Tax,
					On<Tax.taxID, Equal<ARTax.taxID>>,
				LeftJoin<TaxTran,
					On<TaxTran.module, Equal<BatchModule.moduleAR>,
					And<TaxTran.tranType, Equal<ARTax.tranType>,
					And<TaxTran.refNbr, Equal<ARTax.refNbr>,
					And<TaxTran.taxID, Equal<ARTax.taxID>>>>>>>>>,
				Where<ARInvoice.projectID, Equal<Required<ARTran.projectID>>,
				And<ARInvoice.isRetainageDocument, Equal<True>,
				And<ARTran.released, Equal<True>>>>>(Base);

			List<PXResult<ARTran>> retDocLines = selectRetainageInvoices.Select(project.ProjectID).ToList();

			IEqualityComparer<ARTran> retainageTranComparer = new FieldSubsetEqualityComparer<ARTran>(
				this.Base.Caches[typeof(ARTran)],
				typeof(ARTran.tranType),
				typeof(ARTran.refNbr),
				typeof(ARTran.origRefNbr));

			var retGroups = retDocLines.AsEnumerable().GroupBy(row => (ARTran)row, tranComparer);
			var retGroupsByOrigDoc = retDocLines.AsEnumerable().GroupBy(row => (ARTran)row, retainageTranComparer);

			foreach (var group in retGroups)
			{
				ARTran n = group.Key;
				ARRegister doc = PXResult.Unwrap<ARInvoice>(group.First());

				var list = group.ToList();
				invoices.Add(GetDocKey(doc.DocType, doc.RefNbr), new Tuple<ARRegister, List<PXResult<ARTran>>>(doc, list));
			}

			foreach (var group in retGroupsByOrigDoc)
			{
				ARTran n = group.Key;
				ARRegister doc = PXResult.Unwrap<ARInvoice>(group.First());

				var list = group.ToList();
				var origDoc = invoices[GetDocKey(n.OrigDocType, n.OrigRefNbr)];
				ReleaseRetainageDocument(doc, list, origDoc.Item1, origDoc.Item2);
			}

			//Payments:
			var selectAdjustments = new PXSelectReadonly2<ARAdjust,
			InnerJoin<ARInvoice,
				On<ARInvoice.docType, Equal<ARAdjust.adjdDocType>,
				And<ARInvoice.refNbr, Equal<ARAdjust.adjdRefNbr>>>,
			InnerJoin<ARRegister,
				On<ARRegister.docType, Equal<ARAdjust.adjgDocType>,
				And<ARRegister.refNbr, Equal<ARAdjust.adjgRefNbr>>>,
			LeftJoin<ARTran, On<ARInvoice.paymentsByLinesAllowed, Equal<True>,
				And<ARTran.tranType, Equal<ARAdjust.adjdDocType>,
				And<ARTran.refNbr, Equal<ARAdjust.adjdRefNbr>,
				And<ARTran.lineNbr, Equal<ARAdjust.adjdLineNbr>>>>>>>>,
			Where<ARAdjust.released, Equal<True>,
			And<ARRegister.docType, NotIn<Required<ARRegister.docType>>,
			And<ARInvoice.projectID, Equal<Required<ARInvoice.projectID>>>>>,
			OrderBy<
				Asc<ARAdjust.adjdDocType,
				Asc<ARAdjust.adjdRefNbr,
				Asc<ARAdjust.adjdLineNbr>>>>>(Base);

			foreach (PXResult<ARAdjust, ARInvoice, ARRegister, ARTran> res in selectAdjustments.Select(excludedDocTypes, project.ProjectID))
			{
				ARAdjust adj = res;
				ARInvoice doc = res;
				ARRegister pmt = res;
				ARTran tran = res;
				ProcessAdjustment(tran, adj, doc, pmt);
			}
		}

		protected override void ClearTaxes()
		{
			if (!processing)
			{
				base.ClearTaxes();
			}
		}

		protected override List<PXResult<ARTran>> GetInvoiceLines(string docType, string refNbr, int? lineNbr)
		{
			if (lineNbr == null || lineNbr == 0)
			{
				var invoice = invoices[GetDocKey(docType, refNbr)];
				return invoice.Item2.ToList();
			}
			else
			{
				var invoice = invoices[GetDocKey(docType, refNbr)];
				return invoice.Item2.ToList().Where(t => ((ARTran)t).LineNbr == lineNbr).ToList();
			}
		}

		protected override CuryData GetCurrencyInfo(ARRegister doc, PMProject _p)
		{
			string key = GetDocKey(doc.DocType, doc.RefNbr);

			Tuple<long, long> curyInfos;

			if (this.tranCuryInfo.TryGetValue(key, out curyInfos))
			{
				Branch branch = Branch.PK.Find(Base, doc.BranchID);

				CuryData data = new CuryData();
				data.ProjectCuryInfoID = curyInfos.Item1;
				data.BaseCuryInfoID = curyInfos.Item2;
				data.Project = this.project;
				data.DocCuryID = doc.CuryID;
				data.BaseCuryID = branch?.BaseCuryID ?? this.Base.Accessinfo.BaseCuryID;

				return data;
			}
			else
			{
				return base.GetCurrencyInfo(doc, this.project);
			}
		}

		private string GetDocKey(string docType, string refNbr)
		{
			return string.Format("{0}.{1}", docType, refNbr);
		}
	}
}
