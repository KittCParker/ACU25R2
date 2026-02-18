using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.Portals.SP.DAC
{
	[PXProjection(typeof(SelectFrom<INSiteStatus>
		.InnerJoin<InventoryItem>
			.On<InventoryItem.inventoryID.IsEqual<INSiteStatus.inventoryID>
			.And<InventoryItem.inventoryID.IsEqual<SPInventoryItem.inventoryID.FromCurrent.Value>>>
		.InnerJoin<INUnit>
			.On<INUnit.inventoryID.IsEqual<InventoryItem.inventoryID>
			.And<INUnit.fromUnit.IsEqual<SPInventoryItem.uOM.FromCurrent.Value>
			.And<INUnit.toUnit.IsEqual<InventoryItem.baseUnit>>>>
	))]
	[PXHidden]
	public class SPSiteStatus: PXBqlTable, IBqlTable
	{
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[Inventory(IsKey = true, BqlField = typeof(INSiteStatus.inventoryID))]
		[PXDefault()]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion
		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }
		[Site(IsKey = true, BqlField = typeof(INSiteStatus.siteID))]
		public virtual int? SiteID
		{
			get;
			set;
		}
		#endregion
		
		#region QtyAvail
		public abstract class qtyAvail : PX.Data.BQL.BqlDecimal.Field<qtyAvail> { }
		[PXQuantity]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Qty. Available")]
		[PXDBCalced(typeof(IIf<Where<INUnit.unitMultDiv.IsEqual<MultDiv.multiply>>, 
			Div<INSiteStatus.qtyAvail,INUnit.unitRate>,
			Mult<INSiteStatus.qtyAvail,INUnit.unitRate>>), typeof(decimal))]
		public virtual Decimal? QtyAvail
		{
			get;
			set;
		}
		#endregion
	}
}
