using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.AM
{
	/// <summary>
	/// Projection DAC to represent readiness of the production order based on available material to produce.
	/// </summary>
	[PXProjection(typeof(SelectFrom<AMProdItem>
		.InnerJoin<AMOrderType>.On<AMOrderType.orderType.IsEqual<AMProdItem.orderType>
			.And<AMOrderType.function.IsNotEqual<OrderTypeFunction.disassemble>>>
		.LeftJoin<ReadinessCalcProd>
			.On<AMProdItem.orderType.IsEqual<ReadinessCalcProd.orderType>
				.And<prodOrdID.IsEqual<ReadinessCalcProd.prodOrdID>>>
		.Where<Brackets<released.IsEqual<True>
				.And<hasTransactions.IsEqual<False>>
				.And<completed.IsEqual<False>>
	.And<canceled.IsEqual<False>>>.
			Or<released.IsEqual<False>>>
		.AggregateTo<GroupBy<AMProdItem.orderType>, GroupBy<prodOrdID>>))]
	[PXCacheName("Production Readiness By ProdItem")]
	public class ProductionReadinessByProdItem : AMProdItem
	{
		protected const string NullValue = null;
		#region ReadinessToProd
		///<inheritdoc cref="ReadinessCalcProd.ReadinessToProd"/>
		public abstract class readinessToProd : BqlString.Field<readinessToProd> { }

		///<inheritdoc cref="ReadinessCalcProd.ReadinessToProd"/>
		[PXDBString(1, IsUnicode = true, BqlField = typeof(ReadinessCalcProd.readinessToProd))]
		[PXUIField(DisplayName = "Readiness to Produce", Enabled = false)]
		[ReadinessToProdStatus.List]
		public virtual string ReadinessToProd { get; set; }
		#endregion

		#region MaxQtyToProd
		///<inheritdoc cref="ReadinessCalcProd.MaxQtyToProd"/>
		public abstract class maxQtyToProd : BqlDecimal.Field<maxQtyToProd> { }
		///<inheritdoc cref="ReadinessCalcProd.MaxQtyToProd"/>
		[PXDBQuantity(BqlField = typeof(ReadinessCalcProd.maxQtyToProd))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProd
		{
			get;
			set;
		}
		#endregion

		#region QtyToProd
		///<inheritdoc cref="QtyReadyToProd"/>
		public abstract class qtyReadyToProd : BqlDecimal.Field<qtyReadyToProd> { }
		/// <summary>
		/// Ready to Produce number of products with the material
		/// </summary>
		[PXQuantity()]
		[PXFormula(typeof(Switch<Case<Where<ProductionReadinessByProdItem.maxQtyToProd, LessEqual<ProductionReadinessByProdItem.qtytoProd>>, ProductionReadinessByProdItem.maxQtyToProd>, ProductionReadinessByProdItem.qtytoProd>))]
		[PXUIField(DisplayName = "Qty. Ready to Produce")]
		public virtual decimal? QtyReadyToProd
		{
			get;
			set;
		}
		#endregion

		#region OrderType
		///<inheritdoc cref="AMProdItem.orderType"/>
		public new abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[PXDefault(NullValue)]
		[AMOrderTypeField(Visibility = PXUIVisibility.SelectorVisible, BqlField = typeof(AMProdItem.orderType))]
		[AMOrderTypeSelector]
		public new string OrderType { get; set; }
		#endregion

		#region SiteID
		///<inheritdoc cref="AMProdItem.SiteID"/>
		public new abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

		///<inheritdoc cref="AMProdItem.SiteID"/>
		[AMSite(Visibility = PXUIVisibility.SelectorVisible, FieldClass = SiteAttribute.DimensionName)]
		[PXDefault(NullValue)]
		public new int? SiteID { get; set; }
		#endregion
	}

	[PXProjection(typeof(SelectFrom<ProductionReadinessByAllOperations>
		.LeftJoin<AMOrderType>.On<ProductionReadinessByAllOperations.orderType.IsEqual<AMOrderType.orderType>>
		.LeftJoin<ProductionReadinessByFirstOperation>
			.On<ProductionReadinessByAllOperations.orderType.IsEqual<ProductionReadinessByFirstOperation.orderType>
				.And<ProductionReadinessByAllOperations.prodOrdID.IsEqual<ProductionReadinessByFirstOperation.prodOrdID>>>))]
	[PXHidden]
	public class ReadinessCalcProd : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="ProductionReadinessByAllOperations.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="ProductionReadinessByAllOperations.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(ProductionReadinessByAllOperations.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="ProductionReadinessByAllOperations.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="ProductionReadinessByAllOperations.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(ProductionReadinessByAllOperations.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region ReadinessToProd
		///<inheritdoc cref="ReadinessToProd"/>
		public abstract class readinessToProd : BqlString.Field<readinessToProd> { }

		/// <summary>
		/// Readiness to produce requested qty.
		/// </summary>
		[PXString(1, IsUnicode = true)]
		[PXUIField(DisplayName = "Readiness to Produce", Enabled = false)]
		[PXDBCalced(typeof(Switch<Case<Where<AMProdItem.qtytoProd, LessEqual<ProductionReadinessByAllOperations.maxQtyToProd>,
				Or<ProductionReadinessByAllOperations.maxQtyToProd.IsNull>>, ReadinessToProdStatus.ready,
			Case<Where<AMProdItem.qtytoProd, Greater<ProductionReadinessByAllOperations.maxQtyToProd>,
				And<ProductionReadinessByAllOperations.maxQtyToProd, Greater<decimal0>>>, ReadinessToProdStatus.partiallyReady,
			Case<Where<AMProdItem.qtytoProd, LessEqual<ProductionReadinessByFirstOperation.maxQtyToProd>,
				Or<ProductionReadinessByFirstOperation.maxQtyToProd, IsNull>>, ReadinessToProdStatus.readyToStart,
			Case<Where<AMProdItem.qtytoProd, Greater<ProductionReadinessByFirstOperation.maxQtyToProd>,
				Or<ProductionReadinessByAllOperations.maxQtyToProd, Equal<decimal0>,
				Or<ProductionReadinessByFirstOperation.maxQtyToProd, Equal<decimal0>>>>, ReadinessToProdStatus.notReady>>>>>), typeof(string))]
		[ReadinessToProdStatus.List]
		public virtual string ReadinessToProd { get; set; }
		#endregion

		#region MaxQtyToProd
		///<inheritdoc cref="MaxQtyToProd"/>
		public abstract class maxQtyToProd : BqlDecimal.Field<maxQtyToProd> { }
		/// <summary>
		/// Maximum number of products with the material
		/// </summary>
		[PXQuantity()]
		[PXDBCalced(typeof(Switch<Case<Where<ProductionReadinessByAllOperations.maxQtyToProd.IsNull>,
			AMProdItem.qtytoProd>, ProductionReadinessByAllOperations.maxQtyToProd>), typeof(decimal))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProd
		{
			get;
			set;
		}
		#endregion
	}

	#region All Operations
	/// <summary>
	/// Represent data to calculate readiness to complete the all operation of the production order.
	/// </summary>
	[PXProjection(typeof(SelectFrom<ProdItemMaterialCountProjection>
		.LeftJoin<ProductionOrderBuildCapabilityMaterial>.On<ProductionOrderBuildCapabilityMaterial.orderType.IsEqual<ProdItemMaterialCountProjection.orderType>
			.And<ProductionOrderBuildCapabilityMaterial.prodOrdID.IsEqual<ProdItemMaterialCountProjection.prodOrdID>>>
		.AggregateTo<
			GroupBy<ProductionOrderBuildCapabilityMaterial.orderType>,
			GroupBy<ProductionOrderBuildCapabilityMaterial.prodOrdID>,
			GroupBy<ProductionOrderBuildCapabilityMaterial.qtyToProd>,
			Min<ProductionOrderBuildCapabilityMaterial.maxQtyToProd>,
			Max<ProductionOrderBuildCapabilityMaterial.maxQtyToProdNonCalcMatl>
		>))]
	[PXCacheName("Production Readiness By Material")]
	public class ProductionReadinessByAllOperations : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterial.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterial.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(ProductionOrderBuildCapabilityMaterial.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterial.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterial.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(ProductionOrderBuildCapabilityMaterial.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region MaxQtyToProd
		///<inheritdoc cref="MaxQtyToProd"/>
		public abstract class maxQtyToProd : BqlDecimal.Field<maxQtyToProd> { }

		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterial.MaxQtyToProd"/>
		[PXDBQuantity(BqlField = typeof(ProductionOrderBuildCapabilityMaterial.maxQtyToProd))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProd
		{
			get;
			set;
		}
		#endregion

		#region MaxQtyToProdNonCalcMatl
		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterial.MaxQtyToProdNonCalcMatl"/>
		public abstract class maxQtyToProdNonCalcMatl : BqlDecimal.Field<maxQtyToProdNonCalcMatl> { }

		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterial.MaxQtyToProdNonCalcMatl"/>
		[PXDBQuantity(BqlField = typeof(ProductionOrderBuildCapabilityMaterial.maxQtyToProdNonCalcMatl))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProdNonCalcMatl { get; set; }
		#endregion
	}

	/// <summary>
	/// Get the material count of the production order
	/// </summary>
	///
	[PXProjection(typeof(SelectFrom<AMProdMatl>
		.LeftJoin<AMProdItem>.On<AMProdMatl.FK.ProductionOrder>
		.LeftJoin<InventoryItem>.On<AMProdMatl.FK.InventoryItem>
		.Where<AMProdMatl.qtyReq.IsNull.Or<AMProdMatl.qtyReq.IsGreater<decimal0>
			.And<InventoryItem.stkItem.IsNull.Or<InventoryItem.stkItem.IsEqual<True>>>
			.And<Brackets<AMProdMatl.materialType.IsEqual<AMMaterialType.regular>>
				.Or<Brackets<AMProdMatl.materialType.IsEqual<AMMaterialType.subcontract>
					.And<AMProdMatl.subcontractSource.IsNotEqual<AMSubcontractSource.vendorSupplied>>>>>>>
		.AggregateTo<GroupBy<AMProdItem.orderType>,
		GroupBy<AMProdItem.prodOrdID>>))]
	[PXHidden]
	public class ProdItemMaterialCountProjection : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(AMProdItem.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(AMProdItem.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion
	}

	/// <summary>
	/// Get the material count of the production order
	/// </summary>
	///
	[PXProjection(typeof(SelectFrom<AMProdMatl>
		.LeftJoin<AMProdItem>.On<AMProdMatl.orderType.IsEqual<AMProdItem.orderType>
			.And<AMProdMatl.prodOrdID.IsEqual<AMProdItem.prodOrdID>
			.And<AMProdMatl.operationID.IsEqual<AMProdItem.firstOperationID>>>>
		.LeftJoin<InventoryItem>.On<AMProdMatl.FK.InventoryItem>
		.Where<InventoryItem.stkItem.IsNull.Or<InventoryItem.stkItem.IsEqual<True>>
			.And<AMProdMatl.qtyReq.IsNull.Or<AMProdMatl.qtyReq.IsGreater<decimal0>
			.And<Brackets<AMProdMatl.materialType.IsEqual<AMMaterialType.regular>>
				.Or<Brackets<AMProdMatl.materialType.IsEqual<AMMaterialType.subcontract>
					.And<AMProdMatl.subcontractSource.IsNotEqual<AMSubcontractSource.vendorSupplied>>>>>>>>
		.AggregateTo<GroupBy<AMProdItem.orderType>,
		GroupBy<AMProdItem.prodOrdID>,
		GroupBy<AMProdMatl.inventoryID>>))]
	[PXHidden]
	public class FirstOperationProdItemMaterialCountProjection : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(AMProdItem.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(AMProdItem.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region OperationID
		///<inheritdoc cref="AMProdMatl.operationID"/>
		public abstract class operationID : BqlInt.Field<operationID> { }
		///<inheritdoc cref="AMProdMatl.operationID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.operationID))]
		public virtual int? OperationID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		/// <inheritdoc cref="AMProdMatl.inventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		/// <inheritdoc cref="AMProdMatl.inventoryID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.inventoryID))]
		public virtual int? InventoryID
		{
			get;
			set;
		}
		#endregion
	}

	/// <summary>
	/// Projection of AMProdItem, InventoryItem, INLocationStatusByCostCenter, INSiteStatusByCostCenter to build the Capacity Builder
	/// </summary>
	[PXProjection(typeof(SelectFrom<AMProdMatl>
		.LeftJoin<AMProdItem>.On<AMProdMatl.FK.ProductionOrder>
		.LeftJoin<MaterialRequiredQtyProjection>.On<AMProdMatl.orderType.IsEqual<MaterialRequiredQtyProjection.orderType>
			.And<AMProdMatl.prodOrdID.IsEqual<MaterialRequiredQtyProjection.prodOrdID>
			.And<AMProdMatl.inventoryID.IsEqual<MaterialRequiredQtyProjection.inventoryID>>>>
		.LeftJoin<CostCenterAvailabilityCalculationProjection>.On<CostCenterAvailabilityCalculationProjection.orderType.IsEqual<AMProdMatl.orderType>
			.And<CostCenterAvailabilityCalculationProjection.prodOrdID.IsEqual<AMProdMatl.prodOrdID>
			.And<CostCenterAvailabilityCalculationProjection.inventoryID.IsEqual<AMProdMatl.inventoryID>>>>
		.AggregateTo<
			GroupBy<AMProdItem.orderType>,
			GroupBy<AMProdItem.prodOrdID>,
			GroupBy<MaterialRequiredQtyProjection.totalQtyRequired>,
			GroupBy<MaterialRequiredQtyProjection.stkItem>,
			Min<CostCenterAvailabilityCalculationProjection.maxQtyToProd>,
			Max<CostCenterAvailabilityCalculationProjection.maxQtyToProdNonCalcMatl>
			>))]
	[PXCacheName("Production Order Build Capability Material")]
	public class ProductionOrderBuildCapabilityMaterial : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(AMProdItem.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(AMProdItem.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region QtyReq
		/// <inheritdoc cref="AMProdMatl.QtyReq"/>
		public abstract class qtyReq : BqlDecimal.Field<qtyReq> { }

		/// <inheritdoc cref="AMProdMatl.QtyReq"/>
		[PXDBQuantity(BqlField = typeof(AMProdMatl.qtyReq))]
		[PXUIField(DisplayName = "Qty Required", Visibility = PXUIVisibility.Visible)]
		public virtual decimal? QtyReq { get; set; }
		#endregion

		#region UOM
		/// <inheritdoc cref="AMProdMatl.UOM"/>
		public abstract class uOM : BqlString.Field<uOM> { }

		/// <inheritdoc cref="AMProdMatl.UOM"/>
		[PXDBString(6, IsUnicode = true, InputMask = ">aaaaaa", BqlField = typeof(AMProdMatl.uOM))]
		[PXUIField(DisplayName = "UOM", Visibility = PXUIVisibility.Visible)]
		public virtual string UOM { get; set; }
		#endregion

		#region QtyToProd
		/// <inheritdoc cref="AMProdItem.QtytoProd"/>
		public abstract class qtyToProd : BqlDecimal.Field<qtyToProd> { }

		/// <inheritdoc cref="AMProdItem.QtytoProd"/>
		[PXDBQuantity(BqlField = typeof(AMProdItem.qtytoProd))]
		[PXUIField(DisplayName = "Qty. to Produce")]
		public virtual decimal? QtyToProd { get; set; }
		#endregion

		#region CostCenterID
		/// <inheritdoc cref="AMProdMatl.CostCenterID"/>
		public abstract class costCenterID : BqlInt.Field<costCenterID> { }
		/// <inheritdoc cref="AMProdMatl.CostCenterID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.costCenterID))]
		public virtual int? CostCenterID
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		/// <inheritdoc cref="AMProdMatl.ProjectID"/>
		public abstract class projectID : BqlInt.Field<projectID> { }

		/// <inheritdoc cref="AMProdMatl.ProjectID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.projectID))]
		[PXUIField(DisplayName = "Project", Visible = true, Enabled = false)]
		public virtual int? ProjectID { get; set; }
		#endregion

		#region TaskID
		/// <inheritdoc cref="AMProdMatl.TaskID"/>
		public abstract class taskID : BqlInt.Field<taskID> { }

		/// <inheritdoc cref="AMProdMatl.TaskID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.taskID))]
		[PXUIField(DisplayName = "Task", Visible = false, Enabled = false)]
		public virtual int? TaskID { get; set; }
		#endregion

		#region MaxQtyToProdNonCalcMatl
		/// <inheritdoc cref="MaxQtyToProdNonCalcMatl"/>
		public abstract class maxQtyToProdNonCalcMatl : BqlDecimal.Field<maxQtyToProdNonCalcMatl> { }

		/// <summary>
		/// Max quantity to produce is qty required when max qty is null (non stock, vendor supplied scenarios)
		/// </summary>
		[PXQuantity()]
		[PXDBCalced(typeof(Switch<Case<Where<CostCenterAvailabilityCalculationProjection.maxQtyToProdNonCalcMatl, IsNull>,
			AMProdItem.qtytoProd>, CostCenterAvailabilityCalculationProjection.maxQtyToProdNonCalcMatl>), typeof(decimal))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProdNonCalcMatl { get; set; }
		#endregion

		#region MaxQtyToProd
		/// <inheritdoc cref="MaxQtyToProd"/>
		public abstract class maxQtyToProd : BqlDecimal.Field<maxQtyToProd> { }

		/// <summary>
		/// Max quantity to produce is qty required when max qty is null (non stock, vendor supplied scenarios)
		/// </summary>
		[PXQuantity()]
		[PXDBCalced(typeof(Switch<Case<Where<CostCenterAvailabilityCalculationProjection.maxQtyToProd, IsNull>,
			AMProdItem.qtytoProd>, CostCenterAvailabilityCalculationProjection.maxQtyToProd>), typeof(decimal))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProd { get; set; }
		#endregion

		#region SiteID
		/// <inheritdoc cref="AMProdMatl.SiteID"/>
		public abstract class siteID : BqlInt.Field<siteID> { }

		/// <inheritdoc cref="AMProdMatl.SiteID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.siteID))]
		[PXUIField(DisplayName = "Warehouse", Visibility = PXUIVisibility.Visible, FieldClass = SiteAnyAttribute.DimensionName)]
		public virtual int? SiteID { get; set; }
		#endregion

		#region OperationID
		/// <inheritdoc cref="AMProdMatl.OperationID"/>
		public abstract class operationID : BqlInt.Field<operationID> { }

		/// <inheritdoc cref="AMProdMatl.OperationID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.operationID))]
		[PXUIField(DisplayName = "Operation ID")]
		public virtual int? OperationID { get; set; }
		#endregion
	}

	/// <summary>
	/// Availability for all operations
	/// </summary>
	[PXProjection(typeof(SelectFrom<DuplicateMaterialUOMAccumulation>
		.LeftJoin<AMProdItem>.On<DuplicateMaterialUOMAccumulation.orderType.IsEqual<AMProdItem.orderType>
			.And<DuplicateMaterialUOMAccumulation.prodOrdID.IsEqual<AMProdItem.prodOrdID>>>
		.LeftJoin<InventoryItem>.On<DuplicateMaterialUOMAccumulation.inventoryID.IsEqual<InventoryItem.inventoryID>>
		.LeftJoin<INSiteStatusByCostCenter>
			.On<DuplicateMaterialUOMAccumulation.inventoryID.IsEqual<INSiteStatusByCostCenter.inventoryID>
				.And<INSiteStatusByCostCenter.siteID.IsEqual<DuplicateMaterialUOMAccumulation.siteID>
				.And<INSiteStatusByCostCenter.costCenterID.IsEqual<DuplicateMaterialUOMAccumulation.costCenterID>>>>
		.LeftJoin<MaterialAllocatedQtyProjection>
				.On<DuplicateMaterialUOMAccumulation.orderType.IsEqual<MaterialAllocatedQtyProjection.orderType>
				.And<DuplicateMaterialUOMAccumulation.prodOrdID.IsEqual<MaterialAllocatedQtyProjection.prodOrdID>
				.And<DuplicateMaterialUOMAccumulation.inventoryID.IsEqual<MaterialAllocatedQtyProjection.inventoryID>>>>
		.AggregateTo<GroupBy<AMProdItem.orderType>,
			GroupBy<AMProdItem.prodOrdID>,
			GroupBy<INSiteStatusByCostCenter.qtyHardAvail>,
			GroupBy<DuplicateMaterialUOMAccumulation.totalQtyRequired>,
			GroupBy<AMProdItem.updateProject>,
			GroupBy<AMProdItem.qtytoProd>,
			GroupBy<MaterialAllocatedQtyProjection.inventoryID>,
			GroupBy<MaterialAllocatedQtyProjection.baseQty>
			>))]
	[PXHidden]
	public class CostCenterAvailabilityCalculationProjection : PXBqlTable, IBqlTable
	{
		#region OrderType
		/// <inheritdoc cref="DuplicateMaterialUOMAccumulation.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		/// <inheritdoc cref="DuplicateMaterialUOMAccumulation.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(DuplicateMaterialUOMAccumulation.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		/// <inheritdoc cref="DuplicateMaterialUOMAccumulation.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		/// <inheritdoc cref="DuplicateMaterialUOMAccumulation.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(DuplicateMaterialUOMAccumulation.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		/// <inheritdoc cref="DuplicateMaterialUOMAccumulation.InventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		/// <inheritdoc cref="DuplicateMaterialUOMAccumulation.InventoryID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialUOMAccumulation.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region UpdateProject
		/// <inheritdoc cref="AMProdItem.UpdateProject"/>
		public abstract class updateProject : BqlBool.Field<updateProject> { }

		/// <inheritdoc cref="AMProdItem.UpdateProject"/>
		[PXDefault(false)]
		[PXDBBool(BqlField = typeof(AMProdItem.updateProject))]
		[PXUIField(DisplayName = "Update Project")]
		public virtual bool? UpdateProject { get; set; }
		#endregion

		#region MaxQtyToProd
		/// <inheritdoc cref="MaxQtyToProd"/>
		public abstract class maxQtyToProd : BqlDecimal.Field<maxQtyToProd> { }

		/// <summary>
		/// Maximum number of products with the material
		/// </summary>
		[PXQuantity]
		[PXDBCalced(typeof(
				Div<Add<
					Switch<Case<Where<INSiteStatusByCostCenter.qtyHardAvail.IsNotNull>, INSiteStatusByCostCenter.qtyHardAvail>, Zero>,
					Switch<Case<Where<MaterialAllocatedQtyProjection.baseQty.IsNotNull>, MaterialAllocatedQtyProjection.baseQty>, Zero>>,
					Div<DuplicateMaterialUOMAccumulation.totalQtyRequired, AMProdItem.qtytoProd>>), typeof(decimal))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProd { get; set; }
		#endregion

		#region MaxQtyToProdNonCalcMatl
		/// <inheritdoc cref="MaxQtyToProdNonCalcMatl"/>
		public abstract class maxQtyToProdNonCalcMatl : BqlDecimal.Field<maxQtyToProdNonCalcMatl> { }

		/// <summary>
		/// Maximum number of products with the material
		/// </summary>
		[PXQuantity]
		[PXDBCalced(typeof(
				Div<Add<
					Switch<Case<Where<INSiteStatusByCostCenter.qtyHardAvail.IsNotNull>, INSiteStatusByCostCenter.qtyHardAvail>, Zero>,
					Switch<Case<Where<MaterialAllocatedQtyProjection.baseQty.IsNotNull>, MaterialAllocatedQtyProjection.baseQty>, Zero>>,
					Div<DuplicateMaterialUOMAccumulation.totalQtyRequired, AMProdItem.qtytoProd>>), typeof(decimal))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProdNonCalcMatl { get; set; }
		#endregion
	}

	/// <summary>
	/// Accumulate UOM normalized quantities
	/// </summary>
	[PXProjection(typeof(SelectFrom<DuplicateMaterialAccumulation>
		.AggregateTo<GroupBy<DuplicateMaterialAccumulation.inventoryID>,
			GroupBy<DuplicateMaterialAccumulation.orderType>,
			GroupBy<DuplicateMaterialAccumulation.prodOrdID>,
			Sum<totalQtyRequired>>))]
	[PXHidden]
	public class DuplicateMaterialUOMAccumulation : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="DuplicateMaterialAccumulation.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="DuplicateMaterialAccumulation.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(DuplicateMaterialAccumulation.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="DuplicateMaterialAccumulation.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="DuplicateMaterialAccumulation.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(DuplicateMaterialAccumulation.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		///<inheritdoc cref="DuplicateMaterialAccumulation.InventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		///<inheritdoc cref="DuplicateMaterialAccumulation.InventoryID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialAccumulation.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region SiteID
		///<inheritdoc cref="DuplicateMaterialAccumulation.SiteID"/>
		public abstract class siteID : BqlInt.Field<siteID> { }

		///<inheritdoc cref="DuplicateMaterialAccumulation.SiteID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialAccumulation.siteID))]
		[PXUIField(DisplayName = "Warehouse", Visibility = PXUIVisibility.Visible, FieldClass = SiteAnyAttribute.DimensionName)]
		public virtual int? SiteID { get; set; }
		#endregion

		#region CostCenterID
		///<inheritdoc cref="DuplicateMaterialAccumulation.CostCenterID"/>
		public abstract class costCenterID : BqlInt.Field<costCenterID> { }

		///<inheritdoc cref="DuplicateMaterialAccumulation.CostCenterID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialAccumulation.costCenterID))]
		public virtual int? CostCenterID
		{
			get;
			set;
		}
		#endregion

		#region TotalQtyRequired
		///<inheritdoc cref="DuplicateMaterialAccumulation.baseTotalQtyRequired"/>
		public abstract class totalQtyRequired : PX.Data.BQL.BqlDecimal.Field<totalQtyRequired> { }

		///<inheritdoc cref="DuplicateMaterialAccumulation.baseTotalQtyRequired"/>
		[PXDBQuantity(BqlField = typeof(DuplicateMaterialAccumulation.baseTotalQtyRequired))]
		[PXUIField(DisplayName = "Total Required", Enabled = false)]
		public virtual decimal? TotalQtyRequired { get; set; }
		#endregion
	}


	/// <summary>
	/// Accumulate same inventory required qtys
	/// </summary>
	[PXProjection(typeof(SelectFrom<AMProdMatl>
		.LeftJoin<InventoryItem>.On<AMProdMatl.FK.InventoryItem>
		.Where<AMProdMatl.qtyReq.IsGreater<decimal0>
			.And<InventoryItem.stkItem.IsEqual<True>>
			.And<Brackets<AMProdMatl.materialType.IsEqual<AMMaterialType.regular>>
				.Or<Brackets<AMProdMatl.materialType.IsEqual<AMMaterialType.subcontract>
					.And<AMProdMatl.subcontractSource.IsNotEqual<AMSubcontractSource.vendorSupplied>>>>>>
		.AggregateTo<
			GroupBy<AMProdMatl.orderType>,
			GroupBy<AMProdMatl.prodOrdID>,
			GroupBy<AMProdMatl.inventoryID>,
			GroupBy<AMProdMatl.siteID>,
			Sum<AMProdMatl.baseTotalQtyRequired>
			>))]
	[PXHidden]
	public class DuplicateMaterialAccumulation : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="AMProdMatl.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="AMProdMatl.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(AMProdMatl.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="AMProdMatl.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(AMProdMatl.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		///<inheritdoc cref="AMProdMatl.InventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		///<inheritdoc cref="AMProdMatl.InventoryID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region SiteID
		///<inheritdoc cref="AMProdMatl.SiteID"/>
		public abstract class siteID : BqlInt.Field<siteID> { }

		///<inheritdoc cref="AMProdMatl.SiteID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.siteID))]
		[PXUIField(DisplayName = "Warehouse", Visibility = PXUIVisibility.Visible, FieldClass = SiteAnyAttribute.DimensionName)]
		public virtual int? SiteID { get; set; }
		#endregion

		#region CostCenterID
		///<inheritdoc cref="AMProdMatl.CostCenterID"/>
		public abstract class costCenterID : BqlInt.Field<costCenterID> { }

		///<inheritdoc cref="AMProdMatl.CostCenterID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.costCenterID))]
		public virtual int? CostCenterID
		{
			get;
			set;
		}
		#endregion

		#region TotalQtyRequired
		///<inheritdoc cref="AMProdMatl.BaseTotalQtyRequired"/>
		public abstract class baseTotalQtyRequired : PX.Data.BQL.BqlDecimal.Field<baseTotalQtyRequired> { }

		///<inheritdoc cref="AMProdMatl.BaseTotalQtyRequired"/>
		[PXDBQuantity(BqlField = typeof(AMProdMatl.baseTotalQtyRequired))]
		[PXUIField(DisplayName = "Total Required", Enabled = false)]
		public virtual decimal? BaseTotalQtyRequired { get; set; }
		#endregion
	}

	/// <summary>
	/// This projection handles material types which are not supposed to be part of the calculation
	/// </summary>
	[PXProjection(typeof(SelectFrom<DuplicateMaterialAccumulation>
		.LeftJoin<InventoryItem>.On<DuplicateMaterialAccumulation.inventoryID.IsEqual<InventoryItem.inventoryID>>))]
	[PXHidden]
	public class MaterialRequiredQtyProjection : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="DuplicateMaterialAccumulation.ProdOrdID"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="DuplicateMaterialAccumulation.ProdOrdID"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(DuplicateMaterialAccumulation.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="DuplicateMaterialAccumulation.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="DuplicateMaterialAccumulation.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(DuplicateMaterialAccumulation.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		///<inheritdoc cref="DuplicateMaterialAccumulation.InventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		///<inheritdoc cref="DuplicateMaterialAccumulation.InventoryID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialAccumulation.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region TotalQtyRequired
		///<inheritdoc cref="DuplicateMaterialAccumulation.BaseTotalQtyRequired"/>
		public abstract class totalQtyRequired : PX.Data.BQL.BqlDecimal.Field<totalQtyRequired> { }
		///<inheritdoc cref="DuplicateMaterialAccumulation.BaseTotalQtyRequired"/>
		[PXDBQuantity(BqlField = typeof(DuplicateMaterialAccumulation.baseTotalQtyRequired))]
		[PXUIField(DisplayName = "Total Required", Enabled = false)]
		public virtual decimal? TotalQtyRequired { get; set; }

		#endregion

		#region FirstOperationTotalQtyRequired
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.BaseTotalQtyRequired"/>
		public abstract class firstOperationTotalQtyRequired : PX.Data.BQL.BqlDecimal.Field<firstOperationTotalQtyRequired> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.BaseTotalQtyRequired"/>
		[PXDBQuantity(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.baseTotalQtyRequired))]
		[PXUIField(DisplayName = "Total Required", Enabled = false)]
		public virtual decimal? FirstOperationTotalQtyRequired { get; set; }
		#endregion

		#region StkItem
		///<inheritdoc cref="InventoryItem.StkItem"/>
		[PXDBBool(BqlField = typeof(InventoryItem.stkItem))]
		[PXUIField(DisplayName = "Stock Item")]
		public virtual bool? StkItem { get; set; }
		///<inheritdoc cref="InventoryItem.StkItem"/>
		public abstract class stkItem : BqlBool.Field<stkItem> { }
		#endregion
	}

	/// <summary>
	/// This projection handles allocated material Qty for calculating ready to produce count
	/// </summary>
	[PXProjection(typeof(SelectFrom<AMProdMatlSplit>
		.LeftJoin<INItemPlan>.On<AMProdMatlSplit.planID.IsEqual<INItemPlan.planID>>
		.Where<Brackets<AMProdMatlSplit.isAllocated.IsEqual<True>>>
		.AggregateTo<GroupBy<AMProdMatlSplit.orderType>,
			GroupBy<AMProdMatlSplit.prodOrdID>,
			GroupBy<AMProdMatlSplit.inventoryID>,
			Sum<AMProdMatlSplit.baseQty>>
	))]
	[PXHidden]
	public class MaterialAllocatedQtyProjection : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="AMProdMatlSplit.orderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="AMProdMatlSplit.orderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(AMProdMatlSplit.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="AMProdMatlSplit.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="AMProdMatlSplit.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(AMProdMatlSplit.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		///<inheritdoc cref="AMProdMatlSplit.InventoryID"/>
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		///<inheritdoc cref="AMProdMatlSplit.InventoryID"/>
		[Inventory(Enabled = false, BqlField = typeof(AMProdMatlSplit.inventoryID))]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region BaseQty
		///<inheritdoc cref="AMProdMatlSplit.BaseQty"/>
		public abstract class baseQty : PX.Data.BQL.BqlDecimal.Field<baseQty> { }
		///<inheritdoc cref="AMProdMatlSplit.BaseQty"/>
		[PXDBQuantity(BqlField = typeof(AMProdMatlSplit.baseQty))]
		public virtual decimal? BaseQty { get; set; }
		#endregion
	}

	#endregion

	#region First Operation
	/// <summary>
	/// Represent data to calculate readiness to complete the first operation of the production order.
	/// </summary>
	[PXProjection(typeof(SelectFrom<FirstOperationProdItemMaterialCountProjection>
		.LeftJoin<ProductionOrderBuildCapabilityMaterialFirstOperation>.On<ProductionOrderBuildCapabilityMaterialFirstOperation.orderType.IsEqual<FirstOperationProdItemMaterialCountProjection.orderType>
			.And<ProductionOrderBuildCapabilityMaterialFirstOperation.prodOrdID.IsEqual<FirstOperationProdItemMaterialCountProjection.prodOrdID>>>
		.AggregateTo<
			GroupBy<ProductionOrderBuildCapabilityMaterialFirstOperation.orderType>,
			GroupBy<ProductionOrderBuildCapabilityMaterialFirstOperation.prodOrdID>,
			GroupBy<ProductionOrderBuildCapabilityMaterialFirstOperation.operationID>,
			GroupBy<FirstOperationProdItemMaterialCountProjection.inventoryID>,
			GroupBy<ProductionOrderBuildCapabilityMaterialFirstOperation.qtyToProd>,
			Min<ProductionOrderBuildCapabilityMaterialFirstOperation.maxQtyToProd>,
			Max<ProductionOrderBuildCapabilityMaterialFirstOperation.maxQtyToProdNonCalcMatl>
		>))]
	[PXCacheName("Production Readiness By Material")]
	public class ProductionReadinessByFirstOperation : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="ProductionOrderBuildCapabilityMaterialFirstOperation.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="ProductionOrderBuildCapabilityMaterialFirstOperation.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(ProductionOrderBuildCapabilityMaterialFirstOperation.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="ProductionOrderBuildCapabilityMaterialFirstOperation.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="ProductionOrderBuildCapabilityMaterialFirstOperation.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true,
			BqlField = typeof(ProductionOrderBuildCapabilityMaterialFirstOperation.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region MaxQtyToProd
		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterialFirstOperation.MaxQtyToProd"/>
		public abstract class maxQtyToProd : BqlDecimal.Field<maxQtyToProd> { }

		/// <inheritdoc cref="ProductionOrderBuildCapabilityMaterialFirstOperation.MaxQtyToProd"/>
		[PXDBQuantity(BqlField = typeof(ProductionOrderBuildCapabilityMaterialFirstOperation.maxQtyToProd))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProd
		{
			get;
			set;
		}
		#endregion

		#region MaxQtyToProdNonCalcMatl
		///<inheritdoc cref="ProductionOrderBuildCapabilityMaterialFirstOperation.MaxQtyToProdNonCalcMatl"/>
		public abstract class maxQtyToProdNonCalcMatl : BqlDecimal.Field<maxQtyToProdNonCalcMatl> { }

		///<inheritdoc cref="ProductionOrderBuildCapabilityMaterialFirstOperation.MaxQtyToProdNonCalcMatl"/>
		[PXDBQuantity(BqlField = typeof(ProductionOrderBuildCapabilityMaterialFirstOperation.maxQtyToProdNonCalcMatl))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProdNonCalcMatl { get; set; }
		#endregion
	}

	/// <summary>
	/// Projection of AMProdItem, InventoryItem, INLocationStatusByCostCenter, INSiteStatusByCostCenter to build the Capacity Builder for the first operation
	/// </summary>
	[PXProjection(typeof(SelectFrom<AMProdMatl>
		.LeftJoin<AMProdItem>.On<AMProdMatl.orderType.IsEqual<AMProdItem.orderType>
			.And<AMProdMatl.prodOrdID.IsEqual<AMProdItem.prodOrdID>
			.And<AMProdMatl.operationID.IsEqual<AMProdItem.firstOperationID>>>>
		.LeftJoin<MaterialRequiredQtyFirstOperationProjection>.On<AMProdMatl.orderType.IsEqual<MaterialRequiredQtyFirstOperationProjection.orderType>
			.And<AMProdMatl.prodOrdID.IsEqual<MaterialRequiredQtyFirstOperationProjection.prodOrdID>
			.And<AMProdMatl.inventoryID.IsEqual<MaterialRequiredQtyFirstOperationProjection.inventoryID>>>>
		.LeftJoin<CostCenterAvailabilityCalculationFirstOperationProjection>.On<CostCenterAvailabilityCalculationFirstOperationProjection.orderType.IsEqual<AMProdMatl.orderType>
			.And<CostCenterAvailabilityCalculationFirstOperationProjection.prodOrdID.IsEqual<AMProdMatl.prodOrdID>
			.And<CostCenterAvailabilityCalculationFirstOperationProjection.inventoryID.IsEqual<AMProdMatl.inventoryID>>>>
		.AggregateTo<
			GroupBy<AMProdItem.orderType>,
			GroupBy<AMProdItem.prodOrdID>,
			GroupBy<AMProdMatl.operationID>,
			GroupBy<MaterialRequiredQtyFirstOperationProjection.totalQtyRequired>,
			GroupBy<MaterialRequiredQtyFirstOperationProjection.stkItem>,
			Min<CostCenterAvailabilityCalculationFirstOperationProjection.maxQtyToProd>,
			Max<CostCenterAvailabilityCalculationFirstOperationProjection.maxQtyToProdNonCalcMatl>
			>))]
	[PXCacheName("Production Order Build Capability Material")]
	public class ProductionOrderBuildCapabilityMaterialFirstOperation : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="AMProdItem.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="AMProdItem.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(AMProdItem.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="AMProdItem.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="AMProdItem.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(AMProdItem.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region QtyReq
		///<inheritdoc cref="AMProdMatl.QtyReq"/>
		public abstract class qtyReq : BqlDecimal.Field<qtyReq> { }

		///<inheritdoc cref="AMProdMatl.QtyReq"/>
		[PXDBQuantity(BqlField = typeof(AMProdMatl.qtyReq))]
		[PXUIField(DisplayName = "Qty Required", Visibility = PXUIVisibility.Visible)]
		public virtual decimal? QtyReq { get; set; }
		#endregion

		#region UOM
		/// <inheritdoc cref="AMProdMatl.UOM"/>
		public abstract class uOM : BqlString.Field<uOM> { }

		/// <inheritdoc cref="AMProdMatl.UOM"/>
		[PXDBString(6, IsUnicode = true, InputMask = ">aaaaaa", BqlField = typeof(AMProdMatl.uOM))]
		[PXUIField(DisplayName = "UOM", Visibility = PXUIVisibility.Visible)]
		public virtual string UOM { get; set; }
		#endregion

		#region QtyToProd
		///<inheritdoc cref="AMProdItem.QtytoProd"/>
		public abstract class qtyToProd : BqlDecimal.Field<qtyToProd> { }

		///<inheritdoc cref="AMProdItem.QtytoProd"/>
		[PXDBQuantity(BqlField = typeof(AMProdItem.qtytoProd))]
		[PXUIField(DisplayName = "Qty. to Produce")]
		public virtual decimal? QtyToProd { get; set; }
		#endregion

		#region CostCenterID
		///<inheritdoc cref="AMProdMatl.CostCenterID"/>
		public abstract class costCenterID : BqlInt.Field<costCenterID> { }
		///<inheritdoc cref="AMProdMatl.CostCenterID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.costCenterID))]
		public virtual int? CostCenterID
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		///<inheritdoc cref="AMProdMatl.ProjectID"/>
		public abstract class projectID : BqlInt.Field<projectID> { }

		///<inheritdoc cref="AMProdMatl.ProjectID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.projectID))]
		[PXUIField(DisplayName = "Project", Visible = true, Enabled = false)]
		public virtual int? ProjectID { get; set; }
		#endregion

		#region TaskID
		///<inheritdoc cref="AMProdMatl.TaskID"/>
		public abstract class taskID : BqlInt.Field<taskID> { }

		///<inheritdoc cref="AMProdMatl.TaskID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.taskID))]
		[PXUIField(DisplayName = "Task", Visible = false, Enabled = false)]
		public virtual int? TaskID { get; set; }
		#endregion

		#region MaxQtyToProdNonCalcMatl
		///<inheritdoc cref="CostCenterAvailabilityCalculationFirstOperationProjection.MaxQtyToProdNonCalcMatl"/>
		public abstract class maxQtyToProdNonCalcMatl : BqlDecimal.Field<maxQtyToProdNonCalcMatl> { }

		/// <summary>
		/// Max quantity to produce is qty required when max qty is null (non stock, vendor supplied scenarios)
		/// First Operation
		/// </summary>
		[PXQuantity()]
		[PXDBCalced(typeof(Switch<Case<Where<CostCenterAvailabilityCalculationFirstOperationProjection.maxQtyToProdNonCalcMatl, IsNull>,
			AMProdItem.qtytoProd>, CostCenterAvailabilityCalculationFirstOperationProjection.maxQtyToProdNonCalcMatl>), typeof(decimal))]

		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProdNonCalcMatl { get; set; }
		#endregion

		#region MaxQtyToProd
		///<inheritdoc cref="CostCenterAvailabilityCalculationFirstOperationProjection.MaxQtyToProd"/>
		public abstract class maxQtyToProd : BqlDecimal.Field<maxQtyToProd> { }

		///<inheritdoc cref="CostCenterAvailabilityCalculationFirstOperationProjection.MaxQtyToProd"/>
		[PXQuantity()]
		[PXDBCalced(typeof(Switch<Case<Where<CostCenterAvailabilityCalculationFirstOperationProjection.maxQtyToProd, IsNull>,
			AMProdItem.qtytoProd>, CostCenterAvailabilityCalculationFirstOperationProjection.maxQtyToProd>), typeof(decimal))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProd { get; set; }
		#endregion

		#region SiteID
		/// <inheritdoc cref="AMBomMatl.SiteID"/>
		public abstract class siteID : BqlInt.Field<siteID> { }

		/// <inheritdoc cref="AMProdMatl.SiteID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.siteID))]
		[PXUIField(DisplayName = "Warehouse", Visibility = PXUIVisibility.Visible, FieldClass = SiteAnyAttribute.DimensionName)]
		public virtual int? SiteID { get; set; }
		#endregion

		#region OperationID
		/// <inheritdoc cref="AMProdMatl.OperationID"/>
		public abstract class operationID : BqlInt.Field<operationID> { }

		/// <inheritdoc cref="AMProdMatl.OperationID"/>
		[OperationIDField(Visible = false, Enabled = false, BqlField = typeof(AMProdMatl.operationID))]
		public virtual int? OperationID { get; set; }
		#endregion
	}

	/// <summary>
	/// Availability for first operation of the production order
	/// </summary>
	[PXProjection(typeof(SelectFrom<DuplicateMaterialFirstOperationUOMAccumulation>
		.LeftJoin<AMProdItem>.On<DuplicateMaterialFirstOperationUOMAccumulation.orderType.IsEqual<AMProdItem.orderType>
			.And<DuplicateMaterialFirstOperationUOMAccumulation.prodOrdID.IsEqual<AMProdItem.prodOrdID>>
			.And<DuplicateMaterialFirstOperationUOMAccumulation.operationID.IsEqual<AMProdItem.firstOperationID>>>
		.LeftJoin<InventoryItem>.On<DuplicateMaterialFirstOperationUOMAccumulation.inventoryID.IsEqual<InventoryItem.inventoryID>>
		.LeftJoin<INSiteStatusByCostCenter>
			.On<DuplicateMaterialFirstOperationUOMAccumulation.inventoryID.IsEqual<INSiteStatusByCostCenter.inventoryID>
				.And<INSiteStatusByCostCenter.siteID.IsEqual<DuplicateMaterialFirstOperationUOMAccumulation.siteID>
				.And<INSiteStatusByCostCenter.costCenterID.IsEqual<DuplicateMaterialFirstOperationUOMAccumulation.costCenterID>>>>
		.LeftJoin<MaterialAllocatedQtyFirstOperationProjection>
				.On<DuplicateMaterialFirstOperationUOMAccumulation.orderType.IsEqual<MaterialAllocatedQtyFirstOperationProjection.orderType>
				.And<DuplicateMaterialFirstOperationUOMAccumulation.prodOrdID.IsEqual<MaterialAllocatedQtyFirstOperationProjection.prodOrdID>
				.And<DuplicateMaterialFirstOperationUOMAccumulation.inventoryID.IsEqual<MaterialAllocatedQtyFirstOperationProjection.inventoryID>>>>
		.AggregateTo<GroupBy<AMProdItem.orderType>,
			GroupBy<AMProdItem.prodOrdID>,
			GroupBy<INSiteStatusByCostCenter.qtyHardAvail>,
			GroupBy<DuplicateMaterialFirstOperationUOMAccumulation.totalQtyRequired>,
			GroupBy<AMProdItem.updateProject>,
			GroupBy<AMProdItem.qtytoProd>,
			GroupBy<MaterialAllocatedQtyFirstOperationProjection.baseQty>
			>))]
	[PXHidden]
	public class CostCenterAvailabilityCalculationFirstOperationProjection : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="DuplicateMaterialFirstOperationUOMAccumulation.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationUOMAccumulation.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(DuplicateMaterialFirstOperationUOMAccumulation.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="DuplicateMaterialFirstOperationUOMAccumulation.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationUOMAccumulation.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true,
			BqlField = typeof(DuplicateMaterialFirstOperationUOMAccumulation.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		///<inheritdoc cref="DuplicateMaterialFirstOperationUOMAccumulation.InventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationUOMAccumulation.InventoryID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialFirstOperationUOMAccumulation.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region UpdateProject
		///<inheritdoc cref="AMProdItem.UpdateProject"/>
		public abstract class updateProject : BqlBool.Field<updateProject> { }

		///<inheritdoc cref="AMProdItem.UpdateProject"/>
		[PXDefault(false)]
		[PXDBBool(BqlField = typeof(AMProdItem.updateProject))]
		[PXUIField(DisplayName = "Update Project")]
		public virtual bool? UpdateProject { get; set; }
		#endregion

		#region MaxQtyToProd
		/// <inheritdoc cref="MaxQtyToProd"/>
		public abstract class maxQtyToProd : BqlDecimal.Field<maxQtyToProd> { }

		/// <summary>
		/// Maximum number of products with the material
		/// </summary>
		[PXQuantity]
		[PXDBCalced(typeof(
				Div<Add<
					Switch<Case<Where<INSiteStatusByCostCenter.qtyHardAvail.IsNotNull>, INSiteStatusByCostCenter.qtyHardAvail>, Zero>,
					Switch<Case<Where<MaterialAllocatedQtyFirstOperationProjection.baseQty.IsNotNull>, MaterialAllocatedQtyFirstOperationProjection.baseQty>, Zero>>,
					Div<DuplicateMaterialFirstOperationUOMAccumulation.totalQtyRequired, AMProdItem.qtytoProd>>), typeof(decimal))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProd { get; set; }
		#endregion

		#region MaxQtyToProdNonCalcMatl
		/// <inheritdoc cref="MaxQtyToProdNonCalcMatl"/>
		public abstract class maxQtyToProdNonCalcMatl : BqlDecimal.Field<maxQtyToProdNonCalcMatl> { }

		/// <summary>
		/// Maximum number of products with the material
		/// </summary>
		[PXQuantity]
		[PXDBCalced(typeof(
				Div<Add<
					Switch<Case<Where<INSiteStatusByCostCenter.qtyHardAvail.IsNotNull>, INSiteStatusByCostCenter.qtyHardAvail>, Zero>,
					Switch<Case<Where<MaterialAllocatedQtyFirstOperationProjection.baseQty.IsNotNull>, MaterialAllocatedQtyFirstOperationProjection.baseQty>, Zero>>,
					Div<DuplicateMaterialFirstOperationUOMAccumulation.totalQtyRequired, AMProdItem.qtytoProd>>), typeof(decimal))]
		[PXUIField(DisplayName = "Max Qty. to Produce")]
		public virtual decimal? MaxQtyToProdNonCalcMatl { get; set; }
		#endregion
	}

	/// <summary>
	/// This projection handles material types which are not supposed to be part of the calculation for the first operation
	/// </summary>
	[PXProjection(typeof(SelectFrom<DuplicateMaterialFirstOperationAccumulation>
		.LeftJoin<InventoryItem>.On<DuplicateMaterialFirstOperationAccumulation.inventoryID.IsEqual<InventoryItem.inventoryID>>))]
	[PXHidden]
	public class MaterialRequiredQtyFirstOperationProjection : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.InventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.InventoryID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.inventoryID))]
		[PXUIField(DisplayName = "Inventory ID", Visibility = PXUIVisibility.Visible)]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region TotalQtyRequired
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.BaseTotalQtyRequired"/>
		public abstract class totalQtyRequired : PX.Data.BQL.BqlDecimal.Field<totalQtyRequired> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.BaseTotalQtyRequired"/>
		[PXDBQuantity(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.baseTotalQtyRequired))]
		[PXUIField(DisplayName = "Total Required", Enabled = false)]
		public virtual decimal? TotalQtyRequired { get; set; }

		#endregion

		#region FirstOperationTotalQtyRequired
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.BaseTotalQtyRequired"/>
		public abstract class firstOperationTotalQtyRequired : PX.Data.BQL.BqlDecimal.Field<firstOperationTotalQtyRequired> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.BaseTotalQtyRequired"/>
		[PXDBQuantity(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.baseTotalQtyRequired))]
		[PXUIField(DisplayName = "Total Required", Enabled = false)]
		public virtual decimal? FirstOperationTotalQtyRequired { get; set; }
		#endregion

		#region StkItem
		///<inheritdoc cref="InventoryItem.StkItem"/>
		[PXDBBool(BqlField = typeof(InventoryItem.stkItem))]
		[PXUIField(DisplayName = "Stock Item")]
		public virtual bool? StkItem { get; set; }
		///<inheritdoc cref="InventoryItem.StkItem"/>
		public abstract class stkItem : BqlBool.Field<stkItem> { }
		#endregion
	}

	/// <summary>
	/// Accumulate material quantities with UOM normaiation 
	/// </summary>
	[PXProjection(typeof(SelectFrom<DuplicateMaterialFirstOperationAccumulation>
		.AggregateTo<GroupBy<DuplicateMaterialFirstOperationAccumulation.orderType>,
			GroupBy<DuplicateMaterialFirstOperationAccumulation.prodOrdID>,
			GroupBy<DuplicateMaterialFirstOperationAccumulation.inventoryID>,
			GroupBy<DuplicateMaterialFirstOperationAccumulation.operationID>,
			Sum<DuplicateMaterialFirstOperationAccumulation.baseTotalQtyRequired>>))]
	[PXHidden]
	public class DuplicateMaterialFirstOperationUOMAccumulation : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region OperationID
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.OperationID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.operationID))]
		[PXUIField(DisplayName = "Operation ID")]
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.OperationID"/>
		public virtual int? OperationID { get; set; }
		#endregion

		#region InventoryID
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.InventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.InventoryID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.inventoryID))]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region SiteID
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.SiteID"/>
		public abstract class siteID : BqlInt.Field<siteID> { }

		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.SiteID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.siteID))]
		public virtual int? SiteID { get; set; }
		#endregion

		#region CostCenterID
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.CostCenterID"/>
		public abstract class costCenterID : BqlInt.Field<costCenterID> { }

		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.CostCenterID"/>
		[PXDBInt(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.costCenterID))]
		public virtual int? CostCenterID
		{
			get;
			set;
		}
		#endregion

		#region TotalQtyRequired
		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.baseTotalQtyRequired"/>
		public abstract class totalQtyRequired : PX.Data.BQL.BqlDecimal.Field<totalQtyRequired> { }

		///<inheritdoc cref="DuplicateMaterialFirstOperationAccumulation.baseTotalQtyRequired"/>
		[PXDBQuantity(BqlField = typeof(DuplicateMaterialFirstOperationAccumulation.baseTotalQtyRequired))]
		[PXUIField(DisplayName = "Total Required", Enabled = false)]
		public virtual decimal? TotalQtyRequired { get; set; }
		#endregion
	}

	/// <summary>
	/// Accumulate same inventory required qtys for the first operation
	/// </summary>
	[PXProjection(typeof(SelectFrom<AMProdMatl>
		.LeftJoin<InventoryItem>.On<AMProdMatl.FK.InventoryItem>
		.LeftJoin<AMProdItem>.On<AMProdItem.orderType.IsEqual<AMProdMatl.orderType>
			.And<AMProdItem.prodOrdID.IsEqual<AMProdMatl.prodOrdID>
			.And<AMProdItem.firstOperationID.IsEqual<AMProdMatl.operationID>>>>
		.Where<AMProdMatl.qtyReq.IsGreater<decimal0>
			.And<InventoryItem.stkItem.IsEqual<True>>
			.And<Brackets<AMProdMatl.materialType.IsEqual<AMMaterialType.regular>>
				.Or<Brackets<AMProdMatl.materialType.IsEqual<AMMaterialType.subcontract>
					.And<AMProdMatl.subcontractSource.IsNotEqual<AMSubcontractSource.vendorSupplied>>>>>>
		.AggregateTo<
			GroupBy<AMProdMatl.orderType>,
			GroupBy<AMProdMatl.prodOrdID>,
			GroupBy<AMProdMatl.operationID>,
			GroupBy<AMProdMatl.inventoryID>,
			GroupBy<AMProdMatl.siteID>,
			Sum<AMProdMatl.baseTotalQtyRequired>>))]
	[PXHidden]
	public class DuplicateMaterialFirstOperationAccumulation : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="AMProdMatl.OrderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="AMProdMatl.OrderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(AMProdMatl.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType{ get; set; }
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="AMProdMatl.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="AMProdMatl.ProdOrdID"/>
		[PXDBString(19, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCCCCCC", IsKey = true, BqlField = typeof(AMProdMatl.prodOrdID))]
		[PXUIField(DisplayName = "Production Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ProdOrdID{ get; set; }
		#endregion

		#region OperationID
		public abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }
		///<inheritdoc cref="AMProdMatl.OperationID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.operationID))]
		///<inheritdoc cref="AMProdMatl.OperationID"/>
		public virtual int? OperationID { get; set; }
		#endregion

		#region InventoryID
		///<inheritdoc cref="AMProdMatl.InventoryID"/>
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		///<inheritdoc cref="AMProdMatl.InventoryID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.inventoryID))]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region SiteID
		///<inheritdoc cref="AMProdMatl.SiteID"/>
		public abstract class siteID : BqlInt.Field<siteID> { }

		///<inheritdoc cref="AMProdMatl.SiteID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.siteID))]
		public virtual int? SiteID { get; set; }
		#endregion

		#region CostCenterID
		///<inheritdoc cref="AMProdMatl.CostCenterID"/>
		public abstract class costCenterID : BqlInt.Field<costCenterID> { }

		///<inheritdoc cref="AMProdMatl.CostCenterID"/>
		[PXDBInt(BqlField = typeof(AMProdMatl.costCenterID))]
		public virtual int? CostCenterID { get; set; }
		#endregion

		#region TotalQtyRequired
		///<inheritdoc cref="AMProdMatl.BaseTotalQtyRequired"/>
		public abstract class baseTotalQtyRequired : PX.Data.BQL.BqlDecimal.Field<baseTotalQtyRequired> { }

		///<inheritdoc cref="AMProdMatl.BaseTotalQtyRequired"/>
		[PXDBQuantity(BqlField = typeof(AMProdMatl.baseTotalQtyRequired))]
		[PXUIField(DisplayName = "Total Required", Enabled = false)]
		public virtual decimal? BaseTotalQtyRequired { get; set; }
		#endregion
	}

	/// <summary>
	/// This projection handles allocated material Qty calculation for the first operation
	/// </summary>
	[PXProjection(typeof(SelectFrom<AMProdMatlSplit>
		.LeftJoin<INItemPlan>.On<AMProdMatlSplit.planID.IsEqual<INItemPlan.planID>>
		.LeftJoin<AMProdItem>.On<AMProdItem.orderType.IsEqual<AMProdMatlSplit.orderType>
			.And<AMProdItem.prodOrdID.IsEqual<AMProdMatlSplit.prodOrdID>
			.And<AMProdItem.firstOperationID.IsEqual<AMProdMatlSplit.operationID>>>>
		.Where<AMProdMatlSplit.isAllocated.IsEqual<True>>
		.AggregateTo<GroupBy<AMProdMatlSplit.orderType>,
			GroupBy<AMProdMatlSplit.prodOrdID>,
			GroupBy<AMProdMatlSplit.inventoryID>,
			Sum<AMProdMatlSplit.baseQty>>
	))]
	[PXHidden]
	public class MaterialAllocatedQtyFirstOperationProjection : PXBqlTable, IBqlTable
	{
		#region OrderType
		///<inheritdoc cref="AMProdMatlSplit.orderType"/>
		public abstract class orderType : BqlString.Field<orderType> { }
		///<inheritdoc cref="AMProdMatlSplit.orderType"/>
		[PXDBString(2, IsUnicode = true, BqlField = typeof(AMProdMatlSplit.orderType))]
		[PXUIField(DisplayName = "Order Type")]
		public virtual string OrderType
		{
			get;
			set;
		}
		#endregion

		#region ProdOrdID
		///<inheritdoc cref="AMProdMatlSplit.ProdOrdID"/>
		public abstract class prodOrdID : BqlString.Field<prodOrdID> { }
		///<inheritdoc cref="AMProdMatlSplit.ProdOrdID"/>
		[PXDBString(IsKey = true, BqlField = typeof(AMProdMatlSplit.prodOrdID))]
		public virtual string ProdOrdID
		{
			get;
			set;
		}
		#endregion

		#region InventoryID
		///<inheritdoc cref="AMProdMatlSplit.InventoryID"/>
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		///<inheritdoc cref="AMProdMatlSplit.InventoryID"/>
		[Inventory(Enabled = false, BqlField = typeof(AMProdMatlSplit.inventoryID))]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region BaseQty
		///<inheritdoc cref="AMProdMatlSplit.BaseQty"/>
		public abstract class baseQty : PX.Data.BQL.BqlDecimal.Field<baseQty> { }
		///<inheritdoc cref="AMProdMatlSplit.BaseQty"/>
		[PXDBQuantity(BqlField = typeof(AMProdMatlSplit.baseQty))]
		public virtual decimal? BaseQty { get; set; }
		#endregion
	}
	#endregion
}
