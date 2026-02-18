using PX.Data;

namespace PX.Objects.CA
{
	[PXHidden]
	public partial class VendorPaymentMethodDetailAlias : AP.VendorPaymentMethodDetail
	{
		#region BAccountID
		public abstract new class bAccountID : PX.Data.BQL.BqlInt.Field<bAccountID> { }
		#endregion
		#region LocationID
		public abstract new class locationID : PX.Data.BQL.BqlInt.Field<locationID> { }
		#endregion
		#region PaymentMethodID
		public abstract new class paymentMethodID : PX.Data.BQL.BqlString.Field<paymentMethodID> { }
		#endregion
		#region DetailID
		public abstract new class detailID : PX.Data.BQL.BqlString.Field<detailID> { }
		#endregion
	}
}
