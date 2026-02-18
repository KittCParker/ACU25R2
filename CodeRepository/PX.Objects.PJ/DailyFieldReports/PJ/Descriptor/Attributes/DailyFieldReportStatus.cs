using PX.Data;
using PX.Data.BQL;
using PX.Objects.PJ.DailyFieldReports.Descriptor;

namespace PX.Objects.PJ.DailyFieldReports.PJ.Descriptor.Attributes
{
	public class DailyFieldReportStatus
	{
		public const string Hold = "H";
		public const string PendingApproval = "A";
		public const string Rejected = "R";
		public const string Completed = "F";

		public class ListAttribute : PXStringListAttribute
		{
			private static readonly string[] AllowedValues =
			{
				Hold,
				PendingApproval,
				Rejected,
				Completed
			};

			private static readonly string[] AllowedLabels =
			{
				DailyFieldReportMessages.HoldStatus,
				DailyFieldReportMessages.PendingApprovalStatus,
				DailyFieldReportMessages.RejectedStatus,
				DailyFieldReportMessages.CompletedStatus
			};

			public ListAttribute() : base(AllowedValues, AllowedLabels) {}
		}

		public sealed class hold : BqlString.Constant<hold>
		{
			public hold() : base(Hold) {}
		}

		public sealed class pendingApproval : BqlString.Constant<pendingApproval>
		{
			public pendingApproval() : base(PendingApproval) {}
		}

		public sealed class rejected : BqlString.Constant<rejected>
		{
			public rejected() : base(Rejected) {}
		}

		public sealed class completed : BqlString.Constant<completed>
		{
			public completed() : base(Completed) {}
		}
	}
}
