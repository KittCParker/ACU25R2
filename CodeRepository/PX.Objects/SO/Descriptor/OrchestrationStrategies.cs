using PX.Data;

namespace PX.Objects.SO
{
	public static class OrchestrationStrategies
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(
				new[]
				{
					Pair(DoNotOrchestrate, Messages.DoNotOrchestrate),
					Pair(DestinationPriority, Messages.DestinationPriority),
					Pair(WarehousePriority, Messages.WarehousePriority),
				})
			{ }
		}

		public class ShortListAttribute : PXStringListAttribute
		{
			public ShortListAttribute() : base(
				new[]
				{
					Pair(DestinationPriority, Messages.DestinationPriority),
					Pair(WarehousePriority, Messages.WarehousePriority),
				})
			{ }
		}

		public const string DoNotOrchestrate = "NA";
		public const string WarehousePriority = "PO";
		public const string DestinationPriority = "DP";

		public class doNotOrchestrate : PX.Data.BQL.BqlString.Constant<doNotOrchestrate>
		{
			public doNotOrchestrate() : base(DoNotOrchestrate) { }
		}

		public class warehousePriority : PX.Data.BQL.BqlString.Constant<warehousePriority>
		{
			public warehousePriority() : base(WarehousePriority) { }
		}

		public class destinationPriority : PX.Data.BQL.BqlString.Constant<destinationPriority>
		{
			public destinationPriority() : base(DestinationPriority) { }
		}
	}
}
