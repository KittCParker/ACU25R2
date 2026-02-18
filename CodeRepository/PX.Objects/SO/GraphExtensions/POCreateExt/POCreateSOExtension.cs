using System;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.Common.DAC;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.SO.GraphExtensions;

namespace PX.Objects.SO.POCreateExt
{
	/// <summary>
	/// An extension of the <see cref="POCreate"/> graph that supports additional functionality
	/// related to sales orders and special order processing.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class POCreateSOExtension : PXGraphExtension<POCreate>
	{
		public override void Initialize()
		{
			base.Initialize();

			Base.FixedDemand.Join<
				LeftJoin<SOLineSplit, On<SOLineSplit.planID.IsEqual<POFixedDemand.planID>>,
				LeftJoin<SOLine, On<SOLineSplit.FK.OrderLine>,
				LeftJoin<SOOrder, On<
					SOLine.FK.Order.
					And<SOOrder.noteID.IsEqual<POFixedDemand.refNoteID>>.
					And<SOOrder.status.IsIn<SOOrderStatus.backOrder, SOOrderStatus.open, SOOrderStatus.shipping>>>,
				LeftJoin<DropShipLink, On<DropShipLink.FK.SOLine>>>>>
			>();
			Base.FixedDemand.WhereAnd<Where<
				Brackets<
					SOxPOCreateFilter.customerID.FromCurrent.IsNull.
					Or<SOOrder.customerID.IsEqual<SOxPOCreateFilter.customerID.FromCurrent>>.
					Or<SOOrder.orderNbr.IsNull>>.
				And<
					SOxPOCreateFilter.orderType.FromCurrent.IsNull.
					Or<SOOrder.orderType.IsEqual<SOxPOCreateFilter.orderType.FromCurrent>>>.
				And<
					SOxPOCreateFilter.orderNbr.FromCurrent.IsNull.
					Or<SOOrder.orderNbr.IsEqual<SOxPOCreateFilter.orderNbr.FromCurrent>>>.
				And<
					SOLineSplit.orderType.IsNull.
					Or<SOLineSplit.behavior.IsNotEqual<SOBehavior.bL>>.
					Or<SOLineSplit.pOCreateDate.IsLessEqual<POCreate.POCreateFilter.purchDate.FromCurrent>>>.
				And<
					POFixedDemand.supplyPlanID.IsNull.
					And<SOLineSplit.pONbr.IsNull>.
					And<POFixedDemand.planType.IsNotIn<INPlanConstants.plan6B, INPlanConstants.plan6E>>.
					Or<SOLineSplit.pONbr.IsNotNull>.
					And<POFixedDemand.planType.IsIn<INPlanConstants.plan6B, INPlanConstants.plan6E>>>.
				And<
					POFixedDemand.planType.IsNotIn<INPlanConstants.plan6D, INPlanConstants.plan6E>.
					Or<
						SOLineSplit.baseShippedQty.IsEqual<decimal0>.
						And<DropShipLink.sOLineNbr.IsNull>.
						And<SOLine.isLegacyDropShip.IsEqual<False>>>>
			>>();

			PXUIFieldAttribute.SetDisplayName<SOLine.unitPrice>(Base.Caches<SOLine>(), PO.Messages.CustomerPrice);
			PXUIFieldAttribute.SetDisplayName<SOLine.uOM>(Base.Caches<SOLine>(), PO.Messages.CustomerPriceUOM);
			PXUIFieldAttribute.SetDisplayName<CR.BAccountR.acctName>(Base.Caches<CR.BAccountR>(), PO.Messages.CustomerAcctName);
			PXUIFieldAttribute.SetDisplayName<SOOrder.customerLocationID>(Base.Caches<SOOrder>(), PO.Messages.CustomerLocationID);
		}

		protected virtual void _(Events.FieldDefaulting<POFixedDemand, POFixedDemand.curyID, string> e)
		{
			if (e.Row.GetExtension<POFixedDemand, SOxPOFixedDemand>().IsSpecialOrder == true)
			{
				SOOrder soorder = PXSelect<SOOrder, Where<SOOrder.noteID, Equal<Required<SOOrder.noteID>>>>.Select(Base, e.Row.RefNoteID);
				e.NewValue = soorder.CuryID;
				e.Cancel = true;
			}
		}

		/// Overrides <seealso cref="POCreate.GetFixedDemandFieldScope"/>
		[PXOverride]
		public IEnumerable<Type> GetFixedDemandFieldScope(
			Func<IEnumerable<Type>> base_GetFixedDemandFieldScope)
		{
			return base_GetFixedDemandFieldScope().Concat(new[]
			{
				typeof(SOOrder.orderType),
				typeof(SOOrder.orderNbr),
				typeof(SOOrder.customerID),
				typeof(SOOrder.customerLocationID),
				typeof(SOOrder.noteID),
				typeof(SOOrder.curyID),
				typeof(SOOrder.branchID),

				typeof(SOLine.orderType),
				typeof(SOLine.orderNbr),
				typeof(SOLine.lineNbr),
				typeof(SOLine.sortOrder),
				typeof(SOLine.unitPrice),
				typeof(SOLine.inventoryID),
				typeof(SOLine.uOM),
				typeof(SOLine.noteID),
				typeof(SOLine.projectID),
				typeof(SOLine.curyUnitCost),
				typeof(SOLine.isSpecialOrder),
				typeof(SOLine.requestDate),
				typeof(SOLine.pOSource),
				typeof(SOLine.lineSign),
				typeof(SOLine.openQty),

				typeof(SOLineSplit.uOM),
				typeof(SOLineSplit.qty),
				typeof(SOLineSplit.pOSiteID),
			});
		}

		/// Overrides <seealso cref="POCreate.EnumerateAndPrepareFixedDemandRow(PXResult{POFixedDemand})"/>
		[PXOverride]
		public void EnumerateAndPrepareFixedDemandRow(PXResult<POFixedDemand> record,
			Action<PXResult<POFixedDemand>> base_EnumerateAndPrepareFixedDemandRow)
		{
			var demand = PXResult.Unwrap<POFixedDemand>(record);

			var soorder = PXResult.Unwrap<SOOrder>(record);
			var soline = PXResult.Unwrap<SOLine>(record);
			var sosplit = PXResult.Unwrap<SOLineSplit>(record);

			var soPart = demand.GetExtension<POFixedDemand, SOxPOFixedDemand>();
			soPart.SalesBranchID = soorder?.BranchID;
			soPart.SalesCustomerID = soorder?.CustomerID;
			soPart.IsSpecialOrder = soline?.IsSpecialOrder;

			demand.DemandProjectID = soline?.ProjectID;
			demand.NoteID = soline?.NoteID;

			if (demand.PlanType.IsIn(INPlanConstants.Plan6D, INPlanConstants.Plan6E))
				demand.RequestedDate = soline?.RequestDate;

			if (soline?.POSource == INReplenishmentSource.DropShipToOrder)
			{
				demand.DemandUOM = soline.UOM;
				demand.PlanUnitQty = soline.LineSign * soline.OpenQty;
			}
			else if (soline?.IsSpecialOrder == true)
			{
				demand.DemandUOM = sosplit.UOM;
				demand.OrderQty = sosplit.Qty;
				demand.CuryID = soorder.CuryID;
				demand.EffPrice = soline.CuryUnitCost;
			}

			if (sosplit?.POSiteID != null)
				demand.POSiteID = sosplit.POSiteID;

			base_EnumerateAndPrepareFixedDemandRow(record);
		}

		/// Overrides <seealso cref="POCreate.GetSorterString(PXResult{POFixedDemand})"/>
		[PXOverride]
		public string GetSorterString(PXResult<POFixedDemand> record,
			Func<PXResult<POFixedDemand>, string> base_GetSorterString)
		{
			var demand = PXResult.Unwrap<POFixedDemand>(record);

			if (demand.PlanType == INPlanConstants.Plan90)
			{
				var item = InventoryItem.PK.Find(Base, demand.InventoryID);
				return string.Format("ZZ.{0}", item?.InventoryCD ?? string.Empty);
			}
			else if (PXResult.Unwrap<SOLine>(record) is { } soline && soline.OrderNbr != null)
			{
				return string.Format("{0}.{1}.{2:D7}", soline.OrderType, soline.OrderNbr, soline.SortOrder ?? 0);
			}

			return base_GetSorterString(record);
		}

		/// Overrides <seealso cref="POCreate.TryRedirectToRelatedDocument(Guid?)"/>
		[PXOverride]
		public void TryRedirectToRelatedDocument(Guid? refNoteID,
			Action<Guid?> base_TryRedirectToRelatedDocument)
		{
			SOOrder doc = SelectFrom<SOOrder>.Where<SOOrder.noteID.IsEqual<@P.AsGuid>>.View.Select(Base, refNoteID);

			if (doc != null)
			{
				SOOrderEntry graph = PXGraph.CreateInstance<SOOrderEntry>();
				graph.Document.Current = doc;
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);
			}

			base_TryRedirectToRelatedDocument(refNoteID);
		}

		/// Overrides <seealso cref="POCreate.RecalculateEffPrice(POFixedDemand, Func{int?, Vendor}, Func{int?, POVendorInventory})"/>
		[PXOverride]
		public void RecalculateEffPrice(POFixedDemand demand, Func<int?, Vendor> getVendor, Func<int?, POVendorInventory> getVendorInventory,
			Action<POFixedDemand, Func<int?, Vendor>, Func<int?, POVendorInventory>> base_RecalculateEffPrice)
		{
			if (demand.GetExtension<POFixedDemand, SOxPOFixedDemand>().IsSpecialOrder == true)
				base_RecalculateEffPrice(demand, viid => null, getVendorInventory); // suppress vendor to prevent calling to APVendorPriceMaint.CalculateCuryUnitCost
			else
				base_RecalculateEffPrice(demand, getVendor, getVendorInventory);
		}

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class SpecialOrderCurrencyError : SpecialOrderCurrencyError<POCreate>
		{
			protected virtual void _(Events.RowSelected<POFixedDemand> e)
			{
				if (e.Row?.GetExtension<POFixedDemand, SOxPOFixedDemand>().IsSpecialOrder == true && PXUIFieldAttribute.GetErrorOnly<POFixedDemand.vendorID>(e.Cache, e.Row) == null)
					PXUIFieldAttribute.SetWarning<POFixedDemand.vendorID>(e.Cache, e.Row,
						GetSpecialOrderCurrencyError(e.Row.CuryID, e.Row.VendorID, Base.Filter.Current.BranchID, false));
			}
		}
	}

	/// <summary>
	/// Holds SO related fields of the <see cref="POCreate.POCreateFilter"/> filter object.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public sealed class SOxPOCreateFilter : PXCacheExtension<POCreate.POCreateFilter>
	{
		#region CustomerID
		/// <summary>
		/// The field is used to filter demands by <see cref="SOOrder.CustomerID"/>.
		/// </summary>
		[Customer]
		public int? CustomerID { get; set; }
		public abstract class customerID : BqlInt.Field<customerID> { }
		#endregion
		#region OrderType
		/// <summary>
		/// The field is used to filter demands by <see cref="SOOrder.OrderType"/>.
		/// </summary>
		[PXDBString(2, IsFixed = true, InputMask = ">aa")]
		[PXSelector(typeof(SearchFor<SOOrderType.orderType>.Where<SOOrderType.active.IsEqual<True>>))]
		[PXUIField(DisplayName = "Order Type", Visibility = PXUIVisibility.SelectorVisible)]
		public string OrderType { get; set; }
		public abstract class orderType : BqlString.Field<orderType> { }
		#endregion
		#region OrderNbr
		/// <summary>
		/// The field is used to filter demands by <see cref="SOOrder.OrderNbr"/>.
		/// </summary>
		[PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[SO.RefNbr(typeof(
			SelectFrom<SOOrder>.
			LeftJoin<Customer>.On<
				SOOrder.customerID.IsEqual<Customer.bAccountID>.
				And<MatchUserFor<Customer>>>.
			SingleTableOnly.
			Where<
				SOOrder.orderType.IsEqual<orderType.AsOptional>.
				And<
					SOOrder.orderType.IsEqual<SOOrderTypeConstants.transferOrder>.
					Or<Customer.bAccountID.IsNotNull>>>.
			OrderBy<SOOrder.orderNbr.Desc>.
			SearchFor<SOOrder.orderNbr>))]
		[PXFormula(typeof(Default<orderType>))]
		[PXUIField(DisplayName = "Order Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
		public String OrderNbr { get; set; }
		public abstract class orderNbr : BqlString.Field<orderNbr> { }
		#endregion
	}

	/// <summary>
	/// Holds SO related fields of the <see cref="POFixedDemand"/> object.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public sealed class SOxPOFixedDemand : PXCacheExtension<POFixedDemand>
	{
		#region VendorID
		/// <inheritdoc cref="POFixedDemand.VendorID"/>
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<
			Brackets<
				salesCustomerID.FromCurrent.IsNull.
				Or<Vendor.bAccountID.IsNotEqual<salesCustomerID.FromCurrent>>>.
			And<
				GL.BranchAlias.branchID.IsNull.
				Or<salesBranchID.FromCurrent.IsNull>.
				Or<GL.BranchAlias.branchID.IsNotEqual<salesBranchID.FromCurrent>>>>),
			Messages.IntercompanyInvalidPOtoSOVendor)]
		public int? VendorID { get; set; }
		public abstract class vendorID : BqlInt.Field<vendorID> { }
		#endregion

		#region SOOrder Part
		#region SalesBranchID
		/// <inheritdoc cref="SOOrder.BranchID"/>
		[PXInt]
		public int? SalesBranchID { get; set; }
		public abstract class salesBranchID : BqlInt.Field<salesBranchID> { }
		#endregion
		#region SalesCustomerID
		/// <inheritdoc cref="SOOrder.CustomerID"/>
		[PXInt]
		[PXSelector(typeof(Search<CR.BAccountR.bAccountID, Where<True, Equal<True>>>),
			DescriptionField = typeof(CR.BAccountR.acctName),
			SubstituteKey = typeof(CR.BAccountR.acctCD))]
		[PXUIField(DisplayName = "Customer", Enabled = false)]
		public int? SalesCustomerID { get; set; }
		public abstract class salesCustomerID : BqlInt.Field<salesCustomerID> { }
		#endregion
		#endregion
		#region SOLine Part
		#region IsSpecialOrder
		/// <inheritdoc cref="SOLine.IsSpecialOrder"/>
		[PXBool]
		public bool? IsSpecialOrder { get; set; }
		public abstract class isSpecialOrder : BqlBool.Field<isSpecialOrder> { }
		#endregion
		#endregion
	}
}
