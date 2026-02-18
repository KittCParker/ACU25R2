using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using System;
using PX.Objects.CM.Extensions;
using System.Collections.Generic;
using System.Linq;
using static PX.Objects.AR.ARPaymentEntry;

namespace PX.Objects.AR
{
	public abstract class CustomerDocsExtensionBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		public virtual PXResultset<ARInvoice> GetCustDocs(LoadOptions opts, ARPayment currentARPayment, ARSetup currentARSetup)
		{
			if (opts?.MaxDocs == 0 || currentARPayment == null) return new PXResultset<ARInvoice>();

			PXSelectBase<ARInvoice> cmd = new PXSelectReadonly2<ARInvoice,
				InnerJoin<CurrencyInfo, On<CurrencyInfo.curyInfoID, Equal<ARInvoice.curyInfoID>>,
				InnerJoin<Customer, On<Customer.bAccountID, Equal<ARInvoice.customerID>>,
				LeftJoin<ARTran, On<ARInvoice.paymentsByLinesAllowed, Equal<True>,
					And<ARTran.tranType, Equal<ARInvoice.docType>,
					And<ARTran.refNbr, Equal<ARInvoice.refNbr>,
					And<ARTran.curyTranBal, NotEqual<decimal0>>>>>,
				LeftJoin<ARAdjust, On<ARAdjust.adjdDocType, Equal<ARInvoice.docType>,
					And<ARAdjust.adjdRefNbr, Equal<ARInvoice.refNbr>,
					And<ARAdjust.released, NotEqual<True>,
					And<ARAdjust.voided, NotEqual<True>,
					And<Where<ARAdjust.adjgDocType, NotEqual<Required<ARRegister.docType>>,
						Or<ARAdjust.adjgRefNbr, NotEqual<Required<ARRegister.refNbr>>>>>>>>>,
				LeftJoin<ARAdjust2, On<ARAdjust2.adjgDocType, Equal<ARInvoice.docType>,
					And<ARAdjust2.adjgRefNbr, Equal<ARInvoice.refNbr>,
					And<ARAdjust2.released, NotEqual<True>,
					And<ARAdjust2.voided, NotEqual<True>>>>>>>>>>,
				Where<ARInvoice.docType.IsNotEqual<@P.AsString.ASCII>
					.And<ARInvoice.released.IsEqual<True>>
					.And<ARInvoice.openDoc.IsEqual<True>>
					.And<ARInvoice.hold.IsNotEqual<True>>
					.And<ARAdjust.adjgRefNbr.IsNull>
					.And<ARAdjust2.adjgRefNbr.IsNull>
					.And<ARInvoice.pendingPPD.IsNotEqual<True>>
					.And<ARInvoice.isUnderCorrection.IsNotEqual<True>>
					.And<ARInvoice.docType.IsNotEqual<ARDocType.prepaymentInvoice>
						.Or<ARInvoice.pendingPayment.IsEqual<True>>>
					.And<ARInvoice.paymentsByLinesAllowed.IsNotEqual<True>
						.Or<ARTran.refNbr.IsNotNull>>>,
					OrderBy<Asc<ARInvoice.dueDate, Asc<ARInvoice.refNbr, Asc<ARTran.refNbr>>>>>(Base);

			object[] parametrs = AddParametersFromOptions(opts, currentARPayment, cmd).ToArray();

			PXResultset<ARInvoice> custdocs = opts?.MaxDocs == null
				? cmd.Select(parametrs)
				: cmd.SelectWindowed(0, (int)opts.MaxDocs, parametrs);

			#region Sort
			custdocs.Sort(new Comparison<PXResult<ARInvoice>>((a, b) =>
			{
				return CompareCustDocs(currentARPayment, currentARSetup, opts,
					PXResult.Unwrap<ARInvoice>(a),
					PXResult.Unwrap<ARInvoice>(b),
					PXResult.Unwrap<ARTran>(a),
					PXResult.Unwrap<ARTran>(b));
			}));
			#endregion
			return custdocs;
		}

		public virtual int GetCustDocsCount(LoadOptions opts, ARPayment currentARPayment, ARSetup currentARSetup)
		{
			PXSelectBase<ARInvoice> cmd = new PXSelectJoinGroupBy<ARInvoice,
				InnerJoin<CurrencyInfo, On<CurrencyInfo.curyInfoID, Equal<ARInvoice.curyInfoID>>,
				InnerJoin<Customer, On<Customer.bAccountID, Equal<ARInvoice.customerID>>,
				LeftJoin<ARTran, On<ARInvoice.paymentsByLinesAllowed, Equal<True>,
					And<ARTran.tranType, Equal<ARInvoice.docType>,
					And<ARTran.refNbr, Equal<ARInvoice.refNbr>,
					And<ARTran.curyTranBal, NotEqual<decimal0>>>>>,
				LeftJoin<ARAdjust, On<ARAdjust.adjdDocType, Equal<ARInvoice.docType>,
					And<ARAdjust.adjdRefNbr, Equal<ARInvoice.refNbr>,
					And<ARAdjust.released, NotEqual<True>,
					And<ARAdjust.voided, NotEqual<True>,
					And<Where<ARAdjust.adjgDocType, NotEqual<Required<ARRegister.docType>>,
						Or<ARAdjust.adjgRefNbr, NotEqual<Required<ARRegister.refNbr>>>>>>>>>,
				LeftJoin<ARAdjust2, On<ARAdjust2.adjgDocType, Equal<ARInvoice.docType>,
					And<ARAdjust2.adjgRefNbr, Equal<ARInvoice.refNbr>,
					And<ARAdjust2.released, NotEqual<True>,
					And<ARAdjust2.voided, NotEqual<True>>>>>>>>>>,
				Where<ARInvoice.docType, NotEqual<Required<ARPayment.docType>>,
					And<ARInvoice.released, Equal<True>,
					And<ARInvoice.openDoc, Equal<True>,
					And<ARAdjust.adjgRefNbr, IsNull,
					And<ARAdjust2.adjgRefNbr, IsNull,
					And<ARInvoice.pendingPPD, NotEqual<True>,
					And<ARInvoice.isUnderCorrection, NotEqual<True>>>>>>>>,
				Aggregate<Count>>(Base);

			object[] parametrs = AddParametersFromOptions(opts, currentARPayment, cmd).ToArray();

			using (new PXFieldScope(cmd.View, typeof(ARInvoice.docType), typeof(ARInvoice.refNbr), typeof(ARTran.lineNbr)))
			{
				return cmd.Select(parametrs).RowCount ?? 0;
			}
		}

		public virtual IEnumerable<object> AddParametersFromOptions(LoadOptions opts, ARPayment currentARPayment, PXSelectBase<ARInvoice> cmd)
		{
			yield return currentARPayment.DocType;
			yield return currentARPayment.RefNbr;
			yield return currentARPayment.DocType;

			if (opts?.FromDate != null)
			{
				cmd.WhereAnd<Where<ARInvoice.docDate, GreaterEqual<Required<LoadOptions.fromDate>>>>();
				yield return opts.FromDate;
			}
			if (opts?.TillDate != null)
			{
				cmd.WhereAnd<Where<ARInvoice.docDate, LessEqual<Required<LoadOptions.tillDate>>>>();
				yield return opts.TillDate;
			}
			if (!string.IsNullOrEmpty(opts?.StartRefNbr))
			{
				cmd.WhereAnd<Where<ARInvoice.refNbr, GreaterEqual<Required<LoadOptions.startRefNbr>>>>();
				yield return opts.StartRefNbr;
			}
			if (!string.IsNullOrEmpty(opts?.EndRefNbr))
			{
				cmd.WhereAnd<Where<ARInvoice.refNbr, LessEqual<Required<LoadOptions.endRefNbr>>>>();
				yield return opts.EndRefNbr;
			}

			if (opts?.BranchID != null)
			{
				cmd.WhereAnd<Where<ARInvoice.branchID, Equal<Required<LoadOptions.branchID>>>>();
				yield return opts.BranchID;
			}
			else if (opts?.OrganizationID != null)
			{
				cmd.WhereAnd<Where<ARInvoice.branchID, In<Required<LoadOptions.branchID>>>>();
				int[] branchIDs = BranchMaint.GetChildBranches(Base, opts.OrganizationID).Select(o => o.BranchID.Value).ToArray();
				yield return branchIDs;
			}

			string loadChildDocs = opts == null ? LoadOptions.loadChildDocuments.None : opts.LoadChildDocuments;
			switch (loadChildDocs)
			{
				case LoadOptions.loadChildDocuments.IncludeCRM:
					cmd.WhereAnd<Where<ARInvoice.customerID, Equal<Required<ARRegister.customerID>>,
									Or<Customer.consolidatingBAccountID, Equal<Required<ARRegister.customerID>>>>>();
					break;
				case LoadOptions.loadChildDocuments.ExcludeCRM:
					cmd.WhereAnd<Where<ARInvoice.customerID, Equal<Required<ARRegister.customerID>>,
									Or<Customer.consolidatingBAccountID, Equal<Required<ARRegister.customerID>>,
										And<ARInvoice.docType, NotEqual<ARDocType.creditMemo>>>>>();
					break;
				default:
					cmd.WhereAnd<Where<ARInvoice.customerID, Equal<Required<ARRegister.customerID>>>>();
					break;
			}

			switch (loadChildDocs)
			{
				case LoadOptions.loadChildDocuments.IncludeCRM:
				case LoadOptions.loadChildDocuments.ExcludeCRM:
					yield return currentARPayment.CustomerID;
					yield return currentARPayment.CustomerID;
					break;
				default:
					yield return currentARPayment.CustomerID;
					break;
			}

			switch (currentARPayment.DocType)
			{
				case ARDocType.Payment:
					cmd.WhereAnd<Where<ARInvoice.docType, Equal<ARDocType.invoice>,
						Or<ARInvoice.docType, Equal<ARDocType.prepaymentInvoice>,
						Or<ARInvoice.docType, Equal<ARDocType.debitMemo>,
						Or<ARInvoice.docType, Equal<ARDocType.creditMemo>,
						Or<ARInvoice.docType, Equal<ARDocType.finCharge>>>>>>>();
					break;
				case ARDocType.Prepayment:
					cmd.WhereAnd<Where<ARInvoice.docType, Equal<ARDocType.invoice>,
						Or<ARInvoice.docType, Equal<ARDocType.prepaymentInvoice>,
						Or<ARInvoice.docType, Equal<ARDocType.creditMemo>,
						Or<ARInvoice.docType, Equal<ARDocType.debitMemo>,
						Or<ARInvoice.docType, Equal<ARDocType.finCharge>>>>>>>();
					break;
				case ARDocType.CreditMemo:
					cmd.WhereAnd<Where<ARInvoice.docType, Equal<ARDocType.invoice>,
						Or<ARInvoice.docType, Equal<ARDocType.debitMemo>,
						Or<ARInvoice.docType, Equal<ARDocType.finCharge>>>>>();
					break;
				default:
					cmd.WhereAnd<Where<True, Equal<False>>>();
					break;
			}

			if (!PXAccess.FeatureInstalled<FeaturesSet.interBranch>() && currentARPayment.BranchID != null)
			{
				cmd.WhereAnd<Where<ARInvoice.branchID, In<Required<ARInvoice.branchID>>>>();
				yield return GL.Helpers.BranchHelper.GetBranchesToApplyDocuments(Base, currentARPayment.BranchID);
			}
		}
	}
}
