using System;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.IN;
using PX.Objects.SO;
using PX.Objects.SO.GraphExtensions.SOOrderEntryExt;
using PX.SP;

namespace PX.Objects.AM.GraphExtensions
{
	/// <summary>
	/// Manufacturing extension to SOLineSplitPlanIDAttribute.
	/// Implements "SO to Production" allocation
	/// </summary>
	public class SOLineSplitPlanAM : PXGraphExtension<SOLineSplitPlan, SOOrderEntry>
	{
		public static bool IsActive() => !PortalHelper.IsPortalContext() && PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		public const string SoToProductionPlanType = INPlanConstants.PlanM8;

		/// Overrides <seealso cref="SOLineSplitPlan.InitPlanRequired"/>
		[PXOverride]
		public bool InitPlanRequired(SOLineSplit row, SOLineSplit oldRow,
			Func<SOLineSplit, SOLineSplit, bool> base_InitPlanRequired)
		{
			return base_InitPlanRequired(row, oldRow)
				|| !Base.Caches<SOLineSplit>().ObjectsEqual<SOLineSplit.aMProdCreate>(row, oldRow);
		}

		/// Overrides <seealso cref="SOLineSplitPlan.IsLineLinked"/>
		[PXOverride]
		public bool IsLineLinked(SOLineSplit soLineSplit,
			Func<SOLineSplit, bool> base_IsLineLinked)
		{
			return base_IsLineLinked(soLineSplit) || PXCache<SOLineSplit>.GetExtension<SOLineSplitExt>(soLineSplit)?.AMProdOrdID != null;
		}

		/// Overrides <seealso cref="SOLineSplitPlan.CalcPlanType(INItemPlan, SOLineSplit, SOOrderType, bool)"/>
		[PXOverride]
		public string CalcPlanType(INItemPlan plan, SOLineSplit splitRow, SOOrderType ordertype, bool isOrderOnHold,
			Func<INItemPlan, SOLineSplit, SOOrderType, bool, string> base_CalcPlanType)
		{
			var planType = base_CalcPlanType(plan, splitRow, ordertype, isOrderOnHold);
			if (splitRow?.IsAllocated == false && splitRow?.AMProdCreate == true)
			{
				planType = SoToProductionPlanType;
			}

			return planType;
		}

		/// Overrides <seealso cref="SOLineSplitPlan.DefaultValues"/>
		[PXOverride]
		public INItemPlan DefaultValues(INItemPlan planRow, SOLineSplit splitRow,
			Func<INItemPlan, SOLineSplit, INItemPlan> base_DefaultValues)
		{
			var splitRowExt = PXCache<SOLineSplit>.GetExtension<SOLineSplitExt>(splitRow);
			var isProductionLinked = splitRowExt != null && splitRow.AMProdCreate.GetValueOrDefault() && !string.IsNullOrWhiteSpace(splitRowExt.AMProdOrdID);

			if (INPlanTypeHelper.IsMfgPlanType(planRow?.PlanType) && !splitRow.AMProdCreate.GetValueOrDefault())
			{
				planRow.PlanType = null;
			}
			
			var planRowReturn = base_DefaultValues(planRow, splitRow);

			SOLine line = (SOLine)PXParentAttribute.SelectParent(Base.Caches<SOLineSplit>(), splitRow, typeof(SOLine));
			SOLineExt lineExt = PXCache<SOLine>.GetExtension<SOLineExt>(line);
			if (splitRow.IsAllocated == false && lineExt.AMProdCreate == true && planRow.PlanType != INPlanConstants.PlanM8)
			{
				planRow.PlanType = INPlanConstants.PlanM8;
			}
			if (planRowReturn == null || splitRowExt == null)
			{
				return planRowReturn;
			}

			if (INPlanTypeHelper.IsMfgPlanType(planRowReturn.PlanType) || isProductionLinked)
			{
				//It is possible during production creation the order gets marked as linked row however...
				//  this doesn't give the plan type enough time to set as M8 due to IsLineLinked(SOLineSplit) reporting back a linked row
				planRowReturn.PlanType = SoToProductionPlanType;

				planRowReturn.FixedSource = INReplenishmentSource.Manufactured;
				planRowReturn.PlanQty = splitRow.BaseQty.GetValueOrDefault() - splitRow.BaseReceivedQty.GetValueOrDefault() - splitRow.BaseShippedQty.GetValueOrDefault();

				if (planRowReturn.PlanQty.GetValueOrDefault() <= 0)
				{
					return null;
				}
				if (planRowReturn.IsTemporary != true && isProductionLinked && planRowReturn.SupplyPlanID == null)
				{
					AMProdItemSplit itemSplit = SelectFrom<AMProdItemSplit>
					.Where<AMProdItemSplit.orderType.IsEqual<@P.AsString.Fixed.ASCII>
						.And<AMProdItemSplit.prodOrdID.IsEqual<@AMP.AsUnicodeString>>>
					.View.Select(Base, splitRowExt.AMOrderType, splitRowExt.AMProdOrdID)
					.ToFirstTable<AMProdItemSplit>().OrderByDescending(d => d.PlanID).FirstOrDefault();
					if (itemSplit?.PlanID != null)
					{
						planRowReturn.SupplyPlanID = itemSplit.PlanID;
					}
				}
			}

			return planRowReturn;
		}
	}
}
