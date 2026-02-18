#nullable enable
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.Common;
using PX.Objects.CS;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM.GraphExtensions
{	
	public abstract class AMEstimateItemPriceBreakExtension<TGraph, TPrimary> :
		PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TPrimary : class, IBqlTable, new()
	{		

		#region Data Views
		public SelectFrom<AMEstimatePriceBreak>
			.Where<AMEstimatePriceBreak.estimateID.IsEqual<AMEstimateItem.estimateID.FromCurrent>
			.And<AMEstimatePriceBreak.revisionID.IsEqual<AMEstimateItem.revisionID.FromCurrent>>>.View PriceBreaks = null!;
		#endregion

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.fixedLaborOverride, Equal<True>>, AMEstimatePriceBreak.fixedLaborCost>, AMEstimatePriceBreak.fixedLaborCalcCost>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.fixedLaborCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.variableLaborOverride, Equal<True>>, AMEstimatePriceBreak.variableLaborCost, Case<Where<AMEstimatePriceBreak.variableLaborOverride, Equal<False>>, AMEstimatePriceBreak.variableLaborCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.variableLaborCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.machineOverride, Equal<True>>, AMEstimatePriceBreak.machineCost, Case<Where<AMEstimatePriceBreak.machineOverride, Equal<False>>, AMEstimatePriceBreak.machineCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.machineCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.materialOverride, Equal<True>>, AMEstimatePriceBreak.materialCost, Case<Where<AMEstimatePriceBreak.materialOverride, Equal<False>>, AMEstimatePriceBreak.materialCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.materialCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.subcontractOverride, Equal<True>>, AMEstimatePriceBreak.subcontractCost, Case<Where<AMEstimatePriceBreak.subcontractOverride, Equal<False>>, AMEstimatePriceBreak.subcontractCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.subcontractCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.toolOverride, Equal<True>>, AMEstimatePriceBreak.toolCost, Case<Where<AMEstimatePriceBreak.toolOverride, Equal<False>>, AMEstimatePriceBreak.toolCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.toolCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.fixedOverheadOverride, Equal<True>>, AMEstimatePriceBreak.fixedOverheadCost, Case<Where<AMEstimatePriceBreak.fixedOverheadOverride, Equal<False>>, AMEstimatePriceBreak.fixedOverheadCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.fixedOverheadCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.variableOverheadOverride, Equal<True>>, AMEstimatePriceBreak.variableOverheadCost, Case<Where<AMEstimatePriceBreak.variableOverheadOverride, Equal<False>>, AMEstimatePriceBreak.variableOverheadCalcCost>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.variableOverheadCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Add<AMEstimatePriceBreak.fixedLaborCost, Add<AMEstimatePriceBreak.variableLaborCost, Add<AMEstimatePriceBreak.machineCost,
			Add<AMEstimatePriceBreak.materialCost, Add<AMEstimatePriceBreak.subcontractCost, Add<AMEstimatePriceBreak.toolCost,
				Add<AMEstimatePriceBreak.fixedOverheadCost, AMEstimatePriceBreak.variableOverheadCost>>>>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.extCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.orderQty, Equal<decimal0>>, decimal0, Case<Where<AMEstimatePriceBreak.orderQty, NotEqual<decimal0>>, Div<AMEstimatePriceBreak.extCost, AMEstimatePriceBreak.orderQty>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.unitCost> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.markupPctOverride, Equal<True>>, AMEstimatePriceBreak.markupPct, Case<Where<AMEstimatePriceBreak.extCost, Equal<decimal0>>, decimal0,
			Case<Where<AMEstimatePriceBreak.extCost, NotEqual<decimal0>>, Mult<Div<Sub<AMEstimatePriceBreak.extPrice, AMEstimatePriceBreak.extCost>, AMEstimatePriceBreak.extCost>, decimal100>>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.markupPct> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.priceOverride, Equal<True>>, AMEstimatePriceBreak.extPrice>,
			Switch<Case<Where<AMEstimatePriceBreak.priceOverride, Equal<False>>, Add<Mult<Add<AMEstimatePriceBreak.fixedLaborCost, AMEstimatePriceBreak.variableLaborCost>,
			Add<decimal1, Div<AMEstimatePriceBreak.laborMarkupPct, decimal100>>>, Add<Mult<AMEstimatePriceBreak.machineCost, Add<decimal1,
			Div<AMEstimatePriceBreak.machineMarkupPct, decimal100>>>,
			Add<Mult<AMEstimatePriceBreak.materialCost, Add<decimal1, Div<AMEstimatePriceBreak.materialMarkupPct, decimal100>>>,
			Add<Mult<AMEstimatePriceBreak.toolCost, Add<decimal1, Div<AMEstimatePriceBreak.toolMarkupPct, decimal100>>>,
			Add<Mult<AMEstimatePriceBreak.subcontractCost, Add<decimal1, Div<AMEstimatePriceBreak.subcontractMarkupPct, decimal100>>>,
			Mult<Add<AMEstimatePriceBreak.fixedOverheadCost, AMEstimatePriceBreak.variableOverheadCost>,
			Add<decimal1, Div<AMEstimatePriceBreak.overheadMarkupPct, decimal100>>>>>>>>>>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.extPrice> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Switch<Case<Where<AMEstimatePriceBreak.orderQty, Equal<decimal0>>, decimal0,
			Case<Where<AMEstimatePriceBreak.priceOverride, Equal<True>>, AMEstimatePriceBreak.unitPrice>>,
			Div<AMEstimatePriceBreak.extPrice, AMEstimatePriceBreak.orderQty>>))]
		protected virtual void _(Events.CacheAttached<AMEstimatePriceBreak.unitPrice> e) { }

		#endregion

		protected virtual void _(Events.FieldUpdated<AMEstimateItem, AMEstimateItem.baseOrderQty> e)
		{			
			if (e.Row?.HasPriceBreak == true)
			{
				var primaryPriceBreak = AMEstimatePriceBreak.PK.Find(Base, e.Row.EstimateID, e.Row.RevisionID, e.Row.PriceBreakPrimaryLineNbr);
				SyncEstimateItemCostsToPrimary(PriceBreaks.Cache, primaryPriceBreak, e.Row);
			}
		}

		protected virtual void _(Events.FieldUpdated<AMEstimateItem, AMEstimateItem.estimateClassID> e)
		{
			var oldClass = e.OldValue as string;
			var newClass = e.NewValue as string;
			if (oldClass != null && newClass != null && oldClass != newClass)
			{
				// If new estimate class specified, update all price breaks to use relevant field values from new class
				var estClass = PXSelectorAttribute.Select<AMEstimateItem.estimateClassID>(e.Cache, e.Row) as AMEstimateClass;

				if (estClass != null)
				{
					foreach (AMEstimatePriceBreak priceBreak in PriceBreaks.Select())
					{
						// Make sure that the order qty/lead time/markups still sync between primary pb and parent item, even if new estimate class is specified
						if (priceBreak.LeadTimeOverride != true)
						{
							PriceBreaks.Cache.SetValueExt<AMEstimatePriceBreak.leadTime>(priceBreak, estClass.LeadTime);							
							PriceBreaks.Update(priceBreak);
						}
						if (priceBreak.MarkupPctOverride != true)
						{
							PriceBreaks.Cache.SetValueExt<AMEstimatePriceBreak.laborMarkupPct>(priceBreak, estClass.LaborMarkupPct);
							PriceBreaks.Cache.SetValueExt<AMEstimatePriceBreak.machineMarkupPct>(priceBreak, estClass.MachineMarkupPct);
							PriceBreaks.Cache.SetValueExt<AMEstimatePriceBreak.toolMarkupPct>(priceBreak, estClass.ToolMarkupPct);
							PriceBreaks.Cache.SetValueExt<AMEstimatePriceBreak.subcontractMarkupPct>(priceBreak, estClass.SubcontractMarkupPct);
							PriceBreaks.Cache.SetValueExt<AMEstimatePriceBreak.overheadMarkupPct>(priceBreak, estClass.OverheadMarkupPct);
							PriceBreaks.Cache.SetValueExt<AMEstimatePriceBreak.materialMarkupPct>(priceBreak, estClass.MaterialMarkupPct);
						}
					}
				}
			}
		}

		protected virtual void _(Events.FieldDefaulting<AMEstimateItem, AMEstimateItem.orderQty> e)
		{		
			if (e.Row?.HasPriceBreak == true)
			{
				var primaryPriceBreak = AMEstimatePriceBreak.PK.Find(Base, e.Row.EstimateID, e.Row.RevisionID, e.Row.PriceBreakPrimaryLineNbr);
				e.NewValue = primaryPriceBreak.OrderQty;
				e.Cancel = true;
			}
		}

		protected virtual void _(Events.FieldDefaulting<AMEstimateItem, AMEstimateItem.leadTime> e)
		{			
			if (e.Row?.HasPriceBreak == true)
			{
				var primaryPriceBreak = AMEstimatePriceBreak.PK.Find(Base, e.Row.EstimateID, e.Row.RevisionID, e.Row.PriceBreakPrimaryLineNbr);
				if (primaryPriceBreak.LeadTimeOverride == true)
				{
					e.NewValue = primaryPriceBreak.LeadTime;
					e.Cancel = true;
				}
			}
		}

		protected virtual void _(Events.FieldDefaulting<AMEstimateItem, AMEstimateItem.laborMarkupPct> e)
		{
			HandleItemMarkupsDefaulting(e.Args, e.Row.LaborMarkupPct);
		}

		protected virtual void _(Events.FieldDefaulting<AMEstimateItem, AMEstimateItem.machineMarkupPct> e)
		{
			HandleItemMarkupsDefaulting(e.Args, e.Row.MachineMarkupPct);
		}

		protected virtual void _(Events.FieldDefaulting<AMEstimateItem, AMEstimateItem.materialMarkupPct> e)
		{
			HandleItemMarkupsDefaulting(e.Args, e.Row.MaterialMarkupPct);
		}

		protected virtual void _(Events.FieldDefaulting<AMEstimateItem, AMEstimateItem.toolMarkupPct> e)
		{
			HandleItemMarkupsDefaulting(e.Args, e.Row.ToolMarkupPct);
		}

		protected virtual void _(Events.FieldDefaulting<AMEstimateItem, AMEstimateItem.overheadMarkupPct> e)
		{
			HandleItemMarkupsDefaulting(e.Args, e.Row.OverheadMarkupPct);
		}

		protected virtual void _(Events.FieldDefaulting<AMEstimateItem, AMEstimateItem.subcontractMarkupPct> e)
		{
			HandleItemMarkupsDefaulting(e.Args, e.Row.SubcontractMarkupPct);
		}

		protected virtual void _(Events.RowSelected<AMEstimatePriceBreak> e)
		{
			if (e.Row == null) return;

			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.isPrimary>(e.Cache, e.Row, e.Row.IsPrimary != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.leadTime>(e.Cache, e.Row, e.Row.LeadTimeOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.fixedLaborCost>(e.Cache, e.Row, e.Row.FixedLaborOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.variableLaborCost>(e.Cache, e.Row, e.Row.VariableLaborOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.machineCost>(e.Cache, e.Row, e.Row.MachineOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.materialCost>(e.Cache, e.Row, e.Row.MaterialOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.toolCost>(e.Cache, e.Row, e.Row.ToolOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.fixedOverheadCost>(e.Cache, e.Row, e.Row.FixedOverheadOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.variableOverheadCost>(e.Cache, e.Row, e.Row.VariableOverheadOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.subcontractCost>(e.Cache, e.Row, e.Row.SubcontractOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.curyUnitPrice>(e.Cache, e.Row, e.Row.PriceOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.markupPct>(e.Cache, e.Row, e.Row.MarkupPctOverride == true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.laborMarkupPct>(e.Cache, e.Row, e.Row.MarkupPctOverride != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.machineMarkupPct>(e.Cache, e.Row, e.Row.MarkupPctOverride != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.materialMarkupPct>(e.Cache, e.Row, e.Row.MarkupPctOverride != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.overheadMarkupPct>(e.Cache, e.Row, e.Row.MarkupPctOverride != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.subcontractMarkupPct>(e.Cache, e.Row, e.Row.MarkupPctOverride != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.toolMarkupPct>(e.Cache, e.Row, e.Row.MarkupPctOverride != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.print>(e.Cache, e.Row, e.Row.IsPrimary != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.priceOverride>(e.Cache, e.Row, e.Row.MarkupPctOverride != true);
			PXUIFieldAttribute.SetEnabled<AMEstimatePriceBreak.markupPctOverride>(e.Cache, e.Row, e.Row.PriceOverride != true);
		}

		protected virtual void _(Events.RowInserted<AMEstimatePriceBreak> e)
		{
			var priceBreak = e.Row;
			var item = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;

			if (priceBreak != null && item != null)
			{
				if (item.HasPriceBreak != true || priceBreak.IsPrimary == true)
				{
					Base.Caches[typeof(AMEstimateItem)].SetValueExt<AMEstimateItem.hasPriceBreak>(item, true);
					Base.Caches[typeof(AMEstimateItem)].SetValueExt<AMEstimateItem.priceBreakPrimaryLineNbr>(item, priceBreak.LineNbr);
					e.Cache.SetValue<AMEstimatePriceBreak.orderQty>(priceBreak, item.OrderQty);
					e.Cache.SetValue<AMEstimatePriceBreak.isPrimary>(priceBreak, true);
					SyncEstimateItemCostsToPrimary(e.Cache, priceBreak, item);
				}

				if (priceBreak.OrderQty.GetValueOrDefault() == 0 || priceBreak.IsPrimary == true)
				{
					// Handle override costs
					if (item.FixedLaborOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.fixedLaborCost>(priceBreak, item.FixedLaborCost);
					if (item.VariableLaborOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.variableLaborCost>(priceBreak, item.VariableLaborCost);
					if (item.MachineOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.machineCost>(priceBreak, item.MachineCost);
					if (item.MaterialOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.materialCost>(priceBreak, item.MaterialCost);
					if (item.SubcontractOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.subcontractCost>(priceBreak, item.SubcontractCost);
					if (item.FixedOverheadOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.fixedOverheadCost>(priceBreak, item.FixedOverheadCost);
					if (item.VariableOverheadOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.variableOverheadCost>(priceBreak, item.VariableOverheadCost);
					if (item.ToolOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.toolCost>(priceBreak, item.ToolCost);
					if (item.PriceOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.curyUnitPrice>(priceBreak, item.CuryUnitPrice);
					if (item.PriceOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.curyExtPrice>(priceBreak, item.CuryExtPrice);
					if (item.MarkupPctOverride == true)
						e.Cache.SetValueExt<AMEstimatePriceBreak.markupPct>(priceBreak, item.MarkupPct);
				}
			}
		}

		protected virtual void _(Events.RowUpdated<AMEstimatePriceBreak> e)
		{
			if (e.OldRow == null || e.Row == null)
			{
				return;
			}

			const string SyncOrderQtyFlag = "PX.Objects.AM.AMEstimateItemPriceBreakExtension.SyncOrderQty";
			if (PXContext.GetSlot<bool?>(SyncOrderQtyFlag) == true)
			{
				return;
			}

			if (!e.Cache.ObjectsEqual<AMEstimatePriceBreak.orderQty>(e.OldRow, e.Row) && e.Row.IsPrimary == true)
			{
				var itemCache = Base.Caches[typeof(AMEstimateItem)];
				if (itemCache.Current is AMEstimateItem item)
				{
					PXContext.SetSlot(SyncOrderQtyFlag, true);
					try
					{
						itemCache.SetValueExt<AMEstimateItem.orderQty>(item, e.Row.OrderQty);
					}
					finally
					{
						PXContext.SetSlot(SyncOrderQtyFlag, false);
					}
				}
			}

			if (e.Row.PriceOverride == true)
			{
				var markupPctOverride = e.Row.MarkupPctOverride == true;
				var isMarkupManuallyChanged = markupPctOverride && !e.Cache.ObjectsEqual<AMEstimatePriceBreak.markupPct>(e.OldRow, e.Row);
				if (isMarkupManuallyChanged || markupPctOverride && e.OldRow?.MarkupPctOverride != true)
				{
					SyncPriceBreakOverallMarkupPctToSubCategories(e.Cache, e.Row);
				}

				var isPriceManuallyChanged = e.Row.PriceOverride == true && !e.Cache.ObjectsEqual<AMEstimatePriceBreak.unitPrice>(e.OldRow, e.Row);
				var qtyChanged = !e.Cache.ObjectsEqual<AMEstimatePriceBreak.orderQty>(e.OldRow, e.Row);
				if ((isMarkupManuallyChanged && isPriceManuallyChanged) || qtyChanged)
				{
					SetExtPrice(e.Row); 
				}				
			}

			SyncPrimaryPriceBreakToParentEstimate(e.Cache, e.OldRow, e.Row);
		}

		protected virtual void _(Events.FieldUpdated<AMEstimatePriceBreak, AMEstimatePriceBreak.unitPrice> e)
		{
			var row = e.Row;
			if (row == null) return;			

			if (row.UnitPrice != null && row.OrderQty != null && row.PriceOverride == true)
			{
				var extPrice = row.OrderQty.GetValueOrDefault() * row.UnitPrice.GetValueOrDefault();
				e.Cache.SetValueExt<AMEstimatePriceBreak.extPrice>(row, extPrice);
			}
		}

		protected virtual void _(Events.RowDeleted<AMEstimatePriceBreak> e)
		{
			var item = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			var itemStatus = Base.Caches[typeof(AMEstimateItem)].GetStatus(item);
			if (itemStatus != PXEntryStatus.Deleted && itemStatus != PXEntryStatus.InsertedDeleted)
			{
				var remainingPriceBreaks = PriceBreaks.Select();
				if (remainingPriceBreaks.Count == 0)
				{
					Base.Caches[typeof(AMEstimateItem)].SetValueExt<AMEstimateItem.hasPriceBreak>(item, false);
					Base.Caches[typeof(AMEstimateItem)].SetValueExt<AMEstimateItem.priceBreakPrimaryLineNbr>(item, 0);
				}
				else if (e.Row != null && e.Row.IsPrimary == true)
				{
					var nextPriceBreak = remainingPriceBreaks.RowCast<AMEstimatePriceBreak>().FirstOrDefault();
					if (nextPriceBreak != null)
					{
						e.Cache.SetValueExt<AMEstimatePriceBreak.isPrimary>(nextPriceBreak, true);
						SyncPrimaryPriceBreakToParentEstimate(e.Cache, null, nextPriceBreak);
					}
				}
			}
		}

		protected virtual void _(Events.FieldUpdating<AMEstimatePriceBreak, AMEstimatePriceBreak.curyExtPrice> e)
		{
			var item = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			if (item?.RoundUpUnitPrice == true && !e.Row.PriceOverride.GetValueOrDefault())
			{
				var oldPrice = (decimal?)e.OldValue;
				if (oldPrice != null)
				{
					var roundedOldPrice = Math.Round((decimal)e.NewValue, MidpointRounding.AwayFromZero);
					if (oldPrice.Value == roundedOldPrice)
					{
						e.NewValue = oldPrice.Value;
						e.Cancel = true;
					}
				}
			}
		}

		protected virtual void _(Events.FieldUpdating<AMEstimatePriceBreak, AMEstimatePriceBreak.curyUnitPrice> e)
		{
			var item = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			if (item?.RoundUpUnitPrice == true && !e.Row.PriceOverride.GetValueOrDefault())
			{
				var oldPrice = (decimal?)e.OldValue;
				if (oldPrice != null)
				{
					if (e.NewValue != null)
					{
						var roundedOldPrice = Math.Round((decimal)e.NewValue, MidpointRounding.AwayFromZero);
						if (oldPrice.Value != roundedOldPrice)
						{
							var newPrice = (decimal?)e.NewValue;
							if (newPrice != null)
							{
								e.NewValue = Math.Round(newPrice.Value, MidpointRounding.AwayFromZero);
							}
						}
						else
						{
							e.NewValue = oldPrice.Value;
							e.Cancel = true;
						}
					}
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<AMEstimateItem, AMEstimateItem.roundUpUnitPrice> e)
		{
			var estimateItem = e.Row;
			if (estimateItem == null) return;

			if (estimateItem.RoundUpUnitPrice.GetValueOrDefault() && estimateItem.HasPriceBreak.GetValueOrDefault())
			{
				foreach (AMEstimatePriceBreak priceBreak in SelectPriceBreaks(estimateItem.EstimateID, estimateItem.RevisionID))
				{
					if (priceBreak.PriceOverride == true)
					{
						// skip price break if price is overridden
						continue;
					} 
					RoundPriceBreakUnitPrice(priceBreak);
					PriceBreaks.Update(priceBreak);
				}

				var extPrice = estimateItem.OrderQty.GetValueOrDefault()
					* Math.Round(estimateItem.UnitPrice.GetValueOrDefault(), MidpointRounding.AwayFromZero);
				e.Cache.SetValueExt<AMEstimateItem.extPrice>(estimateItem, extPrice);
				return;
			}
			else if (estimateItem.RoundUpUnitPrice.GetValueOrDefault() && !estimateItem.PriceOverride.GetValueOrDefault())
			{
				var roundedUnitPrice = Math.Round(estimateItem.UnitPrice.GetValueOrDefault(), MidpointRounding.AwayFromZero);
				if (estimateItem.UnitPrice.GetValueOrDefault() != roundedUnitPrice)
				{
					e.Cache.SetValueExt<AMEstimateItem.unitPrice>(estimateItem, roundedUnitPrice);
					var extPrice = estimateItem.OrderQty.GetValueOrDefault() * roundedUnitPrice;
					e.Cache.SetValueExt<AMEstimateItem.extPrice>(estimateItem, extPrice);
				}
				return;
			}

			e.Cache.SetDefaultExt<AMEstimateItem.unitPrice>(estimateItem);
			e.Cache.SetDefaultExt<AMEstimateItem.extPrice>(estimateItem);

			foreach (AMEstimatePriceBreak priceBreak in SelectPriceBreaks(estimateItem.EstimateID, estimateItem.RevisionID))
			{
				PriceBreaks.Cache.SetDefaultExt<AMEstimatePriceBreak.unitPrice>(priceBreak);
				PriceBreaks.Cache.SetDefaultExt<AMEstimatePriceBreak.extPrice>(priceBreak);
			}
			PriceBreaks.Update(PriceBreaks.Select());
		}

		protected virtual void RoundPriceBreakUnitPrice(AMEstimatePriceBreak priceBreak)
		{
			if (priceBreak == null || priceBreak.PriceOverride == true)
				return;

			var pbCache = Base.Caches[typeof(AMEstimatePriceBreak)];

			var unitPrice = priceBreak.UnitPrice.GetValueOrDefault();

			var roundedUnitPrice = Math.Round(priceBreak.UnitPrice.GetValueOrDefault(), MidpointRounding.AwayFromZero);

			if (unitPrice != roundedUnitPrice)
			{
				// Avoid triggering the event that would lead to an infinite loop
				pbCache.SetValueExt<AMEstimatePriceBreak.unitPrice>(priceBreak, roundedUnitPrice);

				var extPrice = priceBreak.OrderQty.GetValueOrDefault() * roundedUnitPrice;
				pbCache.SetValueExt<AMEstimatePriceBreak.extPrice>(priceBreak, extPrice);
			}
		}

		protected virtual IEnumerable<AMEstimatePriceBreak> SelectPriceBreaks(string estimateID, string revisionID)
		{
			return PXSelect<AMEstimatePriceBreak,
				Where<AMEstimatePriceBreak.estimateID, Equal<Required<AMEstimatePriceBreak.estimateID>>,
					And<AMEstimatePriceBreak.revisionID, Equal<Required<AMEstimatePriceBreak.revisionID>>>>>
				.Select(Base, estimateID, revisionID)
				.RowCast<AMEstimatePriceBreak>();
		}

		public static void SetExtPrice(PXGraph graph, AMEstimatePriceBreak? row)
		{
			if (row == null)
			{
				return;
			}

			var cache = graph.Caches[typeof(AMEstimatePriceBreak)];
			var isOverride = row.PriceOverride == true || row.MarkupPctOverride == true;
			var extPrice = row.UnitPrice.GetValueOrDefault() * row.OrderQty.GetValueOrDefault();
			if (extPrice == row.ExtPrice.GetValueOrDefault())
			{
				return;
			}

			if (!isOverride)
			{
				cache.SetValueExt<AMEstimatePriceBreak.extPrice>(row, extPrice);
				return;
			}

			// To avoid formula on price fields from recalculating numbers and causing minor rounding issue
			using (new DisableFormulaCalculationScope(cache, typeof(AMEstimateItem.extPrice), typeof(AMEstimateItem.unitPrice)))
			{
				cache.SetValueExt<AMEstimateItem.extPrice>(row, extPrice);
			}
		}

		protected virtual void SetExtPrice(AMEstimatePriceBreak row)
		{
			SetExtPrice(Base, row);
		}

		[Obsolete("The method is obsolete. Please use SyncPriceBreakOverallMarkupPctToSubCategories instead.")]
		protected virtual void SyncItemOverallMarkupPctToSubCategories(PXCache cache, AMEstimatePriceBreak item)
		{
			cache.SetValue<AMEstimatePriceBreak.laborMarkupPct>(item, item.MarkupPct);
			cache.SetValue<AMEstimatePriceBreak.machineMarkupPct>(item, item.MarkupPct);
			cache.SetValue<AMEstimatePriceBreak.materialMarkupPct>(item, item.MarkupPct);
			cache.SetValue<AMEstimatePriceBreak.toolMarkupPct>(item, item.MarkupPct);
			cache.SetValue<AMEstimatePriceBreak.overheadMarkupPct>(item, item.MarkupPct);
			// last to trigger formula calculations
			cache.SetValueExt<AMEstimatePriceBreak.subcontractMarkupPct>(item, item.MarkupPct);
		}

		protected virtual void _(Events.FieldVerifying<AMEstimatePriceBreak.orderQty> e)
		{
			if (e.NewValue == null) return;
			decimal newQty = (decimal)e.NewValue;
			if (newQty % 1 == 0) return;

			AMEstimatePriceBreak priceBreak = (AMEstimatePriceBreak)e.Row;
			if (!InventoryHelper.IsItemLotSerialTracked(e.Cache.Graph, priceBreak.InventoryID)) return;
			e.NewValue = Math.Round(newQty, MidpointRounding.AwayFromZero);
			e.Cache.RaiseExceptionHandling<AMEstimatePriceBreak.orderQty>(e.Row, e.NewValue,
				new PXSetPropertyException(IN.Messages.SerialItem_LineQtyUpdated, PXErrorLevel.Warning));
		}

		protected virtual void _(Events.FieldUpdated<AMEstimatePriceBreak, AMEstimatePriceBreak.isPrimary> e)
		{
			var item = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			if (e.NewValue as bool? != true || item == null)
			{
				return;
			}

			var prevPrimaryPriceBreak = PriceBreaks.Select().RowCast<AMEstimatePriceBreak>()
				.Where(pb => pb.LineNbr != e.Row.LineNbr && pb.LineNbr == item?.PriceBreakPrimaryLineNbr).FirstOrDefault();

			if (prevPrimaryPriceBreak != null)
			{
				e.Cache.SetValueExt<AMEstimatePriceBreak.isPrimary>(prevPrimaryPriceBreak, false);
			}

			e.Cache.SetValueExt<AMEstimatePriceBreak.print>(e.Row, true);
			if (item.PriceBreakPrimaryLineNbr != e.Row.LineNbr || e.Row.UOM != item.UOM || e.Row.BaseOrderQty != item.BaseOrderQty)
			{
				item.PriceBreakPrimaryLineNbr = e.Row.LineNbr;
				item.UOM = e.Row.UOM ?? item.UOM;
				item.OrderQty = e.Row.OrderQty ?? item.OrderQty;
				item.BaseOrderQty = e.Row.BaseOrderQty ?? item.BaseOrderQty;
				Base.Caches[typeof(AMEstimateItem)].Update(item);
			}

			// Necessary here in order for the UI checkbox of the previous primary pb to update and show as unchecked
			PriceBreaks.View.RequestRefresh();
		}

		protected virtual void _(Events.FieldUpdated<AMEstimatePriceBreak, AMEstimatePriceBreak.orderQty> e)
		{
			if (e.Row == null || e.Row.IsPrimary == true)
			{
				return;
			}

			// If the order qty has not previously been set, then non-order qty based calc costs will need to be set on the pb.
			// Otherwise, fixed labor/overhead costs will not change with the change to order qty
			if (e.OldValue == null && e.NewValue != null)
				UpdateNonOrderQtyCalcCosts(e.Cache, e.Row);

			UpdateOrderQtyCalcCosts(e.Cache, e.Row);

			var item = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			if (item?.RoundUpUnitPrice == true)
			{
				RoundPriceBreakUnitPrice(e.Row);
			}
		}

		protected virtual void _(Events.FieldUpdated<AMEstimatePriceBreak, AMEstimatePriceBreak.uOM> e)
		{
			if (e.Row == null || e.Row.IsPrimary == true)
			{
				return;
			}

			if (e.OldValue == null && e.NewValue != null)
				UpdateNonOrderQtyCalcCosts(e.Cache, e.Row);

			UpdateOrderQtyCalcCosts(e.Cache, e.Row);
		}

		protected virtual void _(Events.FieldUpdated<AMEstimateItem, AMEstimateItem.uOM> e)
		{
			if (e.Row == null)
			{
				return;
			}

			var pimaryPriceBreak = PriceBreaks.Select().RowCast<AMEstimatePriceBreak>().Where(p => p.IsPrimary == true).FirstOrDefault();
			if (pimaryPriceBreak == null)
			{
				return;
			}

			if(e.Row.MarkupPct!=null)
				PriceBreaks.Cache.SetValue<AMEstimatePriceBreak.markupPct>(pimaryPriceBreak, e.Row.MarkupPct);
		}

		protected virtual void _(Events.FieldUpdated<AMEstimatePriceBreak, AMEstimatePriceBreak.markupPctOverride> e)
		{
			if (e.OldValue as bool? == false && e.NewValue as bool? == true)
			{
				SyncPriceBreakOverallMarkupPctToSubCategories(e.Cache, e.Row);
			}
		}

		protected virtual void _(Events.FieldUpdated<AMEstimatePriceBreak, AMEstimatePriceBreak.markupPct> e)
		{
			if (e.Row?.MarkupPctOverride == true)
			{
				SyncPriceBreakOverallMarkupPctToSubCategories(e.Cache, e.Row);
			}
		}

		protected virtual void _(Events.FieldVerifying<AMEstimatePriceBreak, AMEstimatePriceBreak.markupPct> e)
		{
			if (e.NewValue == null) return;
			e.NewValue = ((decimal)e.NewValue).NotLessZero();
		}

		protected virtual void HandleItemMarkupsDefaulting(PXFieldDefaultingEventArgs e, decimal? overrideMarkup)
		{
			var item = e.Row as AMEstimateItem;
			if (item?.MarkupPctOverride == true)
			{
				e.NewValue = overrideMarkup;
				e.Cancel = true;
			}
		}

		protected virtual void HandleOperRowChange(PXCache cache, AMEstimateOper? oldOper, AMEstimateOper? newOper)
		{
			var currentItem = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			if (currentItem == null)
			{
				return;
			}

			var hasPriceBreaks = Base.Caches[typeof(AMEstimateItem)].GetValue<AMEstimateItem.hasPriceBreak>(currentItem) as bool?;
			if (hasPriceBreaks != true) return;

			var fixedLaborUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.fixedLaborCost>(oldOper, newOper) || !cache.ObjectsEqual<AMEstimateOper.fixedLaborOverride>(oldOper, newOper);
			var variableLaborUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.variableLaborCost>(oldOper, newOper) || !cache.ObjectsEqual<AMEstimateOper.variableLaborOverride>(oldOper, newOper);
			var machineUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.machineCost>(oldOper, newOper) || !cache.ObjectsEqual<AMEstimateOper.machineOverride>(oldOper, newOper);
			var materialUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.materialCost>(oldOper, newOper) || !cache.ObjectsEqual<AMEstimateOper.materialOverride>(oldOper, newOper);
			var subcontractUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.subcontractCost>(oldOper, newOper) || !cache.ObjectsEqual<AMEstimateOper.subcontractOverride>(oldOper, newOper);
			var referenceMaterialUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.referenceMaterialCost>(oldOper, newOper);
			var fixedOverheadUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.fixedOverheadCost>(oldOper, newOper) || !cache.ObjectsEqual<AMEstimateOper.fixedOverheadOverride>(oldOper, newOper);
			var variableOverheadUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.variableOverheadCost>(oldOper, newOper) || !cache.ObjectsEqual<AMEstimateOper.variableOverheadOverride>(oldOper, newOper);
			var toolCostUpdated = oldOper == null || newOper == null
				|| !cache.ObjectsEqual<AMEstimateOper.toolCost>(oldOper, newOper) || !cache.ObjectsEqual<AMEstimateOper.toolOverride>(oldOper, newOper);

			if (!fixedLaborUpdated && !variableLaborUpdated && !machineUpdated && !materialUpdated && !subcontractUpdated &&
				!referenceMaterialUpdated && fixedOverheadUpdated && !variableOverheadUpdated && !toolCostUpdated) return;

			foreach (AMEstimatePriceBreak priceBreak in PriceBreaks.Select())
			{
				if (fixedLaborUpdated)
					priceBreak.FixedLaborCalcCost = currentItem.FixedLaborCost;
				if (fixedOverheadUpdated)
					priceBreak.FixedOverheadCalcCost = currentItem.FixedOverheadCost;

				if (priceBreak.IsPrimary != true)
				{
					if (variableLaborUpdated)
					{
						priceBreak.VariableLaborCalcCost -= GetVariableLaborCalcCost(priceBreak, oldOper);
						priceBreak.VariableLaborCalcCost += GetVariableLaborCalcCost(priceBreak, newOper);
					}
					if (machineUpdated)
					{
						priceBreak.MachineCalcCost -= GetMachineCalcCost(priceBreak, oldOper);
						priceBreak.MachineCalcCost += GetMachineCalcCost(priceBreak, newOper);
					}
					if (materialUpdated)
					{
						priceBreak.MaterialCalcCost -= GetMaterialCalcCost(priceBreak, oldOper);
						priceBreak.MaterialCalcCost += GetMaterialCalcCost(priceBreak, newOper);
					}
					if (subcontractUpdated)
					{
						priceBreak.SubcontractCalcCost -= GetSubcontractCalcCost(priceBreak, oldOper);
						priceBreak.SubcontractCalcCost += GetSubcontractCalcCost(priceBreak, newOper);
					}
					if (referenceMaterialUpdated)
					{
						priceBreak.ReferenceMaterialCost -= GetReferenceMaterialCalcCost(priceBreak, oldOper);
						priceBreak.ReferenceMaterialCost += GetReferenceMaterialCalcCost(priceBreak, newOper);
					}
					if (variableOverheadUpdated)
					{
						priceBreak.VariableOverheadCalcCost -= GetVariableOverheadCalcCost(priceBreak, oldOper);
						priceBreak.VariableOverheadCalcCost += GetVariableOverheadCalcCost(priceBreak, newOper);
					}
					if (toolCostUpdated)
					{
						priceBreak.ToolCalcCost -= GetToolCalcCost(priceBreak, oldOper);
						priceBreak.ToolCalcCost += GetToolCalcCost(priceBreak, newOper);
					}
				}
				else
				{
					SyncEstimateItemCostsToPrimary(PriceBreaks.Cache, priceBreak, currentItem);
				}

				if (PriceBreaks.Cache.GetStatus(priceBreak) != PXEntryStatus.Updated)
				{					
					PriceBreaks.Update(priceBreak);
				}
			}
		}

		public virtual void RecalcAllOperations(AMEstimateItem item)
		{
			var hasPriceBreaks = Base.Caches[typeof(AMEstimateItem)].GetValue<AMEstimateItem.hasPriceBreak>(item) as bool?;
			if (hasPriceBreaks != true) return;

			foreach (AMEstimatePriceBreak priceBreak in PriceBreaks.Select())
			{
				UpdateAllCalcCosts(PriceBreaks.Cache, priceBreak);
				PriceBreaks.Cache.Update(priceBreak);
			}
		}

		#region Cost Calc Methods

		protected virtual void SyncPriceBreakOverallMarkupPctToSubCategories(PXCache cache, AMEstimatePriceBreak priceBreak)
		{
			cache.SetValue<AMEstimatePriceBreak.laborMarkupPct>(priceBreak, priceBreak.MarkupPct);
			cache.SetValue<AMEstimatePriceBreak.machineMarkupPct>(priceBreak, priceBreak.MarkupPct);
			cache.SetValue<AMEstimatePriceBreak.materialMarkupPct>(priceBreak, priceBreak.MarkupPct);
			cache.SetValue<AMEstimatePriceBreak.toolMarkupPct>(priceBreak, priceBreak.MarkupPct);
			cache.SetValue<AMEstimatePriceBreak.overheadMarkupPct>(priceBreak, priceBreak.MarkupPct);
			// last to trigger formula calculations
			cache.SetValueExt<AMEstimatePriceBreak.subcontractMarkupPct>(priceBreak, priceBreak.MarkupPct);
		}

		protected virtual void SyncPrimaryPriceBreakToParentEstimate(PXCache cache, AMEstimatePriceBreak? oldPriceBreak, AMEstimatePriceBreak newPriceBreak)
		{
			oldPriceBreak ??= new AMEstimatePriceBreak();
			var itemCache = Base.Caches[typeof(AMEstimateItem)];
			var currentItem = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			var newPrimary = newPriceBreak.IsPrimary == true && !cache.ObjectsEqual<AMEstimatePriceBreak.isPrimary>(oldPriceBreak, newPriceBreak);

			if (newPriceBreak.IsPrimary == true)
			{				
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.uOM>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.uOM>(currentItem, newPriceBreak.UOM);

				// Overrides
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.fixedLaborOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.fixedLaborOverride>(currentItem, newPriceBreak.FixedLaborOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.variableLaborOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.variableLaborOverride>(currentItem, newPriceBreak.VariableLaborOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.machineOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.machineOverride>(currentItem, newPriceBreak.MachineOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.materialOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.materialOverride>(currentItem, newPriceBreak.MaterialOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.subcontractOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.subcontractOverride>(currentItem, newPriceBreak.SubcontractOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.fixedOverheadOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.fixedOverheadOverride>(currentItem, newPriceBreak.FixedOverheadOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.variableOverheadOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.variableOverheadOverride>(currentItem, newPriceBreak.VariableOverheadOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.toolOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.toolOverride>(currentItem, newPriceBreak.ToolOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.priceOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.priceOverride>(currentItem, newPriceBreak.PriceOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.leadTime>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.leadTime>(currentItem, newPriceBreak.LeadTime);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.leadTimeOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.leadTimeOverride>(currentItem, newPriceBreak.LeadTimeOverride);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.markupPctOverride>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.markupPctOverride>(currentItem, newPriceBreak.MarkupPctOverride);

				// Manual Costs (only update if order qty has not been updated, so that we don't accidentally override the updated calc'd costs)
				if (newPrimary || cache.ObjectsEqual<AMEstimatePriceBreak.orderQty>(oldPriceBreak, newPriceBreak))
				{
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.fixedLaborCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.fixedLaborCost>(currentItem, newPriceBreak.FixedLaborCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.variableLaborCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.variableLaborCost>(currentItem, newPriceBreak.VariableLaborCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.machineCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.machineCost>(currentItem, newPriceBreak.MachineCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.materialCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.materialCost>(currentItem, newPriceBreak.MaterialCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.subcontractCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.subcontractCost>(currentItem, newPriceBreak.SubcontractCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.fixedOverheadCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.fixedOverheadCost>(currentItem, newPriceBreak.FixedOverheadCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.variableOverheadCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.variableOverheadCost>(currentItem, newPriceBreak.VariableOverheadCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.variableLaborCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.variableLaborCost>(currentItem, newPriceBreak.VariableLaborCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.toolCost>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.toolCost>(currentItem, newPriceBreak.ToolCost);
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.curyUnitPrice>(oldPriceBreak, newPriceBreak))
					{
						itemCache.SetValueExt<AMEstimateItem.curyUnitPrice>(currentItem, newPriceBreak.CuryUnitPrice);
						EstimateItemBaseExtension<TGraph, TPrimary>.SetExtPrice(Base, currentItem);
					}
					if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.markupPct>(oldPriceBreak, newPriceBreak))
						itemCache.SetValueExt<AMEstimateItem.markupPct>(currentItem, newPriceBreak.MarkupPct);
				}

				// Markups
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.toolMarkupPct>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.toolMarkupPct>(currentItem, newPriceBreak.ToolMarkupPct);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.subcontractMarkupPct>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.subcontractMarkupPct>(currentItem, newPriceBreak.SubcontractMarkupPct);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.overheadMarkupPct>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.overheadMarkupPct>(currentItem, newPriceBreak.OverheadMarkupPct);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.materialMarkupPct>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.materialMarkupPct>(currentItem, newPriceBreak.MaterialMarkupPct);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.machineMarkupPct>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.machineMarkupPct>(currentItem, newPriceBreak.MachineMarkupPct);
				if (newPrimary || !cache.ObjectsEqual<AMEstimatePriceBreak.laborMarkupPct>(oldPriceBreak, newPriceBreak))
					itemCache.SetValueExt<AMEstimateItem.laborMarkupPct>(currentItem, newPriceBreak.LaborMarkupPct);
			}
		}

		protected virtual void SyncEstimateItemCostsToPrimary(PXCache cache, AMEstimatePriceBreak priceBreak, AMEstimateItem item)
		{
			if (priceBreak == null || item == null || priceBreak.IsPrimary != true) return;

			cache.SetValueExt<AMEstimatePriceBreak.fixedLaborCalcCost>(priceBreak, item.FixedLaborCalcCost);
			cache.SetValueExt<AMEstimatePriceBreak.variableLaborCalcCost>(priceBreak, item.VariableLaborCalcCost);
			cache.SetValueExt<AMEstimatePriceBreak.machineCalcCost>(priceBreak, item.MachineCalcCost);
			cache.SetValueExt<AMEstimatePriceBreak.materialCalcCost>(priceBreak, item.MaterialCalcCost);
			cache.SetValueExt<AMEstimatePriceBreak.subcontractCalcCost>(priceBreak, item.SubcontractCalcCost);
			cache.SetValueExt<AMEstimatePriceBreak.referenceMaterialCost>(priceBreak, item.ReferenceMaterialCost);
			cache.SetValueExt<AMEstimatePriceBreak.fixedOverheadCalcCost>(priceBreak, item.FixedOverheadCalcCost);
			cache.SetValueExt<AMEstimatePriceBreak.variableOverheadCalcCost>(priceBreak, item.VariableOverheadCalcCost);
			cache.SetValueExt<AMEstimatePriceBreak.toolCalcCost>(priceBreak, item.ToolCalcCost);
		}

		protected virtual void UpdateAllCalcCosts(PXCache cache, AMEstimatePriceBreak priceBreak)
		{
			UpdateOrderQtyCalcCosts(cache, priceBreak);
			UpdateNonOrderQtyCalcCosts(cache, priceBreak);
		}

		protected virtual void UpdateOrderQtyCalcCosts(PXCache cache, AMEstimatePriceBreak priceBreak)
		{
			decimal variableLaborSum = 0.0m, machineSum = 0.0m, materialSum = 0.0m, subcontractSum = 0.0m,
				referenceMaterialSum = 0.0m, variableOverheadSum = 0.0m, toolSum = 0.0m;

			foreach (AMEstimateOper oper in PXSelect<AMEstimateOper,
				Where<AMEstimateOper.estimateID, Equal<Current<AMEstimateItem.estimateID>>,
				And<AMEstimateOper.revisionID, Equal<Current<AMEstimateItem.revisionID>>>>>.Select(Base))
			{
				variableLaborSum += GetVariableLaborCalcCost(priceBreak, oper);
				machineSum += GetMachineCalcCost(priceBreak, oper);
				materialSum += GetMaterialCalcCost(priceBreak, oper);
				subcontractSum += GetSubcontractCalcCost(priceBreak, oper);
				referenceMaterialSum += GetReferenceMaterialCalcCost(priceBreak, oper);
				variableOverheadSum += GetVariableOverheadCalcCost(priceBreak, oper);
				toolSum += GetToolCalcCost(priceBreak, oper);
			}

			cache.SetValueExt<AMEstimatePriceBreak.variableLaborCalcCost>(priceBreak, variableLaborSum);
			cache.SetValueExt<AMEstimatePriceBreak.machineCalcCost>(priceBreak, machineSum);
			cache.SetValueExt<AMEstimatePriceBreak.materialCalcCost>(priceBreak, materialSum);
			cache.SetValueExt<AMEstimatePriceBreak.subcontractCalcCost>(priceBreak, subcontractSum);
			cache.SetValueExt<AMEstimatePriceBreak.referenceMaterialCost>(priceBreak, referenceMaterialSum);
			cache.SetValueExt<AMEstimatePriceBreak.variableOverheadCalcCost>(priceBreak, variableOverheadSum);
			cache.SetValueExt<AMEstimatePriceBreak.toolCalcCost>(priceBreak, toolSum);
		}

		protected virtual void UpdateNonOrderQtyCalcCosts(PXCache cache, AMEstimatePriceBreak priceBreak)
		{
			var item = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;

			if (item != null)
			{
				cache.SetValueExt<AMEstimatePriceBreak.fixedLaborCalcCost>(priceBreak, item.FixedLaborCalcCost);
				cache.SetValueExt<AMEstimatePriceBreak.fixedOverheadCalcCost>(priceBreak, item.FixedOverheadCalcCost);
			}
		}

		protected virtual decimal GetVariableLaborCalcCost(AMEstimatePriceBreak priceBreak, AMEstimateOper? row)
		{
			if (row == null) return 0m;
			else if (row.VariableLaborOverride == true && row.VariableLaborCost.HasValue) return row.VariableLaborCost.Value;
			var operCopy = PXCache<AMEstimateOper>.CreateCopy(row);
			operCopy.BaseOrderQty = priceBreak.BaseOrderQty.GetValueOrDefault();
			operCopy.RunTimeHours = PXFormulaAttribute.Evaluate<AMEstimateOper.runTimeHours>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
			return PXFormulaAttribute.Evaluate<AMEstimateOper.variableLaborCalcCost>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
		}

		protected virtual decimal GetMachineCalcCost(AMEstimatePriceBreak priceBreak, AMEstimateOper? row)
		{
			if (row == null) return 0m;
			else if (row.MachineOverride == true && row.MachineCost.HasValue) return row.MachineCost.Value;
			var operCopy = PXCache<AMEstimateOper>.CreateCopy(row);
			operCopy.BaseOrderQty = priceBreak.BaseOrderQty.GetValueOrDefault();
			operCopy.MachineTimeHours = PXFormulaAttribute.Evaluate<AMEstimateOper.machineTimeHours>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
			return PXFormulaAttribute.Evaluate<AMEstimateOper.machineCalcCost>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
		}

		protected virtual decimal GetMaterialBasedCalcCost(AMEstimatePriceBreak priceBreak, AMEstimateOper? row, string matlFieldName)
		{
			if (row == null) return 0m;

			switch (matlFieldName)
			{
				case nameof(AMEstimatePriceBreak.materialCalcCost):
					if (row.MaterialOverride == true && row.MaterialCost.HasValue) return row.MaterialCost.Value;
					break;
				case nameof(AMEstimatePriceBreak.subcontractCalcCost):
					if (row.SubcontractOverride == true && row.SubcontractCost.HasValue) return row.SubcontractCost.Value;
					break;
			}

			var sum = 0.0m;
			foreach (AMEstimateMatl matl in PXSelect<AMEstimateMatl,
				Where<AMEstimateMatl.estimateID, Equal<Required<AMEstimateOper.estimateID>>,
				And<AMEstimateMatl.revisionID, Equal<Required<AMEstimateOper.revisionID>>,
				And<AMEstimateMatl.operationID, Equal<Required<AMEstimateOper.operationID>>>>>>.Select(Base, row.EstimateID, row.RevisionID, row.OperationID))
			{
				bool matlApplicable = false;

				switch (matlFieldName)
				{
					case nameof(AMEstimatePriceBreak.materialCalcCost):
						matlApplicable = matl.MaterialType != AMMaterialType.Subcontract;
						break;
					case nameof(AMEstimatePriceBreak.subcontractCalcCost):
						matlApplicable = matl.MaterialType == AMMaterialType.Subcontract && matl.SubcontractSource != AMSubcontractSource.VendorSupplied;
						break;
					case nameof(AMEstimatePriceBreak.referenceMaterialCost):
						matlApplicable = matl.MaterialType == AMMaterialType.Subcontract && matl.SubcontractSource == AMSubcontractSource.VendorSupplied;
						break;
				}

				if (!matlApplicable)
					continue;

				var matlCopy = PXCache<AMEstimateMatl>.CreateCopy(matl);
				matlCopy.BaseOrderQty = priceBreak.BaseOrderQty.GetValueOrDefault();
				var totalQtyRequired = (decimal?)PXFormulaAttribute.Evaluate<AMEstimateMatl.totalQtyRequired>(Base.Caches[typeof(AMEstimateMatl)], matlCopy) ?? 0m;
				var cost = matlCopy.UnitCost.GetValueOrDefault() * totalQtyRequired;

				sum += cost;
			}

			return sum;
		}

		protected virtual decimal GetMaterialCalcCost(AMEstimatePriceBreak priceBreak, AMEstimateOper? row)
		{
			return GetMaterialBasedCalcCost(priceBreak, row, nameof(AMEstimatePriceBreak.materialCalcCost));
		}

		protected virtual decimal GetSubcontractCalcCost(AMEstimatePriceBreak priceBreak, AMEstimateOper? row)
		{
			return GetMaterialBasedCalcCost(priceBreak, row, nameof(AMEstimatePriceBreak.subcontractCalcCost));
		}

		protected virtual decimal GetReferenceMaterialCalcCost(AMEstimatePriceBreak priceBreak, AMEstimateOper? row)
		{
			return GetMaterialBasedCalcCost(priceBreak, row, nameof(AMEstimatePriceBreak.referenceMaterialCost));
		}

		protected virtual decimal GetVariableOverheadCalcCost(AMEstimatePriceBreak priceBreak, AMEstimateOper? row)
		{
			if (row == null) return 0m;
			else if (row.VariableOverheadOverride == true && row.VariableOverheadCost.HasValue) return row.VariableOverheadCost.Value;

			decimal sum = 0.0m;
			var operCopy = PXCache<AMEstimateOper>.CreateCopy(row);
			operCopy.BaseOrderQty = priceBreak.BaseOrderQty.GetValueOrDefault();

			foreach (AMEstimateOvhd ovhd in PXSelect<AMEstimateOvhd,
				Where<AMEstimateOvhd.estimateID, Equal<Required<AMEstimateOper.estimateID>>,
				And<AMEstimateOvhd.revisionID, Equal<Required<AMEstimateOper.revisionID>>,
				And<AMEstimateOvhd.operationID, Equal<Required<AMEstimateOper.operationID>>>>>>.Select(Base, operCopy.EstimateID, operCopy.RevisionID, operCopy.OperationID))
			{
				switch (ovhd.OvhdType)
				{
					case OverheadType.VarLaborHrs:
						operCopy.RunTimeHours = PXFormulaAttribute.Evaluate<AMEstimateOper.runTimeHours>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
						sum += ovhd.OverheadCostRate.GetValueOrDefault() *
							ovhd.OFactor.GetValueOrDefault() * ((operCopy.SetupTime / 60.0m) + operCopy.RunTimeHours) ?? 0m;
						break;
					case OverheadType.VarLaborCost:
						operCopy.RunTimeHours = PXFormulaAttribute.Evaluate<AMEstimateOper.runTimeHours>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
						operCopy.VariableLaborCalcCost = PXFormulaAttribute.Evaluate<AMEstimateOper.variableLaborCalcCost>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
						operCopy.VariableLaborCost = PXFormulaAttribute.Evaluate<AMEstimateOper.variableLaborCost>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
						sum += ovhd.OverheadCostRate.GetValueOrDefault() *
							ovhd.OFactor.GetValueOrDefault() * (operCopy.VariableLaborCost.GetValueOrDefault() + operCopy.FixedLaborCost.GetValueOrDefault());
						break;
					case OverheadType.VarMatlCost:
						operCopy.MaterialCalcCost = PXFormulaAttribute.Evaluate<AMEstimateOper.materialCalcCost>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
						sum += ovhd.OverheadCostRate.GetValueOrDefault() * ovhd.OFactor.GetValueOrDefault() * operCopy.MaterialCost.GetValueOrDefault();
						break;
					case OverheadType.VarMachHrs:
						operCopy.MachineTimeHours = PXFormulaAttribute.Evaluate<AMEstimateOper.machineTimeHours>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
						sum += ovhd.OverheadCostRate.GetValueOrDefault() * ovhd.OFactor.GetValueOrDefault() * operCopy.MachineTimeHours.GetValueOrDefault();
						break;
					case OverheadType.VarQtyComp:
					case OverheadType.VarQtyTot:
						sum += ovhd.OverheadCostRate.GetValueOrDefault() * ovhd.OFactor.GetValueOrDefault() * operCopy.BaseOrderQty.GetValueOrDefault();
						break;
				}
			}

			return sum;
		}

		protected virtual decimal GetToolCalcCost(AMEstimatePriceBreak priceBreak, AMEstimateOper? row)
		{
			if (row == null) return 0m;
			else if (row.VariableOverheadOverride == true && row.ToolCost.HasValue) return row.ToolCost.Value;
			var operCopy = PXCache<AMEstimateOper>.CreateCopy(row);
			operCopy.BaseOrderQty = priceBreak.BaseOrderQty.GetValueOrDefault();
			return PXFormulaAttribute.Evaluate<AMEstimateOper.toolCalcCost>(Base.Caches[typeof(AMEstimateOper)], operCopy) as decimal? ?? 0m;
		}
		#endregion

		protected virtual void CopyPriceBreaks(AMEstimateItem item, string origEstimateID, string origRevisionID)
		{
			item.HasPriceBreak = false;
			item.LineCntrPriceBreak = 0;
			item.PriceBreakPrimaryLineNbr = 0;

			foreach (AMEstimatePriceBreak priceBreak in PXSelect<AMEstimatePriceBreak,
								Where<AMEstimatePriceBreak.estimateID, Equal<Required<AMEstimateItem.estimateID>>,
									And<AMEstimatePriceBreak.revisionID, Equal<Required<AMEstimateItem.revisionID>>>>>
								.Select(Base, origEstimateID, origRevisionID).RowCast<AMEstimatePriceBreak>()
								.OrderByDescending(pb => pb.IsPrimary))
			{
				var newPriceBreak = PriceBreaks.Cache.CreateCopy(priceBreak) as AMEstimatePriceBreak;
				if (newPriceBreak == null)
				{
					continue;
				}

				newPriceBreak.EstimateID = null;
				newPriceBreak.RevisionID = null;
				newPriceBreak.InventoryID = null;
				newPriceBreak.NoteID = null;

				// If override costs/markup specified on previous price break, use the values from previous price break instead of parent item
				if (priceBreak.FixedLaborOverride == true)
					newPriceBreak.FixedLaborCost = priceBreak.FixedLaborCost;
				if (priceBreak.VariableLaborOverride == true)
					newPriceBreak.VariableLaborCost = priceBreak.VariableLaborCost;
				if (priceBreak.MachineOverride == true)
					newPriceBreak.MachineCost = priceBreak.MachineCost;
				if (priceBreak.MaterialOverride == true)
					newPriceBreak.MaterialCost = priceBreak.MaterialCost;
				if (priceBreak.SubcontractOverride == true)
					newPriceBreak.SubcontractCost = priceBreak.SubcontractCost;
				if (priceBreak.FixedOverheadOverride == true)
					newPriceBreak.FixedOverheadCost = priceBreak.FixedOverheadCost;
				if (priceBreak.VariableOverheadOverride == true)
					newPriceBreak.VariableOverheadCost = priceBreak.VariableOverheadCost;
				if (priceBreak.ToolOverride == true)
					newPriceBreak.ToolCost = priceBreak.ToolCost;
				if (priceBreak.PriceOverride == true)
					newPriceBreak.UnitPrice = priceBreak.UnitPrice;
				if (priceBreak.MarkupPctOverride == true)
					newPriceBreak.MarkupPct = priceBreak.MarkupPct;

				newPriceBreak = PriceBreaks.Insert(newPriceBreak);

				if (item.RoundUpUnitPrice == true)
				{
					RoundPriceBreakUnitPrice(newPriceBreak);
				}

				// Copy file attachments and notes from old price break to new after insert of new
				PXNoteAttribute.CopyNoteAndFiles(PriceBreaks.Cache, priceBreak, PriceBreaks.Cache, newPriceBreak, true, true);

				newPriceBreak = PriceBreaks.Update(newPriceBreak);
			}
		}
	}

	public class EstimateMaintPriceBreak : AMEstimateItemPriceBreakExtension<EstimateMaint, AMEstimateItem>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>();

		#region Method Overrides
		/// Overrides <seealso cref="EstimateMaint.EnableRecords(bool)"/>
		[PXOverride]
		public void EnableRecords(bool enableRecords,
			Action<bool> base_EnableRecords)
		{
			base_EnableRecords(enableRecords);

			PriceBreaks.AllowUpdate = enableRecords;
			PriceBreaks.AllowInsert = enableRecords;
			PriceBreaks.AllowDelete = enableRecords;
		}
		#endregion

		#region Calc Methods
		protected virtual void _(Events.RowUpdated<AMEstimateOper> e)
		{
			HandleOperRowChange(e.Cache, e.OldRow, e.Row);
		}

		protected virtual void _(Events.RowInserted<AMEstimateOper> e)
		{
			HandleOperRowChange(e.Cache, null, e.Row);
		}

		protected virtual void _(Events.RowDeleted<AMEstimateOper> e)
		{
			HandleOperRowChange(e.Cache, e.Row, null);
		}
		#endregion

		public delegate void CopyFromEstimateDelegate(string estimateId, string revisionId);

		/// Overrides <seealso cref="EstimateMaint.CopyFromEstimate(string, string)"/>
		[PXOverride]
		public void CopyFromEstimate(string estimateId, string revisionId,
			CopyFromEstimateDelegate base_CopyFromEstimate) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_CopyFromEstimate(estimateId, revisionId);

			CopyPriceBreaks(Base.Documents.Current, estimateId, revisionId);
		}
	}

	public class EstimateOperMaintPriceBreak : AMEstimateItemPriceBreakExtension<EstimateOperMaint, AMEstimateOper>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>();

		#region Calc Methods
		protected virtual void _(Events.RowUpdated<AMEstimateOper> e)
		{
			var estItem = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			if (estItem != null)
			{
				RecalcAllOperations(estItem);
			}
		}
		protected virtual void _(Events.RowInserted<AMEstimateOper> e)
		{
			var estItem = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			if (estItem != null)
			{
				RecalcAllOperations(estItem);
			}
		}
		protected virtual void _(Events.RowDeleted<AMEstimateOper> e)
		{
			var estItem = Base.Caches[typeof(AMEstimateItem)].Current as AMEstimateItem;
			if (estItem != null)
			{
				RecalcAllOperations(estItem);
			}
		}
		#endregion
	}

	public class EstimateCopyPriceBreak : AMEstimateItemPriceBreakExtension<EstimateCopy, AMEstimateItem>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>();

		public delegate void CopyAllEstimateChildrenDelegate(AMEstimateItem fromEstimateItem, AMEstimateItem toEstimateItem, bool resetNoteID);
		/// Overrides <seealso cref="EstimateCopy.CopyAllEstimateChildren(AMEstimateItem, AMEstimateItem, bool)"/>
		[PXOverride]
		public void CopyAllEstimateChildren(AMEstimateItem fromEstimateItem, AMEstimateItem toEstimateItem, bool resetNoteID,
			CopyAllEstimateChildrenDelegate base_CopyAllEstimateChildren) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			base_CopyAllEstimateChildren(fromEstimateItem, toEstimateItem, resetNoteID);

			CopyPriceBreaks(toEstimateItem, fromEstimateItem.EstimateID, fromEstimateItem.RevisionID);
		}
	}
}
