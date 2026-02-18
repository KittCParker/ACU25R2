using PX.Common;
using PX.Data;
using PX.Objects.AR.Repositories;
using PX.Objects.CA;
using PX.Objects.Common.Extensions;

using System;

namespace PX.Objects.AR
{
	public class PaymentReceiptReportFunctions
	{
		public class TransactionData
		{
			public DateTime? StartTime { get; set; }
			public string AuthNumber { get; set; }
			public decimal? Amount { get; set; }
			public string TranType { get; set; }
			public string TranStatus { get; set; }
			public string CuryID { get; set; }
			public string CardNumber { get;set; }
		}

		public string GetPaymentType(string paymentMethodType, string docType, string tranType)
		{
			var ret = string.Empty;

			if (string.IsNullOrEmpty(paymentMethodType)) return ret;

			var listAttr = new ARDocType.PrintListAttribute();
			if (listAttr.ValueLabelDic.ContainsKey(docType))
			{
				ret = listAttr.ValueLabelDic[docType];
			}

			if (docType == ARDocType.CashSale
				&& paymentMethodType.IsIn(PaymentMethodType.CreditCard, PaymentMethodType.POSTerminal, PaymentMethodType.EFT))
			{
				ret = listAttr.ValueLabelDic[ARDocType.Payment];
			}

			if (docType.IsIn(ARDocType.VoidPayment, ARDocType.CashReturn) && tranType == CCTranTypeCode.Credit)
			{
				ret = listAttr.ValueLabelDic[ARDocType.Refund];
			}

			if (docType.IsIn(ARDocType.CashSale, ARDocType.CashReturn) && tranType.IsIn(CCTranTypeCode.VoidTran, CCTranTypeCode.Rejection))
			{
				ret = listAttr.ValueLabelDic[ARDocType.VoidPayment];
			}

			if (ret != string.Empty)
			{
				ret = PXMessages.LocalizeNoPrefix(ret);
			}

			return ret;
		}

		public TransactionData GetTransactionData(int? actualTranId)
		{
			var ret = new TransactionData();
			if (actualTranId != null)
			{
				var pmtProcessing = new CCPaymentProcessing.CCPaymentProcessing();
				var graph = pmtProcessing.Repository.Graph;
				ExternalTransaction extTran = PXSelect<ExternalTransaction,
					Where<ExternalTransaction.transactionID, Equal<Required<ExternalTransaction.transactionID>>>>.Select(graph, actualTranId);
				if (extTran != null)
				{
					var procTran = GetSuccessfulCCProcTran(pmtProcessing, extTran);

					if (procTran == null && extTran.ParentTranID != null)
					{
						extTran = PXSelect<ExternalTransaction,
							Where<ExternalTransaction.transactionID, Equal<Required<ExternalTransaction.transactionID>>>>.Select(graph, extTran.ParentTranID);
						if (extTran != null && extTran.ProcStatus == ExtTransactionProcStatusCode.VoidSuccess)
						{
							procTran = GetSuccessfulCCProcTran(pmtProcessing, extTran);
						}
					}

					if (procTran != null)
					{
						var attr = new CCTranStatusCode.ListAttribute();
						ret.CardNumber = !string.IsNullOrEmpty(extTran.CardType) ?
						graph.GetService<ICCDisplayMaskService>().UseDefaultMaskForCardNumber(
							extTran.LastDigits ?? string.Empty,
							CardType.GetDisplayName(extTran.CardType),
							CardType.GetMeansOfPayment(extTran.CardType)) :
						string.Empty;
						ret.AuthNumber = extTran.AuthNumber;
						ret.CuryID = procTran.CuryID;
						ret.StartTime = procTran.StartTime;
						ret.TranType = procTran.TranType;
						ret.Amount = procTran.Amount;
						ret.TranStatus = PXMessages.LocalizeFormatNoPrefix(Messages.FormatStringOnePlaceholder, attr.ValueLabelDic[procTran.TranStatus]);
					}
				}
			}
			return ret;
		}

		public string GetPaymentMethodTypeString(string paymentType)
		{
			var ret = string.Empty;
			if (!string.IsNullOrEmpty(paymentType))
			{
				var attr = new PaymentMethodType.ListAttribute();
				ret = PXMessages.LocalizeFormatNoPrefix(Messages.FormatStringOnePlaceholder, attr.ValueLabelDic[paymentType]);
			}
			return ret;
		}

		private CCProcTran GetSuccessfulCCProcTran(CCPaymentProcessing.CCPaymentProcessing pmtProcessing, ExternalTransaction extTran)
		{
			CCProcTran ret = null;
			try
			{
				ret = pmtProcessing.GetCCProcTran(extTran);
			}
			catch
			{

			}
			return ret;
		}
	}
}
