using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.GL;


namespace PX.Objects.CA.BankStatementProtoHelpers
{
	public static class StatementsMatchingProto
	{
		public static string GetStatus(CATran tran)
		{
			if (tran.Posted == true)
			{
				if (tran.Released == true)
				{
					return GL.BatchStatus.Posted;
				}
				else
				{
					return GL.BatchStatus.Unposted;
				}
			}
			else if (tran.Released == true && tran.Posted != true)
			{
				return GL.BatchStatus.Released;
			}
			else if (tran.Hold == true)
			{
				return GL.BatchStatus.Hold;
			}
			else
			{
				return GL.BatchStatus.Balanced;
			}
		}

		public static void SetDocTypeList(PXCache cache, CABankTran Row)
		{
			CABankTran detail = Row;

			List<string> AllowedValues = new List<string>();
			List<string> AllowedLabels = new List<string>();

			if (detail.OrigModule == GL.BatchModule.AP)
			{
				if (detail.DocType == APDocType.Refund)
				{
					PXDefaultAttribute.SetDefault<CABankTranAdjustment.adjdDocType>(cache, APDocType.DebitAdj);
					PXStringListAttribute.SetList<CABankTranAdjustment.adjdDocType>(cache, null, new string[] { APDocType.DebitAdj, APDocType.Prepayment }, new string[] { AP.Messages.DebitAdj, AP.Messages.Prepayment });
				}
				else if (detail.DocType == APDocType.Prepayment)
				{
					PXDefaultAttribute.SetDefault<CABankTranAdjustment.adjdDocType>(cache, APDocType.Invoice);
					PXStringListAttribute.SetList<CABankTranAdjustment.adjdDocType>(cache, null, new string[] { APDocType.Invoice, APDocType.CreditAdj }, new string[] { AP.Messages.Invoice, AP.Messages.CreditAdj });
				}
				else if (detail.DocType == APDocType.Check)
				{
					PXDefaultAttribute.SetDefault<CABankTranAdjustment.adjdDocType>(cache, APDocType.Invoice);
					PXStringListAttribute.SetList<CABankTranAdjustment.adjdDocType>(cache, null,
						new string[] { APDocType.Invoice, APDocType.DebitAdj, APDocType.CreditAdj, APDocType.Prepayment, APDocType.PrepaymentInvoice },
						new string[] { AP.Messages.Invoice, AP.Messages.DebitAdj, AP.Messages.CreditAdj, AP.Messages.Prepayment, AP.Messages.PrepaymentInvoice });
				}
				else
				{
					PXDefaultAttribute.SetDefault<CABankTranAdjustment.adjdDocType>(cache, APDocType.Invoice);
					PXStringListAttribute.SetList<CABankTranAdjustment.adjdDocType>(cache, null, new string[] { APDocType.Invoice, APDocType.CreditAdj, APDocType.Prepayment }, new string[] { AP.Messages.Invoice, AP.Messages.CreditAdj, AP.Messages.Prepayment });
				}
			}
			else if (detail.OrigModule == GL.BatchModule.AR)
			{

				if (detail.DocType == ARDocType.Refund)
				{
					PXDefaultAttribute.SetDefault<CABankTranAdjustment.adjdDocType>(cache, ARDocType.CreditMemo);
					PXStringListAttribute.SetList<CABankTranAdjustment.adjdDocType>(cache, null,
						new string[] { ARDocType.CreditMemo, ARDocType.Payment, ARDocType.Prepayment, ARDocType.PrepaymentInvoice },
						new string[] { AR.Messages.CreditMemo, AR.Messages.Payment, AR.Messages.Prepayment, AR.Messages.PrepaymentInvoice });
				}
				else if (detail.DocType == ARDocType.Payment || detail.DocType == ARDocType.VoidPayment)
				{
					PXDefaultAttribute.SetDefault<CABankTranAdjustment.adjdDocType>(cache, ARDocType.Invoice);
					PXStringListAttribute.SetList<CABankTranAdjustment.adjdDocType>(cache, null,
						new string[] { ARDocType.Invoice, ARDocType.DebitMemo, ARDocType.CreditMemo, ARDocType.FinCharge, ARDocType.PrepaymentInvoice },
						new string[] { AR.Messages.Invoice, AR.Messages.DebitMemo, AR.Messages.CreditMemo, AR.Messages.FinCharge, AR.Messages.PrepaymentInvoice });
				}
				else
				{
					PXDefaultAttribute.SetDefault<CABankTranAdjustment.adjdDocType>(cache, ARDocType.Invoice);
					PXStringListAttribute.SetList<CABankTranAdjustment.adjdDocType>(cache, null,
						new string[] { ARDocType.Invoice, ARDocType.DebitMemo, ARDocType.FinCharge, ARDocType.PrepaymentInvoice },
						new string[] { AR.Messages.Invoice, AR.Messages.DebitMemo, AR.Messages.FinCharge, AR.Messages.PrepaymentInvoice });
				}
			}
		}

		public static void UpdateSourceDoc(PXGraph graph, CATran aTran, DateTime? clearDate)
		{
			aTran.Cleared = true;
			aTran.ClearDate = clearDate ?? aTran.TranDate;
			graph.Caches[typeof(CATran)].Update(aTran);

			switch (aTran.OrigModule)
			{
				case GL.BatchModule.AP:
					if (aTran.OrigTranType != GLTranType.GLEntry)
					{
						APPayment payment = PXSelect<APPayment, Where<APPayment.docType, Equal<Required<APPayment.docType>>,
											And<APPayment.refNbr, Equal<Required<APPayment.refNbr>>>>>.Select(graph, aTran.OrigTranType, aTran.OrigRefNbr);
						payment.ClearDate = aTran.ClearDate;
						payment.Cleared = aTran.Cleared;
						graph.Caches[typeof(APPayment)].Update(payment);
					}
					break;
				case GL.BatchModule.AR:
					if (aTran.OrigTranType != GLTranType.GLEntry)
					{
						ARPayment payment = PXSelect<ARPayment, Where<ARPayment.docType, Equal<Required<ARPayment.docType>>,
											And<ARPayment.refNbr, Equal<Required<ARPayment.refNbr>>>>>.Select(graph, aTran.OrigTranType, aTran.OrigRefNbr);
						payment.ClearDate = aTran.ClearDate;
						payment.Cleared = aTran.Cleared;
						graph.Caches[typeof(ARPayment)].Update(payment);
					}
					break;
				case GL.BatchModule.CA:
					{
						if (aTran.OrigTranType == CA.CATranType.CADeposit)
						{
							CATran notClearedTran = PXSelect<CATran, Where<CATran.origModule, Equal<Required<CATran.origModule>>,
																And<CATran.origTranType, Equal<Required<CATran.origTranType>>,
																And<CATran.origRefNbr, Equal<Required<CATran.origRefNbr>>,
																And<CATran.cleared, Equal<False>,
																And<CATran.tranID, NotEqual<Required<CATran.tranID>>>>>>>>.Select(graph, aTran.OrigModule, aTran.OrigTranType, aTran.OrigRefNbr, aTran.TranID);
							if (notClearedTran == null)
							{
								CADeposit payment = PXSelect<CADeposit, Where<CADeposit.tranType, Equal<Required<CADeposit.tranType>>,
											And<CADeposit.refNbr, Equal<Required<CADeposit.refNbr>>>>>.Select(graph, aTran.OrigTranType, aTran.OrigRefNbr);

								payment.ClearDate = aTran.ClearDate;
								payment.Cleared = aTran.Cleared;
								graph.Caches[typeof(CADeposit)].Update(payment);
							}
						}

						if (aTran.OrigTranType == CA.CATranType.CAAdjustment)
						{
							CATran notClearedTran = PXSelect<CATran, Where<CATran.origModule, Equal<Required<CATran.origModule>>,
																And<CATran.origTranType, Equal<Required<CATran.origTranType>>,
																And<CATran.origRefNbr, Equal<Required<CATran.origRefNbr>>,
																And<CATran.cleared, Equal<False>,
																And<CATran.tranID, NotEqual<Required<CATran.tranID>>>>>>>>.Select(graph, aTran.OrigModule, aTran.OrigTranType, aTran.OrigRefNbr, aTran.TranID);
							if (notClearedTran == null)
							{
								CAAdj payment = PXSelect<CAAdj, Where<CAAdj.adjTranType, Equal<Required<CAAdj.adjTranType>>,
												And<CAAdj.adjRefNbr, Equal<Required<CAAdj.adjRefNbr>>>>>.Select(graph, aTran.OrigTranType, aTran.OrigRefNbr);

								payment.ClearDate = aTran.ClearDate;
								payment.Cleared = aTran.Cleared;
								graph.Caches[typeof(CAAdj)].Update(payment);
							}
						}

						if (aTran.OrigTranType == CA.CATranType.CATransferIn || aTran.OrigTranType == CA.CATranType.CATransferOut)
						{
							CATransfer payment = PXSelect<CATransfer, Where<CATransfer.transferNbr, Equal<Required<CATransfer.transferNbr>>>>.Select(graph, aTran.OrigRefNbr);

							if (payment.TranIDIn == aTran.TranID)
							{
								payment.ClearDateIn = aTran.ClearDate;
								payment.ClearedIn = aTran.Cleared;
							}

							if (payment.TranIDOut == aTran.TranID)
							{
								payment.ClearDateOut = aTran.ClearDate;
								payment.ClearedOut = aTran.Cleared;
							}
							graph.Caches[typeof(CATransfer)].Update(payment);
						}
						if (aTran.OrigTranType == CA.CATranType.CATransferExp)
						{
							CAExpense expense = PXSelect<CAExpense, Where<CAExpense.cashTranID, Equal<Required<CATran.tranID>>, And<CAExpense.cleared, NotEqual<True>>>>.Select(graph, aTran.TranID);
							expense.Cleared = aTran.Cleared;
							expense.ClearDate = aTran.ClearDate;
							graph.Caches[typeof(CAExpense)].Update(expense);
						}
					}
					break;
			}
		}
	}
}
