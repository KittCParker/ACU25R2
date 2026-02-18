using System;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;

namespace PX.Objects.SO
{
	/// <summary>
	/// The orchestration detail line that is displayed in the Orchestrate Order dialog box.
	/// </summary>
	[PXVirtual]
	[PXCacheName(Messages.OrchestrationOrderLine)]
	public class SOOrderOrchestrationLine : PXBqlTable, IBqlTable
	{
		#region RecordID
		/// <exclude/>
		[PXInt(IsKey = true)]
		public virtual int? RecordID { get; set; }
		public abstract class recordID : PX.Data.BQL.BqlInt.Field<recordID> { }
		#endregion

		#region OrderLineNbr
		/// <summary>
		/// The number of the order detail line (which is of the <see cref="SOLine"/> type) that is used in the orchestration.
		/// </summary>
		[PXInt(IsKey = true)]
		public virtual Int32? OrderLineNbr { get; set; }
		public abstract class orderLineNbr : PX.Data.BQL.BqlInt.Field<orderLineNbr> { }
		#endregion

		#region AltSiteID
		/// <summary>
		/// The <see cref="INSite.SiteID">ID of the new warehouse</see> that was selected for the <see cref="SOLine"/> record during the orchestration.
		/// </summary>
		[PXInt]
		public virtual Int32? AltSiteID { get; set; }
		public abstract class altSiteID : PX.Data.BQL.BqlInt.Field<altSiteID> { }
		#endregion

		#region AltSiteCD
		/// <summary>
		/// The <see cref="INSite.SiteCD">CD of the new warehouse</see> that was selected for the <see cref="SOLine"/> record during the orchestration.
		/// </summary>
		[PXString]
		[PXDefault(typeof(SelectFrom<INSite>.Where<INSite.siteID.IsEqual<SOOrderOrchestrationLine.altSiteID.FromCurrent>>
							.SearchFor<INSite.siteCD>),
					PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Warehouse", Enabled = false)]
		public virtual String AltSiteCD { get; set; }
		public abstract class altSiteCD : PX.Data.BQL.BqlString.Field<altSiteCD> { }
		#endregion

		#region AltSiteDescr
		/// <summary>
		/// The description of the <see cref="INSite">warehouse</see> that was selected during the orchestration.
		/// </summary>
		[PXString]
		[PXDefault(typeof(SelectFrom<INSite>.Where<INSite.siteID.IsEqual<SOOrderOrchestrationLine.altSiteID.FromCurrent>>
							.SearchFor<INSite.descr>),
					PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Warehouse Description", Enabled = false)]
		public virtual String AltSiteDescr { get; set; }
		public abstract class altSiteDescr : PX.Data.BQL.BqlString.Field<altSiteDescr> { }
		#endregion

		#region SitePriority
		/// <inheritdoc cref="SOOrchestrationPlanLine.Priority"/>
		[PXInt(MinValue = 1)]
		public virtual Int32? SitePriority { get; set; }
		public abstract class sitePriority : PX.Data.BQL.BqlInt.Field<sitePriority> { }
		#endregion

		#region InventoryID
		/// <summary>
		/// The <see cref="InventoryItem.InventoryID">stock item</see> in the <see cref="SOLine"/> record that is used in the orchestration.
		/// </summary>
		[PXInt]
		public virtual Int32? InventoryID { get; set; }
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		#endregion

		#region InventoryDesc
		/// <inheritdoc cref="SOLine.TranDesc"/>
		[PXString]
		public virtual String InventoryDescr { get; set; }
		public abstract class inventoryDescr : PX.Data.BQL.BqlString.Field<inventoryDescr> { }
		#endregion

		#region BaseUOM
		/// <inheritdoc cref="InventoryItem.BaseUnit"/>
		[PXDefault(typeof(Search<InventoryItem.baseUnit, Where<InventoryItem.inventoryID, Equal<Current<SOOrderOrchestrationLine.inventoryID>>>>))]
		[INUnboundUnit(DisplayName = "Base UOM", Enabled = false, Visible = false)]
		public virtual String BaseUOM { get; set; }
		public abstract class baseUOM : PX.Data.BQL.BqlString.Field<baseUOM> { }
		#endregion

		#region SalesUOM
		/// <summary>
		/// The <see cref="INUnit">unit of measure</see> in the <see cref="SOLine"/> record that is used in the orchestration.
		/// </summary>
		[INUnboundUnit(Enabled = false)]
		public virtual String SalesUOM { get; set; }
		public abstract class salesUOM : PX.Data.BQL.BqlString.Field<salesUOM> { }
		#endregion

		#region OrderQty
		/// <summary>
		/// The original quantity in the <see cref="SOLine"/> record that is used in the orchestration.
		/// </summary>
		[PXDecimal]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual Decimal? OrderQty { get; set; }
		public abstract class orderQty : PX.Data.BQL.BqlDecimal.Field<orderQty> { }
		#endregion

		#region LineQty
		/// <summary>
		/// The quantity (which is specified in the <see cref="SOLine"/> record) that is distributed by <see cref="INSite">warehouses</see> during the orchestration.
		/// </summary>
		[PXDecimal]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Qty", Enabled = false)]
		public virtual Decimal? LineQty { get; set; }
		public abstract class lineQty : PX.Data.BQL.BqlDecimal.Field<lineQty> { }
		#endregion

		#region PlanID
		/// <summary>
		/// The <see cref="SOOrchestrationPlan">orchestration plan</see> selected for the <see cref="SOLine"/> record during the orchestration.
		/// </summary>
		[PXString(15)]
		public virtual string PlanID { get; set; }
		public abstract class planID : PX.Data.BQL.BqlString.Field<planID> { }
		#endregion

		#region IsAllocated
		/// <summary>
		/// A Boolean value that indicates whether the created <see cref="SOLineSplit"/> record will be allocated.
		/// </summary>
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Allocated", Enabled = false)]
		public virtual bool? IsAllocated { get; set; }
		public abstract class isAllocated : PX.Data.BQL.BqlBool.Field<isAllocated> { }
		#endregion

		#region IsSplitLine
		/// <exclude/>
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IsSplitLine { get; set; }
		public abstract class isSplitLine : PX.Data.BQL.BqlBool.Field<isSplitLine> { }
		#endregion
	}
}
