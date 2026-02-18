using PX.Common;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.PO;
using PX.Objects.TX;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public class ProjectBalanceAPDatasourceExt : ProjectAPHistoryBase<ProjectBalanceValidationProcess>
	{
		private Dictionary<string, Tuple<APRegister, List<PXResult<APTran>>>> invoices;
		Dictionary<string, Tuple<long, long>> tranCuryInfo;
		private bool processing;
		private PMProject project;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectDataCollection>();
		}

		[PXOverride]
		public virtual void RecalculateProjectAPHistory(PMProject project, Action<PMProject> baseMethod)
		{
			processing = true;

			try
			{
				this.RecalculateProjectAPHistoryProc(project);
			}
			finally
			{
				processing = false;
			}

			ClearTaxes();
		}

		private void RecalculateProjectAPHistoryProc(PMProject project)
		{
			this.project = project;
			this.tranCuryInfo = new Dictionary<string, Tuple<long, long>>();
			this.invoices = new Dictionary<string, Tuple<APRegister, List<PXResult<APTran>>>>();

			//preselect curryInfos from PMTrans
			var selectProjectTran = new PXSelectGroupBy<PMTran,
					Where<PMTran.projectID, Equal<Required<PMTran.projectID>>,
					And<PMTran.released, Equal<True>,
					And<PMTran.tranType, Equal<BatchModule.moduleAP>,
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

			// POOrders:

			var selectPOOrders = new PXSelectReadonly2<POOrder,
				InnerJoin<POLine,
					On<POLine.orderNbr, Equal<POOrder.orderNbr>,
					And<POLine.orderType, Equal<POOrder.orderType>>>>,
				Where<POLine.projectID, Equal<Required<POLine.projectID>>,
					And<POOrder.hold, Equal<False>,
					And<POOrder.cancelled, Equal<False>,
					And<POOrder.approved, Equal<True>>>>>>(Base);

			List<PXResult<POOrder>> pOLines = selectPOOrders.Select(project.ProjectID).ToList();

			foreach (var line in pOLines)
			{
				POOrder pOOrder = PXResult.Unwrap<POOrder>(line);
				POLine pOline = PXResult.Unwrap<POLine>(line);
				ProcessPOLine(pOOrder, pOline);
			}

			// ChangeOrders:

			var selectChangeOrders = new PXSelectReadonly2<PMChangeOrderLine,
				InnerJoin<PMChangeOrder, On<PMChangeOrder.refNbr, Equal<PMChangeOrderLine.refNbr>>,
				InnerJoin<POLine,
					On<POLine.orderNbr, Equal<PMChangeOrderLine.pOOrderNbr>,
					And<POLine.orderType, Equal<PMChangeOrderLine.pOOrderType>,
					And<POLine.lineNbr, Equal<PMChangeOrderLine.pOLineNbr>>>>,
				InnerJoin<POOrder,
					On<POLine.orderNbr, Equal<POOrder.orderNbr>,
					And<POLine.orderType, Equal<POOrder.orderType>>>>>>,
				Where<PMChangeOrderLine.projectID, Equal<Required<PMChangeOrderLine.projectID>>,
				And<PMChangeOrder.released, Equal<True>>>>(Base);

			List<PXResult<PMChangeOrderLine>> cOLines = selectChangeOrders.Select(project.ProjectID).ToList();


			foreach (var line in selectChangeOrders.Select(project.ProjectID))
			{
				PMChangeOrder changeOrder = PXResult.Unwrap<PMChangeOrder>(line);
				PMChangeOrderLine changeOrderLine = PXResult.Unwrap<PMChangeOrderLine>(line);
				POLine pOline = PXResult.Unwrap<POLine>(line);
				POOrder pOOrder = PXResult.Unwrap<POOrder>(line);

				ProcessChangeOrderLine(changeOrder, changeOrderLine);

				pOline.OrderQty = -changeOrderLine.Qty;
				pOline.CuryLineAmt = -changeOrderLine.Amount;
				pOline.CuryRetainageAmt = -changeOrderLine.RetainageAmt;
				ProcessPOLine(pOOrder, pOline);
			}

			taxes = new Dictionary<string, TaxData>();

			//Invoices:

			var selectInvoices = new PXSelectReadonly2<APTran,
				InnerJoin<APRegister, On<APRegister.docType, Equal<APTran.tranType>,
				And<APRegister.refNbr, Equal<APTran.refNbr>>>,
				LeftJoin<APTax,
					On<APTax.tranType, Equal<APTran.tranType>,
					And<APTax.refNbr, Equal<APTran.refNbr>,
					And<APTax.lineNbr, Equal<APTran.lineNbr>>>>,
				LeftJoin<Tax,
					On<Tax.taxID, Equal<APTax.taxID>>,
				LeftJoin<TaxTran,
					On<TaxTran.module, Equal<BatchModule.moduleAP>,
					And<TaxTran.tranType, Equal<APTax.tranType>,
					And<TaxTran.refNbr, Equal<APTax.refNbr>,
					And<TaxTran.taxID, Equal<APTax.taxID>>>>>>>>>,
				Where<APTran.projectID, Equal<Required<APTran.projectID>>,
				And<APRegister.isRetainageDocument, Equal<False>,
				And<APRegister.docType, NotIn<Required<APRegister.docType>>,
				And<APTran.released, Equal<True>>>>>>(Base);

			IEqualityComparer<APTran> tranComparer = new FieldSubsetEqualityComparer<APTran>(
				selectInvoices.Cache,
				typeof(APTran.tranType),
				typeof(APTran.refNbr));

			var excludedDocTypes = GetExcludedDocTypes();

			List<PXResult<APTran>> docLines = selectInvoices
				.Select(project.ProjectID, excludedDocTypes)
				.ToList();

			var groups = docLines.AsEnumerable().GroupBy(row => (APTran)row, tranComparer);

			foreach (var group in groups)
			{
				APTran n = group.Key;
				APRegister doc = PXResult.Unwrap<APRegister>(group.First());

				var list = group.ToList();
				ReleaseInvoiceDocument(doc, list);
				invoices.Add(GetDocKey(doc.DocType, doc.RefNbr), new Tuple<APRegister, List<PXResult<APTran>>>(doc, list));
			}

			//Retainage Invoices:

			var selectRetainageInvoices = new PXSelectReadonly2<APTran,
				InnerJoin<APRegister, On<APRegister.docType, Equal<APTran.tranType>,
				And<APRegister.refNbr, Equal<APTran.refNbr>>>,
				LeftJoin<APTax,
					On<APTax.tranType, Equal<APTran.tranType>,
					And<APTax.refNbr, Equal<APTran.refNbr>,
					And<APTax.lineNbr, Equal<APTran.lineNbr>>>>,
				LeftJoin<Tax,
					On<Tax.taxID, Equal<APTax.taxID>>,
				LeftJoin<TaxTran,
					On<TaxTran.module, Equal<BatchModule.moduleAP>,
					And<TaxTran.tranType, Equal<APTax.tranType>,
					And<TaxTran.refNbr, Equal<APTax.refNbr>,
					And<TaxTran.taxID, Equal<APTax.taxID>>>>>>>>>,
				Where<APTran.projectID, Equal<Required<APTran.projectID>>,
				And<APRegister.isRetainageDocument, Equal<True>,
				And<APTran.released, Equal<True>>>>>(Base);

			List<PXResult<APTran>> retDocLines = selectRetainageInvoices.Select(project.ProjectID).ToList();

			var retGroups = retDocLines.AsEnumerable().GroupBy(row => (APTran)row, tranComparer);

			foreach (var group in retGroups)
			{
				APTran n = group.Key;
				APRegister doc = PXResult.Unwrap<APRegister>(group.First());

				var list = group.ToList();

				var origDoc = invoices[GetDocKey(doc.OrigDocType, doc.OrigRefNbr)];

				ReleaseRetainageDocument(doc, list, origDoc.Item1, origDoc.Item2);
			}

			//Payments:
			var selectAdjustments = new PXSelectReadonly2<APAdjust,
			InnerJoin<APInvoice,
				On<APInvoice.docType, Equal<APAdjust.adjdDocType>,
				And<APInvoice.refNbr, Equal<APAdjust.adjdRefNbr>>>,
			InnerJoin<APRegister,
				On<APRegister.docType, Equal<APAdjust.adjgDocType>,
				And<APRegister.refNbr, Equal<APAdjust.adjgRefNbr>>>,
			LeftJoin<APTran, On<APInvoice.paymentsByLinesAllowed, Equal<True>,
				And<APTran.tranType, Equal<APAdjust.adjdDocType>,
				And<APTran.refNbr, Equal<APAdjust.adjdRefNbr>,
				And<APTran.lineNbr, Equal<APAdjust.adjdLineNbr>>>>>,
			LeftJoin<APTran2, On<APInvoice.paymentsByLinesAllowed, Equal<False>,
				And<APTran2.tranType, Equal<APAdjust.adjdDocType>,
				And<APTran2.refNbr, Equal<APAdjust.adjdRefNbr>>>>>>>>,
			Where<APAdjust.released, Equal<True>,
				And<APRegister.docType, NotIn<Required<APRegister.docType>>,
				And<Where<APTran.projectID, Equal<Required<APTran.projectID>>,
					Or<APTran2.projectID, Equal<Required<APTran2.projectID>>>>>>>,
			OrderBy<
				Asc<APAdjust.adjdDocType,
				Asc<APAdjust.adjdRefNbr,
				Asc<APAdjust.adjdLineNbr>>>>>(Base);

			IEqualityComparer<APAdjust> adjustComparer = new FieldSubsetEqualityComparer<APAdjust>(
				selectAdjustments.Cache,
				typeof(APAdjust.adjgDocType),
				typeof(APAdjust.adjgRefNbr),
				typeof(APAdjust.adjNbr),
				typeof(APAdjust.adjdDocType),
				typeof(APAdjust.adjdRefNbr),
				typeof(APAdjust.adjdLineNbr));

			List<PXResult<APAdjust>> adjLines = selectAdjustments
				.Select(excludedDocTypes, project.ProjectID, project.ProjectID)
				.ToList();

			var adjGroups = adjLines.AsEnumerable().GroupBy(row => (APAdjust)row, adjustComparer);

			foreach (var group in adjGroups)
			{
				APAdjust adj = group.Key;
				APInvoice doc = PXResult.Unwrap<APInvoice>(group.First());
				APRegister pmt = PXResult.Unwrap<APRegister>(group.First());
				APTran tran = PXResult.Unwrap<APTran>(group.First());

				ProcessAdjustment(tran, adj, doc, pmt, project.ProjectID);
			}

		}

		protected override void ClearTaxes()
		{
			if (!processing)
			{
				base.ClearTaxes();
			}
		}
				
		protected override CuryData GetCurrencyInfo(APRegister doc, PMProject project)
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
				return base.GetCurrencyInfo(doc, project);
			}
		}

		private string GetDocKey(string docType, string refNbr)
		{
			return string.Format("{0}.{1}", docType, refNbr);
		}
	}
}
