using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.SO;
using System;
using System.Collections;
using static PX.Objects.PO.POOrderEntry;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Manufacturing extension for purchase order entry
	/// to view Production to Purchase demands
	/// </summary>
	public class PurchaseToProdLinksExt : PXGraphExtension<POOrderEntryAMExtension, POOrderEntry>
	{
		public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
        }

		protected virtual IEnumerable fixedDemand()
		{
			POLine poLine = Base.Transactions.Current;
			if(poLine == null) yield return null;

			if(poLine != null && Base.IsLinkedToSO(poLine))
			{
				var soDemands = Base.QuickSelect(Base.FixedDemand.View.BqlSelect);
				foreach(SOLineSplit3 soDemand in soDemands)
				{
					yield return soDemand;
				}
			}

			if(poLine != null && (poLine.LineType == POLineType.GoodsForManufacturing || poLine.LineType == POLineType.NonStockForManufacturing))
			{
				foreach(PXResult<AMProdMatlSplit, AMProdMatl> prodDemand in PXSelectJoin<AMProdMatlSplit,
							InnerJoin<AMProdMatl, On<AMProdMatlSplit.orderType, Equal<AMProdMatl.orderType>,
								And<AMProdMatlSplit.prodOrdID, Equal<AMProdMatl.prodOrdID>,
								And<AMProdMatlSplit.operationID, Equal<AMProdMatl.operationID>,
								And<AMProdMatlSplit.lineID, Equal<AMProdMatl.lineID>>>>>>,
							Where<AMProdMatlSplit.pOOrderType, Equal<Required<AMProdMatlSplit.pOOrderType>>,
								And<AMProdMatlSplit.pOOrderNbr, Equal<Required<AMProdMatlSplit.pOOrderNbr>>,
								And<AMProdMatlSplit.pOLineNbr, Equal<Required<AMProdMatlSplit.pOLineNbr>>,
								And<AMProdMatlSplit.pOReceiptNbr, IsNull,
								And<AMProdMatlSplit.pOReceiptType, IsNull>>>>>>.Select(Base, poLine.OrderType, poLine.OrderNbr, poLine.LineNbr))
				{
					AMProdMatlSplit matlSplit = prodDemand;
					AMProdMatl matl = prodDemand;
					UomHelper.TryConvertFromBaseQty<AMProdMatlSplit.inventoryID>(Base1.ProdMatlSplits.Cache, matlSplit, matl?.UOM, matlSplit?.BaseQty?? 0m, out decimal? resultQty);

					var fixedDemand = new SOLineSplit3();
					fixedDemand.POUOM = poLine.UOM;
					fixedDemand.POUOMOrderQty = poLine.OrderQty;
					fixedDemand.UOM = resultQty != null? matl?.UOM: matlSplit.UOM;
					fixedDemand.OrderQty = resultQty?? matlSplit?.Qty;
					fixedDemand.RequestDate = matlSplit?.TranDate;
					fixedDemand.SiteID = matlSplit?.SiteID;

					var fixedDemandExt = Base.FixedDemand.Cache.GetExtension<POToProdDemand>(fixedDemand);
					fixedDemandExt.ProdOrderType = matlSplit?.OrderType;
					fixedDemandExt.ProdOrdID = matlSplit?.ProdOrdID;
					fixedDemandExt.ProdLineNbr = matlSplit?.LineID;
					fixedDemandExt.ProdSplitLineNbr = matlSplit?.SplitLineNbr;
					fixedDemandExt.QtyRemaining = matl?.QtyRemaining;
					fixedDemandExt.MatlStatus = matl?.StatusID;
					yield return fixedDemand;
				}
			}
		}

		public PXAction<POOrder> ViewDemandPnl;
		[PXUIField(
			DisplayName = "View Demand",
			MapEnableRights = PXCacheRights.Select,
			MapViewRights = PXCacheRights.Select,
			Visible = false)]
		[PXLookupButton]
		public virtual IEnumerable viewDemandPnl(PXAdapter adapter)
		{
			POLine row = (POLine)Base.Transactions.Current;
			SOLineSplit3 demand = Base.FixedDemand.Current;
			if (demand == null || row == null)
				return adapter.Get();

			bool isSOLinked = row != null && Base.IsLinkedToSO(row);
			if (isSOLinked)
			{
				SOOrder order = SOOrder.PK.Find(Base, demand.OrderType, demand.OrderNbr);
				PXRedirectHelper.TryRedirect(Base.Caches[typeof(SOOrder)], order, "View Demand", PXRedirectHelper.WindowMode.New);
			}
			else
			{
				var demandExt = Base.FixedDemand.Cache.GetExtension<POToProdDemand>(demand);
				AMProdItem prodItem = AMProdItem.PK.Find(Base, demandExt?.ProdOrderType, demandExt?.ProdOrdID);
				ProdDetail prodDetail = PXGraph.CreateInstance<ProdDetail>();
				prodDetail.ProdItemRecords.Current = prodItem;
				throw new PXRedirectRequiredException(prodDetail, true, string.Empty);
			}
			return adapter.Get();
		}

		/// Overrides <seealso cref="POOrderEntry.ViewDemand(PXAdapter)"/>
		[PXOverride]
		public IEnumerable ViewDemand(PXAdapter adapter,
			Func<PXAdapter, IEnumerable> base_ViewDemand)
		{
			Base.FixedDemand.AskExt();
			return adapter.Get();
		}

		/// Overrides <seealso cref="POOrderEntry.SOLineSplit3_POUOM_FieldSelecting(PXCache, PXFieldSelectingEventArgs)"/>
		[PXOverride]
		public void SOLineSplit3_POUOM_FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e,
			PXFieldSelecting base_SOLineSplit3_POUOM_FieldSelecting)
		{
			POLine row = (POLine)Base.Transactions.Current;
			bool isSOLinked = row != null && Base.IsLinkedToSO(row);
			if (isSOLinked)
			{
				base_SOLineSplit3_POUOM_FieldSelecting(sender, e);
				return;
			}
		}

		/// Overrides <seealso cref="POOrderEntry.SOLineSplit3_POUOMOrderQty_FieldSelecting(PXCache, PXFieldSelectingEventArgs)"/>
		[PXOverride]
		public void SOLineSplit3_POUOMOrderQty_FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e,
			PXFieldSelecting base_SOLineSplit3_POUOMOrderQty_FieldSelecting)
		{
			POLine row = (POLine)Base.Transactions.Current;
			bool isSOLinked = row != null && Base.IsLinkedToSO(row);
			if (isSOLinked)
			{
				base_SOLineSplit3_POUOMOrderQty_FieldSelecting(sender, e);
				return;
			}
		}

		protected virtual void _(Events.RowSelected<SOLineSplit3> e)
		{
			POLine row = (POLine)Base.Transactions.Current;

			bool isSOLinked = row != null && Base.IsLinkedToSO(row);
			bool isProdLinked = row != null && POOrderEntryAMExtension.IsMfgLineType(row.LineType);

			e.Cache.AdjustUI(null)
				.For<SOLineSplit3.orderType>(attr => attr.Visible = isSOLinked)
					.SameFor<SOLineSplit3.orderNbr>()
					.SameFor<SOLineSplit3.lineNbr>()
					.SameFor<SOLineSplit3.splitLineNbr>()
					.SameFor<SOLineSplit3.active>()
					.SameFor<SOLineSplit3.customerID>()
				.For<POToProdDemand.prodOrderType>(attr => attr.Visible = isProdLinked)
					.SameFor<POToProdDemand.prodOrdID>()
					.SameFor<POToProdDemand.prodLineNbr>()
					.SameFor<POToProdDemand.prodSplitLineNbr>()
					.SameFor<POToProdDemand.matlStatus>()
					.SameFor<POToProdDemand.qtyRemaining>();

			if(isProdLinked)
			{
				e.Cache.AdjustUI(null).ForAllFields(attr => attr.Enabled = false);
			}
		}

		/// <summary>
		/// Extension of the SOLineSplit3 DAC to display Production To Purchase demands
		/// in the View Demands panel in the grid section of the Purchase Order screen.
		/// </summary>
		[Serializable]
		[PXCacheName(Messages.ProductionMatlSplit)]
		public sealed class POToProdDemand : PXCacheExtension<SOLineSplit3>
		{
			public static bool IsActive()
			{
				return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
			}
			#region ProdOrderType
			public abstract class prodOrderType : PX.Data.BQL.BqlString.Field<prodOrderType> { }
			protected String _ProdOrderType;
			/// <summary>
			/// <inheritdoc cref="AMProdMatlSplit.OrderType"/>
			/// </summary>
			[AMOrderTypeField(DisplayName = "Prod. Order Type", Enabled = false, Visible = false)]
			public String ProdOrderType
			{
				get
				{
					return this._ProdOrderType;
				}
				set
				{
					this._ProdOrderType = value;
				}
			}
			#endregion
			#region ProdOrdID
			public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }
			protected String _ProdOrdID;
			/// <summary>
			/// <inheritdoc cref="AMProdMatlSplit.ProdOrdID"/>
			/// </summary>
			[ProductionNbr(Visible = false, Enabled = false)]
			[ProductionOrderSelector(typeof(POToProdDemand.prodOrderType), true, ValidateValue = false)]
			public String ProdOrdID
			{
				get
				{
					return this._ProdOrdID;
				}
				set
				{
					this._ProdOrdID = value;
				}
			}
			#endregion
			#region ProdOperationID
			public abstract class prodOperationID : PX.Data.BQL.BqlInt.Field<prodOperationID> { }
			protected Int32? _ProdOperationID;
			/// <summary>
			/// <inheritdoc cref="AMProdMatlSplit.OperationID"/>
			/// </summary>
			[OperationIDField(Visible = false, Enabled = false)]
			public Int32? ProdOperationID
			{
				get
				{
					return this._ProdOperationID;
				}
				set
				{
					this._ProdOperationID = value;
				}
			}
			#endregion
			#region ProdLineNbr
			public abstract class prodLineNbr : PX.Data.BQL.BqlInt.Field<prodLineNbr> { }
			protected Int32? _ProdLineNbr;
			/// <summary>
			/// <inheritdoc cref="AMProdMatlSplit.LineID"/>
			/// </summary>
			[PXInt()]
			public Int32? ProdLineNbr
			{
				get
				{
					return this._ProdLineNbr;
				}
				set
				{
					this._ProdLineNbr = value;
				}
			}
			#endregion
			#region ProdSplitLineNbr
			public abstract class prodSplitLineNbr : PX.Data.BQL.BqlInt.Field<prodSplitLineNbr> { }
			protected Int32? _ProdSplitLineNbr;
			/// <summary>
			/// <inheritdoc cref="AMProdMatlSplit.SplitLineNbr"/>
			/// </summary>
			[PXInt()]
			public Int32? ProdSplitLineNbr
			{
				get
				{
					return this._ProdSplitLineNbr;
				}
				set
				{
					this._ProdSplitLineNbr = value;
				}
			}
			#endregion
			#region QtyRemaining
			public abstract class qtyRemaining : PX.Data.BQL.BqlDecimal.Field<qtyRemaining> { }
			protected Decimal? _QtyRemaining;
			/// <summary>
			/// <inheritdoc cref="AMProdMatl.QtyRemaining"/>
			/// </summary>
			[PXQuantity()]
			[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
			[PXUIField(DisplayName = "Qty Remaining", Enabled = false, Visible = false)]
			public Decimal? QtyRemaining
			{
				get
				{
					return this._QtyRemaining;
				}
				set
				{
					this._QtyRemaining = value;
				}
			}
			#endregion
			#region MatlStatus
			public abstract class matlStatus : PX.Data.BQL.BqlString.Field<matlStatus> { }
			protected String _MatlStatus;
			/// <summary>
			/// <inheritdoc cref="AMProdMatl.StatusID"/>
			/// </summary>
			[PXString()]
			[PXUIField(DisplayName = "Material Status", Enabled = false, Visible = false)]
			[ProductionOrderStatus.List]
			public String MatlStatus
			{
				get
				{
					return this._MatlStatus;
				}
				set
				{
					this._MatlStatus = value;
				}
			}
			#endregion
		}
	}
}
