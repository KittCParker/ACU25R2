using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PX.Common;
using PX.Data;
using PX.Objects.AR;

namespace PX.Objects.SO.GraphExtensions.SOInvoiceEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class UpdateSOOrder : PXGraphExtension<SOInvoiceEntry>
	{
		public PXSelect<SOLine2> soline;
		public PXSelect<SOMiscLine2> somiscline;
		public PXSelect<SOTax> sotax;
		public PXSelect<SOTaxTran> sotaxtran;
		public PXSelect<SOOrder> soorder;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXParent(typeof(Select<SOLine2, Where<SOLine2.orderType, Equal<Current<ARTran.sOOrderType>>, And<SOLine2.orderNbr, Equal<Current<ARTran.sOOrderNbr>>, And<SOLine2.lineNbr, Equal<Current<ARTran.sOOrderLineNbr>>>>>>), LeaveChildren = true)]
		[PXParent(typeof(Select<SOMiscLine2, Where<SOMiscLine2.orderType, Equal<Current<ARTran.sOOrderType>>, And<SOMiscLine2.orderNbr, Equal<Current<ARTran.sOOrderNbr>>, And<SOMiscLine2.lineNbr, Equal<Current<ARTran.sOOrderLineNbr>>>>>>), LeaveChildren = true)]
		protected virtual void ARTran_SOOrderLineNbr_CacheAttached(PXCache sender)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUnboundFormula(typeof(BaseBilledQtyFormula), typeof(AddCalc<SOLine2.baseBilledQty>), EnableAggregation = false)]
		[PXUnboundFormula(typeof(BaseBilledQtyFormula), typeof(SubCalc<SOLine2.baseUnbilledQty>), EnableAggregation = false)]
		[PXUnboundFormula(typeof(BaseBilledQtyFormula), typeof(AddCalc<SOMiscLine2.baseBilledQty>), EnableAggregation = false)]
		[PXUnboundFormula(typeof(BaseBilledQtyFormula), typeof(SubCalc<SOMiscLine2.baseUnbilledQty>), EnableAggregation = false)]
		protected virtual void ARTran_BaseQty_CacheAttached(PXCache sender)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUnboundFormula(typeof(CuryBilledAmtFormula), typeof(AddCalc<SOMiscLine2.curyBilledAmt>), EnableAggregation = false)]
		[PXUnboundFormula(typeof(CuryBilledAmtFormula), typeof(SubCalc<SOMiscLine2.curyUnbilledAmt>), EnableAggregation = false)]
		protected virtual void ARTran_CuryTranAmt_CacheAttached(PXCache sender)
		{
		}

		/// Overrides <seealso cref="SOInvoiceEntry.ARTran_RowDeleted(PXCache, PXRowDeletedEventArgs)"/>
		[PXOverride]
		public void ARTran_RowDeleted(PXCache sender, PXRowDeletedEventArgs e,
			PXRowDeleted base_ARTran_RowDeleted) // TODO: use a regular event handler
		{
			base_ARTran_RowDeleted(sender, e);

			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, null, e.Row, typeof(SOLine2.baseBilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, null, e.Row, typeof(SOLine2.baseUnbilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, null, e.Row, typeof(SOMiscLine2.baseBilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, null, e.Row, typeof(SOMiscLine2.baseUnbilledQty));

			PXFormulaAttribute.CalcAggregate<ARTran.curyTranAmt>(sender, null, e.Row, typeof(SOMiscLine2.curyBilledAmt));
			PXFormulaAttribute.CalcAggregate<ARTran.curyTranAmt>(sender, null, e.Row, typeof(SOMiscLine2.curyUnbilledAmt));

			var soLine2 = PXParentAttribute.SelectParent<SOLine2>(sender, e.Row);
			if (soLine2 != null && soLine2.CuryExtPrice != 0 && soLine2.OrderQty == 0m && soLine2.Behavior.IsIn(SOBehavior.IN, SOBehavior.MO, SOBehavior.CM))
			{
					soLine2.CuryUnbilledAmt = soLine2.CuryExtPrice - soLine2.CuryDiscAmt;
					soline.Update(soLine2);
			}
		}

		/// Overrides <seealso cref="SOInvoiceEntry.ARTran_RowInserted(PXCache, PXRowInsertedEventArgs)"/>
		[PXOverride]
		public void ARTran_RowInserted(PXCache sender, PXRowInsertedEventArgs e,
			PXRowInserted base_ARTran_RowInserted) // TODO: use a regular event handler
		{
			base_ARTran_RowInserted(sender, e);

			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, e.Row, null, typeof(SOLine2.baseBilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, e.Row, null, typeof(SOLine2.baseUnbilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, e.Row, null, typeof(SOMiscLine2.baseBilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, e.Row, null, typeof(SOMiscLine2.baseUnbilledQty));

			PXFormulaAttribute.CalcAggregate<ARTran.curyTranAmt>(sender, e.Row, null, typeof(SOMiscLine2.curyBilledAmt));
			PXFormulaAttribute.CalcAggregate<ARTran.curyTranAmt>(sender, e.Row, null, typeof(SOMiscLine2.curyUnbilledAmt));

			var soLine2 = PXParentAttribute.SelectParent<SOLine2>(sender, e.Row);
			if (soLine2 != null && soLine2.OrderQty == 0m && soLine2.CuryExtPrice != 0 && soLine2.Behavior.IsIn(SOBehavior.IN, SOBehavior.MO, SOBehavior.CM))
			{
					soLine2.CuryUnbilledAmt = (decimal?)PXFormulaAttribute.Evaluate<SOLine.curyUnbilledAmt>(soline.Cache, soLine2);
					soline.Update(soLine2);
			}
		}

		/// Overrides <seealso cref="SOInvoiceEntry.ARTran_RowUpdated(PXCache, PXRowUpdatedEventArgs)"/>
		[PXOverride]
		public void ARTran_RowUpdated(PXCache sender, PXRowUpdatedEventArgs e,
			PXRowUpdated base_ARTran_RowUpdated) // TODO: use a regular event handler
		{
			base_ARTran_RowUpdated(sender, e);

			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, e.Row, e.OldRow, typeof(SOLine2.baseBilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, e.Row, e.OldRow, typeof(SOLine2.baseUnbilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, e.Row, e.OldRow, typeof(SOMiscLine2.baseBilledQty));
			PXFormulaAttribute.CalcAggregate<ARTran.baseQty>(sender, e.Row, e.OldRow, typeof(SOMiscLine2.baseUnbilledQty));

			PXFormulaAttribute.CalcAggregate<ARTran.curyTranAmt>(sender, e.Row, e.OldRow, typeof(SOMiscLine2.curyBilledAmt));
			PXFormulaAttribute.CalcAggregate<ARTran.curyTranAmt>(sender, e.Row, e.OldRow, typeof(SOMiscLine2.curyUnbilledAmt));
		}

		protected virtual void SOLine2_BaseShippedQty_CommandPreparing(PXCache sender, PXCommandPreparingEventArgs e)
		{
			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Update)
			{
				e.ExcludeFromInsertUpdate();
			}
		}

		protected virtual void SOLine2_ShippedQty_CommandPreparing(PXCache sender, PXCommandPreparingEventArgs e)
		{
			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Update)
			{
				e.ExcludeFromInsertUpdate();
			}
		}

		protected virtual void _(Events.RowInserted<SOOrderShipment> e)
		{
			if (e.Row.OrderTaxAllocated != true)
				return;

			var order = PXParentAttribute.SelectParent<SOOrder>(e.Cache, e.Row);
			if (order != null)
			{
				order.OrderTaxAllocated = true;
				e.Cache.Graph.Caches<SOOrder>().Update(order);
			}
		}
		protected virtual void _(Events.RowUpdated<SOOrderShipment> e)
		{
			if (e.Row.OrderTaxAllocated != true && e.OldRow.OrderTaxAllocated != true || e.Row.OrderTaxAllocated == e.OldRow.OrderTaxAllocated)
				return;

			var order = PXParentAttribute.SelectParent<SOOrder>(e.Cache, e.Row);
			if (order != null)
			{
				order.OrderTaxAllocated = (e.Row.OrderTaxAllocated == true);
				e.Cache.Graph.Caches<SOOrder>().Update(order);
			}
		}
		protected virtual void _(Events.RowDeleted<SOOrderShipment> e)
		{
			if (e.Row.OrderTaxAllocated != true)
				return;

			var order = PXParentAttribute.SelectParent<SOOrder>(e.Cache, e.Row);
			if (order != null)
			{
				order.OrderTaxAllocated = false;
				e.Cache.Graph.Caches<SOOrder>().Update(order);
			}
		}
	}
}
