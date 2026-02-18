using PX.Data;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// Describes the default shipping mapping for a store type.
	/// </summary>
	[PXHidden]
	[PXCacheName("BCDefaultShippingMapping")]
	public class BCDefaultShippingMapping : PXBqlTable, IBqlTable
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
		#region BC Shipping zone
		/// <summary>
		/// A default shipping zone for the store type.
		/// </summary>
		[PXDBString(IsKey = true)]
		public virtual string ShippingZone { get; set; }
		/// <inheritdoc cref="ShippingZone" />
		public abstract class shippingZone : PX.Data.BQL.BqlString.Field<shippingZone> { }
		#endregion
		#region BC Shipping method
		/// <summary>
		/// A default shipping method for the store
		/// </summary>
		[PXDBString(IsKey = true)]
		public virtual string ShippingMethod { get; set; }
		/// <inheritdoc cref="ShippingMethod" />
		public abstract class shippingMethod : PX.Data.BQL.BqlString.Field<shippingMethod> { }
		#endregion
	}
}
