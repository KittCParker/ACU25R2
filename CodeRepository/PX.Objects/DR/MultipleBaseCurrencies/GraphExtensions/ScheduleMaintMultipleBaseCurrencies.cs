using PX.Data;
using System.Collections.Generic;
using PX.Objects.CS;
using PX.Objects.CR;


namespace PX.Objects.DR
{
	public class ScheduleMaintMultipleBaseCurrencies : PXGraphExtension<ScheduleMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		public delegate void PerformReleaseCustomScheduleValidationsDelegate(DRSchedule schedule, IEnumerable<DRScheduleDetail> details);
		/// Overrides <seealso cref="ScheduleMaint.PerformReleaseCustomScheduleValidations(DRSchedule, IEnumerable{DRScheduleDetail})"/>
		[PXOverride]
		public void PerformReleaseCustomScheduleValidations(DRSchedule schedule, IEnumerable<DRScheduleDetail> details,
			PerformReleaseCustomScheduleValidationsDelegate base_PerformReleaseCustomScheduleValidations) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (schedule.BAccountID == null)
			{
				return;
			}

			var baccount = (BAccount)PXSelectorAttribute.Select<DRSchedule.bAccountID>(Base.Schedule.Cache, schedule);
			if (VisibilityRestriction.IsNotEmpty(baccount.COrgBAccountID) || VisibilityRestriction.IsNotEmpty(baccount.VOrgBAccountID))
			{
				if (schedule.BaseCuryID != baccount.BaseCuryID)
				{
					var restrictVisibilityTo = VisibilityRestriction.IsNotEmpty(baccount.COrgBAccountID) ?
						PXAccess.GetBranchByBAccountID(baccount.COrgBAccountID) :
						PXAccess.GetBranchByBAccountID(baccount.VOrgBAccountID);

					throw new PXException(
						Messages.ScheduleCurrencyDifferentFromRestrictVisibilityTo,
						restrictVisibilityTo.BranchCD,
						baccount.AcctCD);
				}
			}

			foreach(var component in details)
			{
				var componentBranch = PXAccess.GetBranch(component.BranchID);
				if (schedule.BaseCuryID != componentBranch.BaseCuryID)
				{
					throw new PXException(
						Messages.ScheduleCurrencyDifferentFromComponentBranchBaseCurrency,
						componentBranch.BranchCD);
				}
			}

		}
	}
}
