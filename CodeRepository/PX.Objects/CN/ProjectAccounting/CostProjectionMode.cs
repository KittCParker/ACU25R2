using PX.Data;
using Messages = PX.Objects.PM.Messages;

namespace PX.Objects.CN.ProjectAccounting
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public static class ProjectionMode
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { Auto, Manual, ManualQuantity, ManualCost },
				new string[] { Messages.ProjectionModeAuto, Messages.ProjectionModeManual, Messages.ProjectionModeManualQuantity, Messages.ProjectionModeManualCost })
			{
			}
		}

		public class ShortListAttribute : PXStringListAttribute
		{
			public ShortListAttribute()
				: base(
				new string[] { Auto, Manual },
				new string[] { Messages.ProjectionModeAuto, Messages.ProjectionModeManual })
			{
			}
		}

		public const string Auto = "A";
		public const string Manual = "M";
		public const string ManualQuantity = "Q";
		public const string ManualCost = "C";
	}
}
