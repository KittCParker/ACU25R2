using PX.Data;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.LandedCosts;
using System;
using System.Collections.Generic;

namespace PX.Objects.PM.MaterialManagement
{
	public class POLandedCostDocEntryMaterialExt : PXGraphExtension<POLandedCostDocEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
		}

		/// Overrides <seealso cref="POLandedCostDocEntry.GetInAdjustmentFactory(PXGraph)"/>
		[PXOverride]
		public LandedCostINAdjustmentFactory GetInAdjustmentFactory(PXGraph graph,
			Func<PXGraph, LandedCostINAdjustmentFactory> base_GetInAdjustmentFactory)
		{
			return new PMLandedCostINAdjustmentFactory(graph);
		}
	}

	public class PMLandedCostINAdjustmentFactory : LandedCostINAdjustmentFactory
	{
		public PMLandedCostINAdjustmentFactory(PXGraph graph):base(graph)
		{
		
		}

		protected override INTran[] CreateTransactions(POLandedCostDoc doc, POLandedCostDetail landedCostDetail, IEnumerable<LandedCostAllocationService.POLandedCostReceiptLineAdjustment> pOLinesToProcess)
		{
			INTran[] result =  base.CreateTransactions(doc, landedCostDetail, pOLinesToProcess);

			Dictionary<string, POReceiptLine> lookup = new Dictionary<string, POReceiptLine>();
			foreach (LandedCostAllocationService.POLandedCostReceiptLineAdjustment poreceiptline in pOLinesToProcess)
			{
				string key = string.Format("{0}.{1}", poreceiptline.ReceiptLine.ReceiptNbr, poreceiptline.ReceiptLine.LineNbr);
				if (!lookup.ContainsKey(key))
				{
					lookup.Add(key, poreceiptline.ReceiptLine);
				}
			}

			foreach (INTran tran in result)
			{
				string key = string.Format("{0}.{1}", tran.POReceiptNbr, tran.POReceiptLineNbr);

				POReceiptLine line;
				if (lookup.TryGetValue(key, out line))
				{
					tran.ProjectID = line.ProjectID;
					tran.TaskID = line.TaskID;
					tran.CostCodeID = line.CostCodeID;
				}
			}

			return result;
		}
	}
}
