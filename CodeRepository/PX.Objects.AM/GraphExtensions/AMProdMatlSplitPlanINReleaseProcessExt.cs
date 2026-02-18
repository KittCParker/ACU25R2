using PX.Objects.IN;
using PX.Objects.IN.InventoryRelease;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.AM.GraphExtensions
{
	public class AMProdMatlSplitPlanINReleaseProcessExt : AMProdMatlSplitPlan<INReleaseProcess>
	{
		public static bool IsActive() => INReleaseProcessAMExtension.IsActive();

		protected override INItemPlan FetchPlan(AMProdMatlSplit origRow)
		{
			if (origRow != null && origRow.PlanID.GetValueOrDefault() > 0)
			{
				return FetchCachedPlan(origRow) ?? base.FetchPlan(origRow);
			}

			return base.FetchPlan(origRow);
		}

		protected override AMProdItem GetParentProdItem(AMProdMatlSplit split)
				=> (AMProdItem)Base.Caches[typeof(AMProdItem)].Locate(new AMProdItem { OrderType = split?.OrderType, ProdOrdID = split?.ProdOrdID })
		?? base.GetParentProdItem(split);


		protected override AMProdOper GetParentProdOper(AMProdMatlSplit split)
				=> (AMProdOper)Base.Caches[typeof(AMProdOper)].Locate(new AMProdOper { OrderType = split?.OrderType, ProdOrdID = split?.ProdOrdID,
					OperationID = split?.OperationID })
		?? base.GetParentProdOper(split);


		protected override AMProdMatl GetParentProdMatl(AMProdMatlSplit split)
				=> (AMProdMatl)Base.Caches[typeof(AMProdMatl)].Locate(new AMProdMatl { OrderType = split?.OrderType, ProdOrdID = split?.ProdOrdID,
					OperationID = split?.OperationID, LineID = split.LineID })
		?? base.GetParentProdMatl(split);
	}
}
