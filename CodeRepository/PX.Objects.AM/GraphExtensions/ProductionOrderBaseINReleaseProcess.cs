#nullable enable
using PX.Common;
using PX.Data;
using PX.Objects.AM.Accumulator;
using PX.Objects.CS;
using PX.Objects.IN.InventoryRelease;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM.GraphExtensions
{
	public class ProductionOrderBaseINReleaseProcess : ProductionOrderBase<INReleaseProcess>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturing>();

		protected override void UpdateProdItemLineCntrEvent(AMProdItem prodItem, int? maxLineNbr)
		{
			var graphExt = Base.GetExtension<INReleaseProcessAMExtension>();
			if (graphExt == null)
			{
				return;
			}

			var prodItemUpdate = graphExt.GetProdItemUpdate(prodItem);
			if (prodItemUpdate != null)
			{
				prodItemUpdate.LineCntrEvnt = maxLineNbr;
				Base.Caches<ProdItemUpdate>().Update(prodItemUpdate);
			}
		}

		public override List<AMProdOper> GetUpdateOperationQty(AMProdItem amProdItem, List<AMProdOper> amProdOpers)
		{
			if (amProdOpers == null || amProdOpers.Count == 0 || amProdItem == null) return amProdOpers;

			var tempProdOpers = new List<AMProdOper>();
			//Simulate updated values to match old release process logic
			foreach (var o in amProdOpers)
			{
				var prodOper = PXCache<AMProdOper>.CreateCopy(o);
				var prodOperU = Base.Caches[typeof(ProdOperUpdate)].Inserted.RowCast<ProdOperUpdate>()
					.Where(r => r.OrderType == prodOper.OrderType && r.ProdOrdID == prodOper.ProdOrdID
					&& r.OperationID == prodOper.OperationID).FirstOrDefault();

				if (prodOperU != null)
				{
					prodOper.QtyComplete += prodOperU.QtyComplete.GetValueOrDefault();
					prodOper.BaseQtyComplete += prodOperU.BaseQtyComplete.GetValueOrDefault();
					prodOper.QtyScrapped += prodOperU.QtyScrapped.GetValueOrDefault();
					prodOper.BaseQtyScrapped += prodOperU.BaseQtyScrapped.GetValueOrDefault();
				}
				tempProdOpers.Add(prodOper);
			}

			var prodItem = PXCache<AMProdItem>.CreateCopy(amProdItem);
			var prodItemU = Base.Caches[typeof(ProdItemUpdate)].Inserted.RowCast<ProdItemUpdate>()
					.Where(r => r.OrderType == prodItem.OrderType && r.ProdOrdID == prodItem.ProdOrdID).FirstOrDefault();
			if (prodItemU != null)
			{
				prodItem.QtyComplete += prodItemU.QtyComplete.GetValueOrDefault();
				prodItem.BaseQtyComplete += prodItemU.BaseQtyComplete.GetValueOrDefault();
				prodItem.QtyScrapped += prodItemU.QtyScrapped.GetValueOrDefault();
				prodItem.BaseQtyScrapped += prodItemU.BaseQtyScrapped.GetValueOrDefault();
			}

			return SetOperationTotalQty(prodItem, SetOperationQtyToProd(prodItem, tempProdOpers));
		}

		public override AMProdMatl UpdateOperationMaterial(AMProdItem amProdItem, AMProdOper prodOper, AMProdMatl prodMaterial)
		{
			var updatedProdMatl = base.UpdateOperationMaterial(amProdItem, prodOper, prodMaterial);
			var cachedSplits = Base.Caches<AMProdMatlSplit>().Cached.RowCast<AMProdMatlSplit>().ToList();
			foreach (var split in cachedSplits.Where(r => r.OrderType == prodMaterial.OrderType && r.ProdOrdID == prodMaterial.ProdOrdID
				&& r.OperationID == prodMaterial.OperationID && r.LineID == prodMaterial.LineID && r.IsAllocated.GetValueOrDefault() == false
				&& !Base.Caches<AMProdMatlSplit>().GetStatus(r).IsDeleted()))
			{
				split.Qty = updatedProdMatl.QtyRemaining.GetValueOrDefault();
				Base.Caches<AMProdMatlSplit>().Update(split);
			}
			return updatedProdMatl;
		}
	}
}
