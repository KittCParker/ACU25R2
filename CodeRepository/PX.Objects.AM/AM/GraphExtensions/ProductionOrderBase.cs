#nullable enable
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Base graph extension for shared production order updates.
	/// </summary>
	public abstract class ProductionOrderBase<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		protected virtual void _(Events.RowPersisted<AMProdEvnt> e)
		{
			if ((e.Operation & PXDBOperation.Command) == PXDBOperation.Insert && e.TranStatus == PXTranStatus.Aborted && e.Exception is PXLockViolationException)
			{
				var correctedProdEvnt = CorrectProdEvntLineCounter(e.Row);
				if (correctedProdEvnt != null)
				{
					// If code is in a PXTransactionScrope, this will not work (will fail and not retry)
					e.Cache.SetValue<AMProdEvnt.lineNbr>(e.Row, correctedProdEvnt.LineNbr);
					e.Cache.ResetPersisted(e.Row);
					((PXLockViolationException)e.Exception).Retry = true;
				}
			}
		}

		/// <summary>
		/// Value of <see cref="AMPSetup.InclScrap"/>
		/// </summary>
		public virtual bool IsIncludeScrap()
			=> ((AMPSetup)Base.Caches[typeof(AMPSetup)].Current ?? SelectFrom<AMPSetup>.View.Select(Base))?.InclScrap == true;

		/// <summary>
		/// Determine/update the correct total qty values for each operation.
		/// Material total updated as operations are updated.
		/// </summary>
		public virtual void UpdateOperationQty(AMProdItem amProdItem, List<AMProdOper> amProdOpers)
		{
			Base.FieldUpdated.AddHandler<AMProdOper.baseTotalQty>((cache, args) =>
			{
				UpdateOperationMaterial(amProdItem, (AMProdOper)args.Row);
			});

			UpdateOperationQtyWithoutMaterial(amProdItem, amProdOpers);
		}

		public virtual void UpdateOperationMaterial(AMProdItem prodItem, AMProdOper prodOper)
		{
			UpdateOperationMaterial(prodItem, prodOper, PXSelect<AMProdMatl,
					Where<AMProdMatl.orderType, Equal<Current<AMProdOper.orderType>>,
						And<AMProdMatl.prodOrdID, Equal<Current<AMProdOper.prodOrdID>>,
							And<AMProdMatl.operationID, Equal<Current<AMProdOper.operationID>>>>>>.SelectMultiBound(Base, new object[] { prodOper }).ToFirstTableList());
		}

		public virtual void UpdateOperationMaterial(AMProdItem amProdItem, AMProdOper prodOper, List<AMProdMatl> prodMatls)
		{
			if (prodMatls == null) { return; }
			foreach (var prodMaterial in prodMatls)
			{
				UpdateOperationMaterial(amProdItem, prodOper, prodMaterial);
			}
		}

		public virtual AMProdMatl UpdateOperationMaterial(AMProdItem amProdItem, AMProdOper prodOper, AMProdMatl prodMaterial)
		{
			prodMaterial.BaseOperTotalQty = prodOper.BaseTotalQty;
			prodMaterial.TotalQtyRequired = PXFormulaAttribute.Evaluate<AMProdMatl.totalQtyRequired>(Base.Caches<AMProdMatl>(), prodMaterial) as decimal? ?? 0m;
			prodMaterial.QtyRemaining = PXFormulaAttribute.Evaluate<AMProdMatl.qtyRemaining>(Base.Caches<AMProdMatl>(), prodMaterial) as decimal? ?? 0m;
			var currentStatus = GetMaterialStatus(amProdItem, prodMaterial);
			prodMaterial.StatusID = currentStatus;
			return Base.Caches<AMProdMatl>().Update(prodMaterial);
		}

		/// <summary>
		/// Determine/update the correct total qty values for each operation.
		/// Material total updated as operations are updated.
		/// </summary>
		public virtual void UpdateOperationQtyWithoutMaterial(AMProdItem amProdItem, List<AMProdOper> amProdOpers)
		{
			List<AMProdOper> opersListCopy = amProdOpers.Select(op => PXCache<AMProdOper>.CreateCopy(op)).ToList();

			foreach (var updatedOper in GetUpdateOperationQty(amProdItem, opersListCopy))
			{
				Base.Caches[typeof(AMProdOper)].Update(updatedOper);
			}
		}

		/// <summary>
		/// Determine the correct total qty values for each operation.
		/// </summary>
		/// <param name="amProdItem">production order</param>
		/// <param name="amProdOpers">list of production operations</param>
		/// <param name="includeScrap">is scrap included in completions</param>
		/// <returns>Operations to be updated</returns>
		public virtual List<AMProdOper> GetUpdateOperationQty(AMProdItem amProdItem, List<AMProdOper> amProdOpers)
		{
			return SetOperationTotalQty(amProdItem, SetOperationQtyToProd(amProdItem, amProdOpers));
		}

		protected virtual List<AMProdOper> SetOperationTotalQty(AMProdItem amProdItem, List<AMProdOper> amProdOpers)
		{
			var list = new List<AMProdOper>();
			if (!amProdOpers.Any() || amProdItem?.ProdOrdID == null)
				return list;
			var scrapTotal = 0m;
			var scrapBaseTotal = 0m;
			var includeScrap = IsIncludeScrap();
			var scrapMultipler = includeScrap ? -1 : 1;
			var sortedOpers = includeScrap ? amProdOpers.OrderBy(x => x.OperationCD) : amProdOpers.OrderByDescending(x => x.OperationCD);
			foreach (var prodOper in sortedOpers)
			{
				if (!includeScrap)
				{
					if (!prodOper.AutoReportQty.GetValueOrDefault())
					{
						scrapTotal = 0m;
						scrapBaseTotal = 0m;
					}

					scrapTotal += Math.Abs(prodOper.QtyScrapped.GetValueOrDefault());
					scrapBaseTotal += Math.Abs(prodOper.BaseQtyScrapped.GetValueOrDefault());
				}

				var calculatedTotalQty = amProdItem.QtytoProd.GetValueOrDefault() + (scrapTotal * scrapMultipler);
				var calculatedBaseTotalQty = amProdItem.BaseQtytoProd.GetValueOrDefault() + (scrapBaseTotal * scrapMultipler);

				if (calculatedTotalQty != prodOper.TotalQty ||
					calculatedBaseTotalQty != prodOper.BaseTotalQty)
				{
					prodOper.TotalQty = calculatedTotalQty;
					prodOper.BaseTotalQty = calculatedBaseTotalQty;
				}

				if (includeScrap)
				{
					scrapTotal += Math.Abs(prodOper.QtyScrapped.GetValueOrDefault());
					scrapBaseTotal += Math.Abs(prodOper.BaseQtyScrapped.GetValueOrDefault());
				}

				list.Add(prodOper);
			}

			return includeScrap ? list : list.OrderBy(x => x.OperationCD).ToList();
		}

		public virtual List<AMProdOper> SetOperationQtyToProd(AMProdItem amProdItem, List<AMProdOper> amProdOpers)
		{
			var list = new List<AMProdOper>();
			if (!amProdOpers.Any() || amProdItem?.ProdOrdID == null)
				return list;
			var nextOperQty = amProdItem.QtytoProd.GetValueOrDefault();
			var nextOperQtyBase = amProdItem.BaseQtytoProd.GetValueOrDefault();
			var orderedOpeations = amProdOpers.OrderBy(x => x.OperationCD).ToList();

			var hasControlPoints = false;
			var minControlQtyInitialized = false;
			var minControlQty = 0m;
			var minControlBaseQty = 0m;
			var lastOperationID = orderedOpeations.Last().OperationID;
			foreach (var prodOper in orderedOpeations)
			{
				var isLastOper = prodOper.OperationID == lastOperationID;
				var isControlPoint = prodOper.ControlPoint.GetValueOrDefault() && !isLastOper;
				hasControlPoints |= isControlPoint;

				if (isControlPoint)
				{
					minControlQty = minControlQtyInitialized ? Math.Min(minControlQty, prodOper.QtyComplete.GetValueOrDefault()) : prodOper.QtyComplete.GetValueOrDefault();
					minControlBaseQty = minControlQtyInitialized ? Math.Min(minControlBaseQty, prodOper.BaseQtyComplete.GetValueOrDefault()) : prodOper.BaseQtyComplete.GetValueOrDefault();
					minControlQtyInitialized = true;
				}

				prodOper.QtytoProd = nextOperQty;
				prodOper.BaseQtytoProd = nextOperQtyBase;

				if (isLastOper && hasControlPoints && !amProdItem.AutoBackwardReporting.GetValueOrDefault())
				{
					prodOper.QtytoProd = minControlQty - prodOper.QtyComplete;
					prodOper.BaseQtytoProd = minControlBaseQty - prodOper.BaseQtyComplete;
				}

				list.Add(prodOper);

				if (prodOper.AutoReportQty.GetValueOrDefault() || (amProdItem.AutoBackwardReporting.GetValueOrDefault() && prodOper.ControlPoint.GetValueOrDefault()))
				{
					nextOperQty = prodOper.QtyComplete.GetValueOrDefault();
					nextOperQtyBase = prodOper.BaseQtyComplete.GetValueOrDefault();
					continue;
				}

				if (IsIncludeScrap())
				{
					nextOperQty -= prodOper.QtyScrapped.GetValueOrDefault();
					nextOperQtyBase -= prodOper.BaseQtyScrapped.GetValueOrDefault();
				}
			}

			return list;
		}

		public virtual string? GetMaterialStatus(AMProdItem prodItem, AMProdMatl prodMatl)
			=> GetMaterialStatus(prodItem, prodMatl, false);

		public virtual string? GetMaterialStatus(AMProdItem prodItem, AMProdMatl prodMatl, bool forceComplete)
		{
			if (prodItem == null || prodMatl == null) return null;

			if (prodItem.Canceled == true) return ProductionOrderStatus.Cancel;

			if (prodItem.Released == false) return ProductionOrderStatus.Planned;

			if (prodItem.Closed == true) return ProductionOrderStatus.Closed;

			if ((forceComplete && prodItem.Completed == true) || prodItem.Locked == true) return ProductionOrderStatus.Completed;

			if (prodMatl.QtyActual == 0 && prodItem.Completed == true) return ProductionOrderStatus.Released;

			if (prodMatl.QtyRemaining == 0 && prodItem.Completed == true) return ProductionOrderStatus.Completed;

			if (prodItem.Completed == true) return ProductionOrderStatus.InProcess;

			if (prodMatl.QtyActual == 0) return ProductionOrderStatus.Released;

			if (prodMatl.QtyRemaining == 0) return ProductionOrderStatus.Completed;

			return ProductionOrderStatus.InProcess;
		}

		public virtual int GetMaxProdEvntLineCounter(IProdOrder prodOrder)
			=> ((AMProdEvnt)SelectFrom<AMProdEvnt>.
				Where<AMProdEvnt.orderType.IsEqual<@P.AsString.Fixed.ASCII>.
					And<AMProdEvnt.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>.
				OrderBy<AMProdEvnt.lineNbr.Desc>.
				View.SelectWindowed(Base, 0, 1, prodOrder?.OrderType, prodOrder?.ProdOrdID))?.LineNbr ?? 0;

		protected virtual AMProdEvnt CorrectProdEvntLineCounter(AMProdEvnt prodEvnt)
		{
			if (prodEvnt == null) { return null; }

			var prodItem = AMProdItem.PK.Find(Base, prodEvnt.OrderType, prodEvnt.ProdOrdID);
			if (prodItem?.ProdOrdID == null)
			{
				return prodEvnt;
			}

			var maxInCache = Base.Caches<AMProdEvnt>().Inserted.RowCast<AMProdEvnt>()
				.Where(r => r.IsSameOrder(prodItem)).Max(m => m.LineNbr.GetValueOrDefault());

			PXTrace.WriteWarning(Messages.GetLocal(Messages.CorrectingHistoryLineCountersForProduction, prodItem.OrderType, prodItem.ProdOrdID));

			var nextLineCntr = Math.Max(GetMaxProdEvntLineCounter(prodItem), maxInCache) + 1;
			UpdateProdItemLineCntrEvent(prodItem, nextLineCntr);
			var newCopy = PXCache<AMProdEvnt>.CreateCopy(prodEvnt);
			if (newCopy.LineNbr >= nextLineCntr)
			{
				return null;
			}

			newCopy.LineNbr = nextLineCntr;
			return newCopy;
		}

		protected virtual void UpdateProdItemLineCntrEvent(AMProdItem prodItem, int? maxLineNbr)
		{
			if (prodItem.LineCntrEvnt.GetValueOrDefault() >= maxLineNbr)
			{
				return;
			}

			prodItem.LineCntrEvnt = maxLineNbr;
			Base.Caches<AMProdItem>().Current = Base.Caches<AMProdItem>().Update(prodItem);
		}
	}
}
