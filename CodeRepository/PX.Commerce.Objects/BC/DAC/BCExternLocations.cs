using PX.Commerce.Core;
using PX.Data;
using System;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// A location in an external system.
	/// </summary>
	[Serializable]
	[PXCacheName("BCExternLocations")]
	public class BCExternLocations : PXBqlTable, IBqlTable
	{
		#region BindingID
		/// <summary>
		/// The ID of the binding that connects the local system to the external system.
		/// </summary>
		[PXInt()]
		[PXDBDefault(typeof(BCBinding.bindingID))]
		public virtual int? BindingID { get; set; }
		/// <inheritdoc cref="BindingID"/>
		public abstract class bindingID : PX.Data.BQL.BqlInt.Field<bindingID> { }
		#endregion

		#region ExternLocationName
		/// <summary>
		/// The name of the external location.
		/// </summary>
		[PXString()]
		public virtual string ExternLocationName { get; set; }
		/// <inheritdoc cref="ExternLocationName"/>
		public abstract class externLocationName : PX.Data.BQL.BqlString.Field<externLocationName> { }
		#endregion

		#region ExternLocationValue
		/// <summary>
		/// An identifier or value representing the location in the external system.
		/// </summary>
		[PXDBString(IsKey = true)]
		[PXDefault()]
		public virtual string ExternLocationValue { get; set; }
		/// <inheritdoc cref="ExternLocationValue"/>
		public abstract class externLocationValue : PX.Data.BQL.BqlString.Field<externLocationValue> { }
		#endregion

		#region Active
		/// <summary>
		/// Indicates if the location is active.
		/// </summary>
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? Active { get; set; }
		/// <inheritdoc cref="Active"/>
		public abstract class active : PX.Data.BQL.BqlBool.Field<active> { }
		#endregion
	}
}
