using PX.Data;
using PX.Commerce.Core;

namespace PX.Commerce.Objects.Availability
{
	/// <summary>
	/// <inheritdoc cref="PX.Commerce.Core.BCBinding"/>
	/// </summary>
	[PXHidden]
	public class BCBinding : PXBqlTable, IBqlTable
	{
		#region BindingID
		/// <summary>
		/// <inheritdoc cref="PX.Commerce.Core.BCBinding.BindingID"/>
		/// </summary>
		[PXDBIdentity]
		[PXUIField(DisplayName = "Store", Visible = false)]
		public int? BindingID { get; set; }
		/// <inheritdoc cref="BindingID"/>
		public abstract class bindingID : PX.Data.BQL.BqlInt.Field<bindingID> { }
		#endregion
		#region IsActive
		/// <summary>
		/// <inheritdoc cref="PX.Commerce.Core.BCBinding.IsActive"/>
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Active")]
		[PXDefault(true)]
		public virtual bool? IsActive { get; set; }
		/// <inheritdoc cref="IsActive"/>
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }
		#endregion
		#region ConnectorType
		/// <summary>
		/// <inheritdoc cref="PX.Commerce.Core.BCBinding.ConnectorType"/>
		/// </summary>
		[PXDBString(3, IsKey = true)]
		[PXUIField(DisplayName = "Connector", Enabled = false)]
		[BCConnectors]
		public virtual string ConnectorType { get; set; }
		/// <inheritdoc cref="ConnectorType"/>
		public abstract class connectorType : PX.Data.BQL.BqlString.Field<connectorType> { }
		#endregion
	}
}
