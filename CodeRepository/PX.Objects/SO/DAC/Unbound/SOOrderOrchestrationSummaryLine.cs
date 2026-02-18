using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.IN;

namespace PX.Objects.SO
{
	/// <summary>
	/// The orchestration summary line that is displayed in the Orchestrate Order dialog box.
	/// </summary>
	[PXVirtual]
	[PXCacheName(Messages.OrchestrationOrderSummaryLine)]
	public class SOOrderOrchestrationSummaryLine : PXBqlTable, IBqlTable
	{
		#region LineNbr
		/// <summary>
		/// The sequence number of the <see cref="SOOrderOrchestrationSummaryLine"/> detail line.
		/// </summary>
		[PXInt(IsKey = true)]
		[PXUIField(DisplayName = "Line Nbr.", Visible = false, Enabled = false)]
		public virtual int? LineNbr { get; set; }
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }
		#endregion

		#region OrderLineNbr
		/// <inheritdoc cref="SOOrderOrchestrationLine.OrderLineNbr"/>
		[PXInt]
		[PXUIField(DisplayName = "Order Line Nbr.", Enabled = false, Visible = false)]
		public virtual Int32? OrderLineNbr { get; set; }
		public abstract class orderLineNbr : PX.Data.BQL.BqlInt.Field<orderLineNbr> { }
		#endregion

		#region InventoryID
		/// <inheritdoc cref="SOOrderOrchestrationLine.InventoryID"/>
		[Inventory(Enabled = false)]
		public virtual Int32? InventoryID { get; set; }
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		#endregion

		#region InventoryDescr
		/// <inheritdoc cref="SOOrderOrchestrationLine.InventoryDescr"/>
		[PXString]
		[PXUIField(DisplayName = "Line Description", Enabled = false)]
		public virtual String InventoryDescr { get; set; }
		public abstract class inventoryDescr : PX.Data.BQL.BqlString.Field<inventoryDescr> { }
		#endregion

		#region BaseUOM
		/// <inheritdoc cref="SOOrderOrchestrationLine.BaseUOM"/>
		[INUnboundUnit(DisplayName = "Base UOM", Enabled = false, Visible = false)]
		public virtual String BaseUOM { get; set; }
		public abstract class baseUOM : PX.Data.BQL.BqlString.Field<baseUOM> { }
		#endregion

		#region SalesUOM
		/// <inheritdoc cref="SOOrderOrchestrationLine.SalesUOM"/>
		[INUnboundUnit(Enabled = false)]
		public virtual String SalesUOM { get; set; }
		public abstract class salesUOM : PX.Data.BQL.BqlString.Field<salesUOM> { }
		#endregion

		#region SiteCD
		/// <summary>
		/// The original <see cref="INSite.SiteCD">warehouse</see> in the <see cref="SOLine"/> record used in the orchestration.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Warehouse", Enabled = false)]
		public virtual String SiteCD { get; set; }
		public abstract class siteCD : BqlString.Field<siteCD> { }
		#endregion

		#region SiteDescr
		/// <summary>
		/// A description of the original <see cref="INSite">warehouse</see> in the <see cref="SOLine"/> record that is used in the orchestration.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Warehouse Description", Enabled = false)]
		public virtual String SiteDescr { get; set; }
		public abstract class siteDescr : PX.Data.BQL.BqlString.Field<siteDescr> { }
		#endregion

		#region OrderQty
		/// <inheritdoc cref="SOOrderOrchestrationLine.OrderQty"/>
		[PXDecimal]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Quantity", Enabled = false)]
		public virtual Decimal? OrderQty { get; set; }
		public abstract class orderQty : PX.Data.BQL.BqlDecimal.Field<orderQty> { }
		#endregion

		#region SplitQty
		/// <summary>
		/// The quantity (from the <see cref="SOLine"/> record) available for orchestration.
		/// </summary>
		[PXDecimal]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Qty. Available To Orchestrate", Enabled = false)]
		public virtual Decimal? SplitQty { get; set; }
		public abstract class splitQty : PX.Data.BQL.BqlDecimal.Field<splitQty> { }
		#endregion

		#region Splits
		/// <summary>
		/// The number of <see cref="INSite.SiteCD">warehouses</see> selected during the orchestration
		/// to fulfill the quantity required for the <see cref="SOLine"/> record.
		/// </summary>
		[PXInt]
		[PXUIField(DisplayName = "Nbr. Of Warehouses", Enabled = false)]
		public virtual Int32? Splits { get; set; }
		public abstract class splits : PX.Data.BQL.BqlInt.Field<splits> { }
		#endregion

		#region SplitDetails
		/// <summary>
		/// The summary of changes that will be applied to the <see cref="SOLine"/> record after the orchestration.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Orchestration Details", Enabled = false)]
		public virtual String SplitDetails { get; set; }
		public abstract class splitDetails : PX.Data.BQL.BqlString.Field<splitDetails> { }
		#endregion
	}
}
