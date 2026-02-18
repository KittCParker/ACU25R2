using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions;
using PX.Data;
using System;
using System.Linq;
using PX.Objects.CS;
using PX.Objects.CM.Extensions;
using PX.Objects.Extensions.MultiCurrency;

namespace PX.Objects.AP
{
	public class AffectedPOOrdersByAPRelease : AffectedPOOrdersByPOLine<AffectedPOOrdersByAPRelease, APReleaseProcess>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();
		}

		private POOrder[] _affectedOrders;

		protected override bool EntityIsAffected(POOrder entity)
		{
			if (entity.OrderType == POOrderType.RegularSubcontract)
				return false;
			return base.EntityIsAffected(entity);
		}

		/// Overrides <seealso cref="PXGraph.Persist()"/>
		[PXOverride]
		public override void Persist(
			Action base_Persist)
		{
			_affectedOrders = GetAffectedEntities().ToArray();

			base_Persist();
		}

		/// Overrides <seealso cref="APReleaseProcess.PerformPersist(PXGraph.IPersistPerformer)"/>
		/// and <see cref="PO.GraphExtensions.APReleaseProcessExt.UpdatePOOnRelease.PerformPersist(PXGraph.IPersistPerformer)"/>
		[PXOverride]
		public void PerformPersist(PXGraph.IPersistPerformer persister,
			Action<PXGraph.IPersistPerformer> base_PerformPersist)
		{
			base_PerformPersist(persister);

			if (_affectedOrders != null)
			{
				ProcessAffectedEntities(_affectedOrders);
				_affectedOrders = null;
			}
		}

		#region Update blanket rows

		protected override POLine UpdateBlanketRow(PXCache cache, POLine normalRow, POLine normalOldRow, bool hardCheck)
		{
			POLine blanketRow = null;
			if (!cache.ObjectsEqual<POLine.billedQty, POLine.curyBilledAmt>(normalRow, normalOldRow))
			{
				blanketRow = FindBlanketRow(cache, normalRow);
				if (blanketRow == null)
					throw new PXArgumentException(nameof(blanketRow));
				blanketRow = UpdateBilledQty(cache, blanketRow, normalRow, normalOldRow);
				if (blanketRow != null)
				{
					blanketRow = (POLine)cache.Update(blanketRow);

					//different rules to complete/close lines in APReleaseProcessExt.UpdatePOOnRelease.UpdatePOLine
					hardCheck |= POLineType.IsService(blanketRow.LineType) && blanketRow.CompletePOLine == CompletePOLineTypes.Quantity
						|| blanketRow.CompletePOLine == CompletePOLineTypes.Amount && normalOldRow.Closed == false && normalRow.Closed == true;
				}
			}

			blanketRow = base.UpdateBlanketRow(cache, normalRow, normalOldRow, hardCheck) ?? blanketRow;

			return blanketRow;
		}

		protected virtual POLine UpdateBilledQty(PXCache cache, POLine blanketRow, POLine normalRow, POLine normalOldRow)
		{
			var normalOrder = PXParentAttribute.SelectParent<POOrder>(cache, normalRow);
			var blanketOrder = PXParentAttribute.SelectParent<POOrder>(cache, blanketRow);

			var billedQtyDiff = normalRow.UOM == blanketRow.UOM
				? normalRow.BilledQty - normalOldRow.BilledQty
				: (blanketRow.InventoryID == null
					? INUnitAttribute.ConvertGlobal(Base, normalRow.UOM, blanketRow.UOM, normalRow.BaseBilledQty - normalOldRow.BaseBilledQty ?? 0, INPrecision.QUANTITY)
					: INUnitAttribute.ConvertFromBase(cache, blanketRow.InventoryID, blanketRow.UOM, normalRow.BaseBilledQty - normalOldRow.BaseBilledQty ?? 0, INPrecision.QUANTITY));
			blanketRow.BilledQty += billedQtyDiff;

			CurrencyInfo blanketCuryInfo = Base.FindImplementation<IPXCurrencyHelper>().GetCurrencyInfo(blanketRow.CuryInfoID);
			if (normalOrder.CuryID == blanketOrder.CuryID)
				blanketRow.CuryBilledAmt += normalRow.CuryBilledAmt - normalOldRow.CuryBilledAmt ?? 0;
			else
				blanketRow.CuryBilledAmt += blanketCuryInfo.CuryConvCury(normalRow.BilledAmt - normalOldRow.BilledAmt ?? 0);

			return blanketRow;
		}

		#endregion
	}
}
