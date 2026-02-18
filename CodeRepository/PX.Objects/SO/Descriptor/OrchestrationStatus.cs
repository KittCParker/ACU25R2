using PX.Data;

namespace PX.Objects.SO
{
	public static class OrchestrationStatus
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(
				new[]
				{
					Pair(None, Messages.OrchestrationNone),
					Pair(NewOrchestration, Messages.OrchestrationNew),
					Pair(Processed, Messages.OrchestrationProcessed),
					Pair(Unsuccessful, Messages.OrchestrationUnsuccessful),
				})
			{ }
		}

		public const string None = "NA";
		public const string NewOrchestration = "NW";
		public const string Processed = "PO";
		public const string Unsuccessful = "PN";

		public class none : PX.Data.BQL.BqlString.Constant<none>
		{
			public none() : base(None) { }
		}

		public class newOrchestration : PX.Data.BQL.BqlString.Constant<newOrchestration>
		{
			public newOrchestration() : base(NewOrchestration) { }
		}

		public class processed : PX.Data.BQL.BqlString.Constant<processed>
		{
			public processed() : base(Processed) { }
		}

		public class unsuccessful : PX.Data.BQL.BqlString.Constant<unsuccessful>
		{
			public unsuccessful() : base(Unsuccessful) { }
		}
	}
}
