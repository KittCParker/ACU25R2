using System;
using PX.Common;
using PX.Data;
using PX.Objects.IN.InventoryRelease;
using PX.Objects.IN.InventoryRelease.DAC;

namespace PX.Objects.IN.GraphExtensions.INReleaseProcessExt
{
	public class SpecialOrderCostCenterSupport : PXGraphExtension<INReleaseProcess>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();

		/// Overrides <seealso cref="INReleaseProcess.UpdateSplitDestinationLocation(INTran, INTranSplit, int?)"/>
		[PXOverride]
		public void UpdateSplitDestinationLocation(INTran tran, INTranSplit split, int? value,
			Action<INTran, INTranSplit, int?> base_UpdateSplitDestinationLocation)
		{
			base_UpdateSplitDestinationLocation(tran, split, value);

			if (split.SkipCostUpdate == true && CostLayerType.Special.IsIn(tran.CostLayerType, tran.ToCostLayerType))
			{
				if (tran.CostCenterID != tran.ToCostCenterID)
				{
					split.SkipCostUpdate = false;
					Base.intransplit.Cache.MarkUpdated(split, assertError: true);
				}
			}
		}

		/// Overrides <seealso cref="INReleaseProcess.CreatePositiveOneStepTransferINTran(INRegister, INTran, INTranSplit)"/>
		[PXOverride]
		public INTran CreatePositiveOneStepTransferINTran(INRegister doc, INTran tran, INTranSplit split,
			Func<INRegister, INTran, INTranSplit, INTran> base_CreatePositiveOneStepTransferINTran)
		{
			INTran newtran = base_CreatePositiveOneStepTransferINTran(doc, tran, split);

			newtran.SpecialOrderCostCenterID = (newtran.ToCostLayerType == CostLayerType.Special) ? newtran.ToCostCenterID : null;
			newtran.IsSpecialOrder = (newtran.ToCostLayerType == CostLayerType.Special);
			newtran.ToSpecialOrderCostCenterID = null;

			return newtran;
		}

		/// Overrides <seealso cref="INReleaseProcess.UseStandardCost(string, INTran)"/>
		[PXOverride]
		public bool UseStandardCost(string valMethod, INTran tran,
			Func<string, INTran, bool> base_UseStandardCost)
			=> base_UseStandardCost(valMethod, tran) && tran.CostLayerType != CostLayerType.Special;

		/// Overrides <seealso cref="INReleaseProcess.AccumOversoldCostStatus(INTran, INTranSplit, InventoryItem)"/>
		[PXOverride]
		public INCostStatus AccumOversoldCostStatus(INTran tran, INTranSplit split, InventoryItem item,
			Func<INTran, INTranSplit, InventoryItem, INCostStatus> base_AccumOversoldCostStatus)
		{
			if (tran.CostLayerType == CostLayerType.Special)
			{
				throw new PXException(Messages.SpecialCostLayerNegativeQty, item.InventoryCD, tran.SOOrderNbr);
			}

			return base_AccumOversoldCostStatus(tran, split, item);
		}

		/// Overrides <seealso cref="INReleaseProcess.ThrowNegativeQtyException(INTran, INTranSplit, INCostStatus)"/>
		[PXOverride]
		public void ThrowNegativeQtyException(INTran tran, INTranSplit split, INCostStatus lastLayer,
			Action<INTran, INTranSplit, INCostStatus> base_ThrowNegativeQtyException)
		{
			if (tran.CostLayerType == CostLayerType.Special)
			{
				InventoryItem item = InventoryItem.PK.Find(Base, tran.InventoryID);

				throw new PXException(Messages.SpecialCostLayerNegativeQty, item?.InventoryCD, tran.SOOrderNbr);
			}

			base_ThrowNegativeQtyException(tran, split, lastLayer);
		}

		/// Overrides <seealso cref="INReleaseProcess.GetTransitCostSiteID(INTran)"/>
		[PXOverride]
		public int? GetTransitCostSiteID(INTran tran,
			Func<INTran, int?> base_GetTransitCostSiteID)
		{
			if (tran.IsSpecialOrder == true && !Base.IsOneStepTransfer())
			{
				if (Base.IsIngoingTransfer(tran))
				{
					return tran.CostCenterID;
				}
				else if (tran.TranType == INTranType.Transfer)
				{
					return tran.ToCostCenterID;
				}
			}

			return base_GetTransitCostSiteID(tran);
		}

		/// Overrides <seealso cref="INReleaseProcess.Copy(INTran, ReadOnlyCostStatus, InventoryItem)"/>
		[PXOverride]
		public INTran Copy(INTran tran, ReadOnlyCostStatus layer, InventoryItem item,
			Func<INTran, ReadOnlyCostStatus, InventoryItem, INTran> base_Copy)
		{
			INTran newtran = base_Copy(tran, layer, item);
			newtran.IsSpecialOrder = tran.IsSpecialOrder;
			return newtran;
		}
	}
}
