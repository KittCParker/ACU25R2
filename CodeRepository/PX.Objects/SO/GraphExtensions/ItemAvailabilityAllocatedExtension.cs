using System;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

using SiteStatusByCostCenter = PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated.SiteStatusByCostCenter;

namespace PX.Objects.SO.GraphExtensions
{
	public abstract class ItemAvailabilityAllocatedExtension<TGraph, TItemAvailExt, TLine, TSplit> : PXGraphExtension<TItemAvailExt, TGraph>
		where TGraph : PXGraph
		where TItemAvailExt : ItemAvailabilityExtension<TGraph, TLine, TSplit>
		where TLine : class, IBqlTable, ILSPrimary, new()
		where TSplit : class, IBqlTable, ILSDetail, new()
	{
		protected TItemAvailExt ItemAvailBase => Base1;

		protected abstract Type LineQtyAvail { get; }
		protected abstract Type LineQtyHardAvail { get; }

		public virtual bool IsAllocationEntryEnabled
		{
			get
			{
				SOOrderType ordertype = PXSetup<SOOrderType>.Select(Base);
				return ordertype == null || ordertype.RequireShipping == true || ordertype.Behavior == SOBehavior.BL;
			}
		}


		/// Overrides <seealso cref="ItemAvailabilityExtension{TGraph, TLine, TSplit}.GetStatus(TLine)"/>
		[PXOverride]
		public virtual string GetStatus(TLine line,
			Func<TLine, string> base_GetStatus)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (IsAllocationEntryEnabled)
				return GetStatusWithAllocated(line);
			else
				return base_GetStatus(line);
		}

		protected abstract string GetStatusWithAllocated(TLine line);


		protected TLine LineToExcludeAllocated { get; private set; }

		/// Overrides <seealso cref="ItemAvailabilityExtension{TGraph, TLine, TSplit}.FetchWithLineUOM(TLine, bool, int?)"/>
		[PXOverride]
		public virtual IStatus FetchWithBaseUOM(ILSMaster row, bool excludeCurrent, int? costCenterID,
			Func<ILSMaster, bool, int?, IStatus> base_FetchWithBaseUOM)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			try
			{
				if (row is TLine line)
					LineToExcludeAllocated = line;

				return base_FetchWithBaseUOM(row, excludeCurrent, costCenterID);
			}
			finally
			{
				LineToExcludeAllocated = null;
			}
		}

		/// Overrides <seealso cref="ItemAvailabilityExtension{TGraph, TLine, TSplit}.ExcludeCurrent(ILSDetail, IStatus, AvailabilitySigns)"/>
		[PXOverride]
		public virtual void ExcludeCurrent(ILSDetail currentSplit, IStatus allocated, AvailabilitySigns signs,
			Action<ILSDetail, IStatus, AvailabilitySigns> base_ExcludeCurrent)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (LineToExcludeAllocated != null)
				ExcludeAllocated(LineToExcludeAllocated, allocated);
			else
				base_ExcludeCurrent(currentSplit, allocated, signs);
		}

		protected virtual IStatus ExcludeAllocated(TLine line, IStatus availability)
		{
			if (availability == null)
				return null;

			var lineCache = Base.Caches<TLine>();

			decimal? lineQtyAvail = (decimal?) lineCache.GetValue(line, LineQtyAvail.Name);
			decimal? lineQtyHardAvail = (decimal?) lineCache.GetValue(line, LineQtyHardAvail.Name);

			if (lineQtyAvail == null || lineQtyHardAvail == null)
			{
				var splitCache = Base.Caches<TSplit>();

				lineQtyAvail = 0m;
				lineQtyHardAvail = 0m;

				foreach (TSplit split in GetSplits(line))
				{
					TSplit actualSplit = EnsurePlanType(split);

					PXParentAttribute.SetParent(splitCache, actualSplit, typeof(TLine), line);

					var signs = ItemAvailBase.GetAvailabilitySigns<SiteStatusByCostCenter>(split);
					if (signs.SignQtyAvail != Sign.Zero)
						lineQtyAvail -= signs.SignQtyAvail * (actualSplit.BaseQty ?? 0m);

					if (signs.SignQtyHardAvail != Sign.Zero)
						lineQtyHardAvail -= signs.SignQtyHardAvail * (actualSplit.BaseQty ?? 0m);
				}

				lineCache.SetValue(line, LineQtyAvail.Name, lineQtyAvail);
				lineCache.SetValue(line, LineQtyHardAvail.Name, lineQtyHardAvail);
			}

			return CalculateAllocatedQuantity(availability, lineQtyAvail, lineQtyHardAvail);
		}

		protected virtual IStatus CalculateAllocatedQuantity(IStatus availability, decimal? lineQtyAvail, decimal? lineQtyHardAvail)
		{
			availability.QtyAvail += lineQtyAvail;
			availability.QtyHardAvail += lineQtyHardAvail;
			availability.QtyNotAvail = -lineQtyAvail;

			return availability;
		}

		protected abstract TSplit EnsurePlanType(TSplit split);
		protected virtual INItemPlan GetItemPlan(long? planID) => SelectFrom<INItemPlan>.Where<INItemPlan.planID.IsEqual<@P.AsLong>>.View.Select(Base, planID);

		protected abstract TSplit[] GetSplits(TLine line);


		/// Overrides <seealso cref="ItemAvailabilityExtension{TGraph, TLine, TSplit}.Optimize"/>
		[PXOverride]
		public virtual void Optimize(
			Action base_Optimize)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			base_Optimize();

			if (DocumentNoteID != null)
				foreach (INItemPlan plan in
					SelectFrom<INItemPlan>.
					Where<INItemPlan.refNoteID.IsEqual<@P.AsGuid>>.
					View.Select(Base, DocumentNoteID))
				{
					SelectFrom<INItemPlan>.
					Where<INItemPlan.planID.IsEqual<@P.AsLong>>.
					View.StoreResult(Base, plan);
				}
		}

		protected abstract Guid? DocumentNoteID { get; }
	}
}
