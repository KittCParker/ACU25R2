using PX.Data;
using PX.Objects.CA;

namespace PX.Objects.Localizations.CA
{
	public class PaymentMethodMaintDDTExt : PXGraphExtension<PaymentMethodMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<Objects.CS.FeaturesSet.canadianLocalization>();

		protected virtual void _(Events.RowSelected<PaymentMethod> e)
		{
			PXUIFieldAttribute.SetEnabled<PaymentMethod.aPBatchExportMethod>(e.Cache, e.Row, Base.DirectDepositService.AllowChangeExportMethod(e.Cache));
		}

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBInt]
		[PXDefault((int)PaymentMethodDetailType.Text)]
		[PXUIField(DisplayName = "Control Type")]
		[PXIntList(new int[] { (int)PaymentMethodDetailType.Text,
								(int)PaymentMethodDetailType.AccountType,
								(int)PaymentMethodDetailType.CountryCode,
								(int)PaymentMethodDetailType.CurrencyCode,
								(int)PaymentMethodDetailType.TransactionCode,
								(int)PaymentMethodDetailType.TransactionTypeCode },
					new string[] { "Text", "Account Type List", "Country Codes List", "Currency Codes List", "Transaction Codes List", "Transaction Type Codes List" })]
		protected virtual void _(Events.CacheAttached<PaymentMethodDetail.controlType> e) { }
	}
}
