using PX.Data;
using PX.Objects.CS;
using System;
using PX.Objects.CM.Extensions;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.AP
{
	public struct GetVendDocsParams
	{
		public String StartRefNbr;
		public String EndRefNbr;
		public DateTime? FromDate;
		public DateTime? TillDate;
	}

	public abstract class VendorDocsExtensionBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{

		protected virtual PXSelectBase<APInvoice> VendDocsQuery() =>
			new PXSelectReadonly2<APInvoice,
							InnerJoin<CurrencyInfo, On<CurrencyInfo.curyInfoID, Equal<APInvoice.curyInfoID>>,
							LeftJoin<APTran, On<APInvoice.paymentsByLinesAllowed, Equal<True>,
								And<APTran.tranType, Equal<APInvoice.docType>,
								And<APTran.refNbr, Equal<APInvoice.refNbr>,
								And<APTran.curyTranBal, NotEqual<decimal0>>>>>,
							LeftJoin<APAdjust, On<APAdjust.adjdDocType, Equal<APInvoice.docType>, And<APAdjust.adjdRefNbr, Equal<APInvoice.refNbr>, And<APAdjust.released, Equal<False>>>>,
							LeftJoin<APAdjust2, On<APAdjust2.adjgDocType, Equal<APInvoice.docType>, And<APAdjust2.adjgRefNbr, Equal<APInvoice.refNbr>, And<APAdjust2.released, Equal<False>, And<APAdjust2.voided, Equal<False>>>>>,
							// APPayment part of the prepayment request is created as soon as the prepayment request is paid.
							// Join the APPayment part to filter out such paid prepayment requests
							LeftJoin<APPayment, On<APPayment.docType, Equal<APInvoice.docType>, And<APPayment.refNbr, Equal<APInvoice.refNbr>, And<APPayment.docType, Equal<APDocType.prepayment>>>>>>>>>,
								Where<APInvoice.vendorID, Equal<Required<APPayment.vendorID>>,
								And<CurrencyInfo.baseCuryID, Equal<Required<CurrencyInfo.baseCuryID>>,
											And2<Where<APInvoice.released, Equal<True>, Or<APInvoice.prebooked, Equal<True>>>,
										And<APInvoice.openDoc, Equal<True>,
										And<APInvoice.hold, Equal<False>,
										And<APAdjust.adjgRefNbr, IsNull,
										And<APAdjust2.adjdRefNbr, IsNull,
										And<APInvoice.pendingPPD, NotEqual<True>,
										And<APPayment.refNbr, IsNull,
										And<Where<APInvoice.docDate, LessEqual<Required<APPayment.adjDate>>,
											And<APInvoice.tranPeriodID, LessEqual<Required<APPayment.tranPeriodID>>,
											Or<Required<APPayment.docType>, Equal<APDocType.check>, And<Required<APSetup.earlyChecks>, Equal<True>,
											Or<Required<APPayment.docType>, Equal<APDocType.voidCheck>, And<Required<APSetup.earlyChecks>, Equal<True>,
											Or<Required<APPayment.docType>, Equal<APDocType.prepayment>, And<Required<APSetup.earlyChecks>, Equal<True>>>>>>>>>>>>>>>>>>>,
							OrderBy<Asc<APInvoice.dueDate, Asc<APInvoice.refNbr, Asc<APTran.refNbr>>>>>(Base);

		public virtual PXResultset<APInvoice> GetVendDocs(APPayment currentAPPayment, APSetup currentAPSetup)
		{
			PXSelectBase<APInvoice> cmd = VendDocsQuery();

			AddFiters(currentAPPayment, cmd);

			string documentBranchBaseCuryId = PXAccess.GetBranch(currentAPPayment.BranchID).BaseCuryID;

			PXResultset<APInvoice, CurrencyInfo, APTran> venddocs = new PXResultset<APInvoice, CurrencyInfo, APTran>();
			foreach (PXResult<APInvoice, CurrencyInfo, APTran> rec in
				cmd.Select(currentAPPayment.VendorID,
					documentBranchBaseCuryId,
					currentAPPayment.AdjDate,
					currentAPPayment.AdjTranPeriodID,
					currentAPPayment.DocType,
					currentAPSetup.EarlyChecks,
					currentAPPayment.DocType,
					currentAPSetup.EarlyChecks,
					currentAPPayment.DocType,
					currentAPSetup.EarlyChecks
					))
			{
				venddocs.Add(rec);
			}

			venddocs.Sort((a, b) =>
			{
				return CompareVendorDocs(currentAPPayment,
					PXResult.Unwrap<APInvoice>(a),
					PXResult.Unwrap<APInvoice>(b),
					PXResult.Unwrap<APTran>(a),
					PXResult.Unwrap<APTran>(b));
			});

			return venddocs;
		}

		public virtual PXResultset<APInvoice> GetVendDocs(GetVendDocsParams loadParams, APPayment currentAPPayment, APSetup currentAPSetup)
		{
			PXSelectBase<APInvoice> cmd = VendDocsQuery();

			AddFiters(currentAPPayment, cmd);

			cmd.WhereAnd<Where<APInvoice.refNbr, GreaterEqual<Required<APInvoice.refNbr>>>>();
			cmd.WhereAnd<Where<APInvoice.refNbr, LessEqual<Required<APInvoice.refNbr>>>>();
			cmd.WhereAnd<Where<APInvoice.docDate, GreaterEqual<Required<APInvoice.docDate>>>>();
			cmd.WhereAnd<Where<APInvoice.docDate, LessEqual<Required<APInvoice.docDate>>>>();

			string documentBranchBaseCuryId = PXAccess.GetBranch(currentAPPayment.BranchID).BaseCuryID;

			PXResultset<APInvoice, CurrencyInfo, APTran> venddocs = new PXResultset<APInvoice, CurrencyInfo, APTran>();
			foreach (PXResult<APInvoice, CurrencyInfo, APTran> rec in
			  cmd.Select(currentAPPayment.VendorID,
				documentBranchBaseCuryId,
				currentAPPayment.AdjDate,
				currentAPPayment.AdjTranPeriodID,
				currentAPPayment.DocType,
				currentAPSetup.EarlyChecks,
				currentAPPayment.DocType,
				currentAPSetup.EarlyChecks,
				currentAPPayment.DocType,
				currentAPSetup.EarlyChecks,
				loadParams.StartRefNbr,
				loadParams.EndRefNbr,
				loadParams.FromDate,
				loadParams.TillDate
				))
			{
				venddocs.Add(rec);
			}

			venddocs.Sort((a, b) =>
			{
				return CompareVendorDocs(currentAPPayment,
					PXResult.Unwrap<APInvoice>(a),
					PXResult.Unwrap<APInvoice>(b),
					PXResult.Unwrap<APTran>(a),
					PXResult.Unwrap<APTran>(b));
			});
			return venddocs;
		}

		public virtual void AddFiters(APPayment currentAPPayment, PXSelectBase<APInvoice> cmd)
		{
			switch (currentAPPayment.DocType)
			{
				case APDocType.Refund:
					cmd.WhereAnd<Where<APInvoice.docType, Equal<APDocType.debitAdj>>>();
					break;
				case APDocType.Prepayment:
					cmd.WhereAnd<Where<
						APInvoice.docType.IsEqual<APDocType.invoice>
						.Or<APInvoice.docType.IsEqual<APDocType.creditAdj>>
						.Or<APInvoice.docType.IsEqual<APDocType.prepaymentInvoice>.And<APInvoice.pendingPayment.IsEqual<True>>>
						>>();
					break;
				case APDocType.Check:
					cmd.WhereAnd<Where<
						APInvoice.docType.IsEqual<APDocType.invoice>
						.Or<APInvoice.docType.IsEqual<APDocType.debitAdj>>
						.Or<APInvoice.docType.IsEqual<APDocType.creditAdj>>
						.Or<APInvoice.docType.IsEqual<APDocType.prepayment>>
						.Or<APInvoice.docType.IsEqual<APDocType.prepaymentInvoice>.And<APInvoice.pendingPayment.IsEqual<True>>>
						>>();
					break;
				default:
					cmd.WhereAnd<Where<True, Equal<False>>>();
					break;
			}
		}

		public virtual int CompareVendorDocs(
			APPayment currentAPPayment,
			APInvoice aInvoice, APInvoice bInvoice,
			APTran aTran, APTran bTran)
		{
			int aSortOrder = 0;
			int bSortOrder = 0;

			if (currentAPPayment.CuryOrigDocAmt > 0m)
			{
				aSortOrder += aInvoice.DocType == APDocType.DebitAdj ? 0 : 10000;
				bSortOrder += bInvoice.DocType == APDocType.DebitAdj ? 0 : 10000;
			}
			else
			{
				aSortOrder += aInvoice.DocType == APDocType.DebitAdj ? 10000 : 0;
				bSortOrder += bInvoice.DocType == APDocType.DebitAdj ? 10000 : 0;
			}

			DateTime aDueDate = aInvoice.DueDate ?? DateTime.MinValue;
			DateTime bDueDate = bInvoice.DueDate ?? DateTime.MinValue;

			object aObj;
			object bObj;

			aSortOrder += (1 + aDueDate.CompareTo(bDueDate)) / 2 * 1000;
			bSortOrder += (1 - aDueDate.CompareTo(bDueDate)) / 2 * 1000;

			aObj = aInvoice.RefNbr;
			bObj = bInvoice.RefNbr;
			aSortOrder += (1 + ((IComparable)aObj).CompareTo(bObj)) / 2 * 100;
			bSortOrder += (1 - ((IComparable)aObj).CompareTo(bObj)) / 2 * 100;

			if (currentAPPayment.CuryOrigDocAmt <= 0m
				&& aInvoice.PaymentsByLinesAllowed == true
				&& aInvoice.DocType == bInvoice.DocType
				&& aInvoice.RefNbr == bInvoice.RefNbr
				&& aInvoice.SignBalance != null
				&& aInvoice.SignBalance != 0m)
			{
				aObj = aTran.CuryTranAmt ?? 0;
				bObj = bTran.CuryTranAmt ?? 0;

				if (aInvoice.SignBalance == 1m)
				{
					aSortOrder += (1 - ((IComparable)aObj).CompareTo(bObj)) / 2 * 10;
					bSortOrder += (1 + ((IComparable)aObj).CompareTo(bObj)) / 2 * 10;
				}
				else
				{
					aSortOrder += (1 + ((IComparable)aObj).CompareTo(bObj)) / 2 * 10;
					bSortOrder += (1 - ((IComparable)aObj).CompareTo(bObj)) / 2 * 10;
				}
			}

			aObj = aTran.LineNbr ?? 0;
			bObj = bTran.LineNbr ?? 0;
			aSortOrder += (1 + ((IComparable)aObj).CompareTo(bObj)) / 2;
			bSortOrder += (1 - ((IComparable)aObj).CompareTo(bObj)) / 2;
			return aSortOrder.CompareTo(bSortOrder);
		}
	}
}
