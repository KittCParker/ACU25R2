using System;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.Portals.SP.DAC
{
	/// <summary>
	/// Read‐only projection DAC for the INUnit table.
	/// </summary>
	[PXProjection(typeof(Select<INUnit>), Persistent = false)]
	[PXHidden]
	public class SPUnitToBase : PXBqlTable, IBqlTable
	{
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
        
		[PXDBInt(IsKey = true, BqlField = typeof(INUnit.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID")]
		public virtual int? InventoryID { get; set; }
		#endregion
		
		#region FromUnit
		public abstract class fromUnit : PX.Data.BQL.BqlString.Field<fromUnit> { }
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(INUnit.fromUnit))]
		[PXUIField(DisplayName = "From Unit")]
		public virtual string FromUnit { get; set; }
		#endregion

		#region ToUnit
		public abstract class toUnit : PX.Data.BQL.BqlString.Field<toUnit> { }
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(INUnit.toUnit))]
		[PXUIField(DisplayName = "To Unit")]
		public virtual string ToUnit { get; set; }
		#endregion

		#region BaseUnitRate
		public abstract class baseUnitRate : PX.Data.BQL.BqlDecimal.Field<baseUnitRate> { }
		/// <summary>
		/// The card unit rate to base unit.
		/// </summary>
		/// <value>
		/// Defaults to <c>1.0</c>.
		/// </value>
		[PXDecimal(8)]
		[PXDBCalced(typeof(
			INUnit.unitRate
			.When<INUnit.unitMultDiv.IsEqual<MultDiv.divide>>
			.Else<decimal1.Divide<INUnit.unitRate>>
		), typeof(decimal))]
		public virtual decimal? BaseUnitRate
		{
			get;
			set;
		}
		#endregion

		// You can add additional fields and attributes as necessary.
	}
	/// <summary>
	/// Read‐only projection DAC for the INUnit table.
	/// </summary>
	[PXProjection(typeof(Select<INUnit>), Persistent = false)]
	[PXHidden]
	public class SPUnitFromBase : PXBqlTable, IBqlTable
	{
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		[PXDBInt(IsKey = true, BqlField = typeof(INUnit.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID")]
		public virtual int? InventoryID { get; set; }
		#endregion
		
		#region FromUnit
		public abstract class fromUnit : PX.Data.BQL.BqlString.Field<fromUnit> { }
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(INUnit.fromUnit))]
		[PXUIField(DisplayName = "From Unit")]
		public virtual string FromUnit { get; set; }
		#endregion

		#region ToUnit
		public abstract class toUnit : PX.Data.BQL.BqlString.Field<toUnit> { }
		[PXDBString(15, IsUnicode = true, IsKey = true, BqlField = typeof(INUnit.toUnit))]
		[PXUIField(DisplayName = "To Unit")]
		public virtual string ToUnit { get; set; }
		#endregion

		#region unitRate
		public abstract class unitRate : PX.Data.BQL.BqlDecimal.Field<unitRate> { }
		/// <summary>
		/// The card unit rate to base unit.
		/// </summary>
		/// <value>
		/// Defaults to <c>1.0</c>.
		/// </value>
		[PXDecimal(8)]
		[PXDBCalced(typeof(
			INUnit.unitRate
			.When<INUnit.unitMultDiv.IsEqual<MultDiv.divide>>
			.Else<decimal1.Divide<INUnit.unitRate>>
		), typeof(decimal))]
		public virtual Decimal? UnitRate
		{
			get;
			set;
		}
		#endregion

		// You can add additional fields and attributes as necessary.
	}
}
