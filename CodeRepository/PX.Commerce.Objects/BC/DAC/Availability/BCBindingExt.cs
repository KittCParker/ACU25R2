using PX.Data;
using PX.Commerce.Core;

namespace PX.Commerce.Objects.Availability
{
	/// <summary>
	/// <inheritdoc cref="PX.Commerce.Objects.BCBindingExt"/>
	/// </summary>
	[PXHidden]
	public class BCBindingExt : PXBqlTable, IBqlTable
	{
		#region BindingID
		/// <summary>
		/// <inheritdoc cref="PX.Commerce.Objects.BCBindingExt"/>
		/// </summary>
		[PXDBIdentity]
		[PXUIField(DisplayName = "Store", Visible = false)]
		public int? BindingID { get; set; }
		/// <inheritdoc cref="BindingID"/>
		public abstract class bindingID : PX.Data.BQL.BqlInt.Field<bindingID> { }
		#endregion
		#region Availability
		/// <summary>
		/// Specifies the store default for whether to export product availability for an inventory item.
		/// </summary>
		[PXDBString(1, IsUnicode = false)]
		[PXUIField(DisplayName = "Default Availability")]
		[BCItemAvailabilities.List]
		[PXDefault(BCItemAvailabilities.AvailableSkip)]
		[BCSettingsChecker(new string[] { BCEntitiesAttribute.ProductAvailability })]
		public virtual string Availability { get; set; }
		/// <inheritdoc cref="Availability"/>
		public abstract class availability : PX.Data.BQL.BqlString.Field<availability> { }
		#endregion
        #region WarehouseMode
        /// <summary>
        /// Specifies the store default for which warehouses to use when determining product availability.
        /// </summary>
        [PXDBString(1)]
        [PXUIField(DisplayName = "Warehouse Mode")]
        [PXDefault(BCWarehouseModeAttribute.AllWarehouse, PersistingCheck = PXPersistingCheck.NullOrBlank)]
        [BCWarehouseMode]
        public virtual string WarehouseMode { get; set; }
        /// <inheritdoc cref="WarehouseMode"/>
        public abstract class warehouseMode : PX.Data.BQL.BqlString.Field<warehouseMode> { }
        #endregion
	}
}
