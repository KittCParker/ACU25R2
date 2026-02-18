using PX.ACHPlugInBase;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.Common.Bql;
using PX.SM.Alias;
using System;
using System.Collections.Generic;
using System.Linq;
using static PX.Data.BQL.BqlPlaceholder;
using static PX.SM.EMailAccount;

namespace PX.Objects.CA
{
	public class PaymentMethodDetailHelper
	{
		public static void PaymentMethodDetailValueFieldSelecting(PXGraph graph, Events.FieldSelecting<PaymentMethodDetail, PaymentMethodDetail.defaultValue> e)
		{
			if (e.Row == null) return;

			e.ReturnState = ApplyControlType(e.ReturnState, e.Row?.ControlType, fieldName: "DefaultValue");
		}

		public static void CashAccountDetailValueFieldSelecting(PXGraph graph, Events.FieldSelecting<CashAccountPaymentMethodDetail, CashAccountPaymentMethodDetail.detailValue> e)
		{
			if (e.Row == null) return;

			PaymentMethodDetail paymentMethodDetail = PXSelect<PaymentMethodDetail, Where<PaymentMethodDetail.paymentMethodID, Equal<Required<CashAccountPaymentMethodDetail.paymentMethodID>>,
								And<PaymentMethodDetail.detailID, Equal<Required<CashAccountPaymentMethodDetail.detailID>>,
									And<Where<PaymentMethodDetail.useFor, Equal<PaymentMethodDetailUsage.useForCashAccount>,
												Or<PaymentMethodDetail.useFor, Equal<PaymentMethodDetailUsage.useForAll>>>>>>>.Select(graph, e.Row.PaymentMethodID, e.Row.DetailID);
			e.ReturnState = ApplyControlType(e.ReturnState, paymentMethodDetail?.ControlType);
		}

		public static void VendorDetailValueFieldSelecting(PXGraph graph, Events.FieldSelecting<VendorPaymentMethodDetail, VendorPaymentMethodDetail.detailValue> e)
		{
			if (e.Row == null) return;

			PaymentMethodDetail paymentMethodDetail = PXSelect<PaymentMethodDetail, Where<PaymentMethodDetail.paymentMethodID, Equal<Required<VendorPaymentMethodDetail.paymentMethodID>>,
								And<PaymentMethodDetail.detailID, Equal<Required<VendorPaymentMethodDetail.detailID>>,
									And<Where<PaymentMethodDetail.useFor, Equal<PaymentMethodDetailUsage.useForVendor>,
												Or<PaymentMethodDetail.useFor, Equal<PaymentMethodDetailUsage.useForAll>>>>>>>.Select(graph, e.Row.PaymentMethodID, e.Row.DetailID);
			e.ReturnState = ApplyControlType(e.ReturnState, paymentMethodDetail?.ControlType);
		}

		private static object ApplyControlType(object origReturnState, int? controlType, string fieldName = "DetailValue")
		{
			if (controlType == null)
			{
				return origReturnState;
			}

			List<string> allowedValues;
			List<string> allowedLabels;

			switch ((PaymentMethodDetailType?)controlType)
			{
				case PaymentMethodDetailType.Text:
					return origReturnState;

				case PaymentMethodDetailType.AccountType:
					allowedValues = new List<string>();
					allowedLabels = new List<string>();

					allowedValues.Add(ACHPlugInBase.TransactionCode.CheckingAccount);
					allowedLabels.Add(CA.Messages.CheckingAccount);
					allowedValues.Add(ACHPlugInBase.TransactionCode.SavingAccount);
					allowedLabels.Add(CA.Messages.SavingAccount);

					return PXStringState.CreateInstance(origReturnState, 10,
						true, fieldName, false, -1, null, allowedValues.ToArray(), allowedLabels.ToArray(),
						true, allowedValues.First());
				case PaymentMethodDetailType.CountryCode:
					allowedValues = new List<string>();
					allowedLabels = new List<string>();
					allowedValues.Add("US");
					allowedLabels.Add("US");
					allowedValues.Add("CA");
					allowedLabels.Add("CA");

					return PXStringState.CreateInstance(origReturnState, 10,
						true, fieldName, false, -1, null, allowedValues.ToArray(), allowedLabels.ToArray(),
						true, allowedValues.First());
				case PaymentMethodDetailType.TransactionCode:
					allowedValues = new List<string>();
					allowedLabels = new List<string>();
					allowedValues.Add("22");
					allowedLabels.Add("22 Demand credit");
					allowedValues.Add("32");
					allowedLabels.Add("32 Savings credit");

					return PXStringState.CreateInstance(origReturnState, 10,
						true, fieldName, false, -1, null, allowedValues.ToArray(), allowedLabels.ToArray(),
						true, allowedValues.First());
				case PaymentMethodDetailType.CurrencyCode:
					allowedValues = new List<string>();
					allowedLabels = new List<string>();
					allowedValues.Add("USD");
					allowedLabels.Add("USD");
					allowedValues.Add("CAD");
					allowedLabels.Add("CAD");

					return PXStringState.CreateInstance(origReturnState, 10,
						true, fieldName, false, -1, null, allowedValues.ToArray(), allowedLabels.ToArray(),
						true, allowedValues.First());
				case PaymentMethodDetailType.TransactionTypeCode:
					allowedValues = new List<string>();
					allowedLabels = new List<string>();
					allowedValues.Add("BUS");
					allowedLabels.Add("BUS (Business/Commercial)");
					allowedValues.Add("DEP");
					allowedLabels.Add("DEP (Deposit)");
					allowedValues.Add("MIS");
					allowedLabels.Add("MIS (Miscallaneous)");

					return PXStringState.CreateInstance(origReturnState, 10,
						true, fieldName, false, -1, null, allowedValues.ToArray(), allowedLabels.ToArray(),
						true, allowedValues.First());
				default:
					return origReturnState;
			}
		}
	}
}
