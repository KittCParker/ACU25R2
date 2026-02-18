using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CA;
using PX.Objects.CS;
using PX.Objects.GL;

namespace PX.Objects.PR
{
	public class PRxCABatchEntry : PXGraphExtension<CABatchEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollModule>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		[PXSelector(typeof(SearchFor<PaymentMethod.paymentMethodID>
			.In<SelectFrom<PaymentMethod>
				.InnerJoin<PaymentMethodAccount>
					.On<PaymentMethod.paymentMethodID.IsEqual<PaymentMethodAccount.paymentMethodID>>
			.Where<Brackets<PaymentMethod.aPCreateBatchPayment.IsEqual<True>.And<CABatch.origModule.FromCurrent.IsEqual<BatchModule.moduleAP>
				.Or<PRxPaymentMethod.useForPR.IsEqual<True>.And<CABatch.origModule.FromCurrent.IsEqual<BatchModule.modulePR>>>>
				.And<PaymentMethodAccount.cashAccountID.IsEqual<CABatch.cashAccountID.FromCurrent>>>>>))]
		public virtual void _(Events.CacheAttached<CABatch.paymentMethodID> e) { }
	}
}
