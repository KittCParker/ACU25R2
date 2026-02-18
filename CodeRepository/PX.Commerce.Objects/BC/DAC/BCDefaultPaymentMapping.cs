using PX.Data;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// Describes the default payment mapping for a store type.
	/// </summary>
	[PXHidden]
	[PXCacheName("BCDefaultShippingMapping")]
	public class BCDefaultPaymentMapping : PXBqlTable, IBqlTable
	{
		#region ConnectorType
		/// <summary>
		/// Represents a connector to which the store belongs.
		/// The property is a key field.
		/// </summary>
		[PXDBString(IsKey = true)]
		public virtual string ConnectorType { get; set; }
		/// <inheritdoc cref="ConnectorType" />
		public abstract class connectorType : PX.Data.BQL.BqlString.Field<connectorType> { }
		#endregion
		#region StorePaymentMethod
		/// <summary>
		/// A default payment method for the store type.
		/// </summary>
		[PXDBString(IsKey = true)]
		public virtual string StorePaymentMethod { get; set; }
		/// <inheritdoc cref="StorePaymentMethod" />
		public abstract class storePaymentMethod : PX.Data.BQL.BqlString.Field<storePaymentMethod> { }
		#endregion
		#region CreatePaymentfromOrder
		/// <summary>
		/// Indicates whether to create payments from orders.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		public virtual bool? CreatePaymentfromOrder { get; set; }
		/// <inheritdoc cref="CreatePaymentfromOrder" />
		public abstract class createPaymentfromOrder : PX.Data.BQL.BqlBool.Field<createPaymentfromOrder> { }
		#endregion
	}
}
