using PX.Data;

namespace PX.Objects.AM.Attributes
{
    public class ClockTranStatus 
    {
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(
				new string[] { NewStatus, ClockedIn, ClockedOut },
				new string[]
				{
					Messages.NewStatus,
					Messages.ClockedIn,
					Messages.ClockedOut,
				})
			{
			}
		}

		public class newStatus : PX.Data.BQL.BqlString.Constant<newStatus>
		{
			public newStatus() : base(NewStatus) { }
		}

		public class clockedIn : PX.Data.BQL.BqlString.Constant<clockedIn>
		{
			public clockedIn() : base(ClockedIn) { }
		}

		public class clockedOut : PX.Data.BQL.BqlString.Constant<clockedOut>
		{
			public clockedOut() : base(ClockedOut) { }
		}

		public const string NewStatus = "N";
		public const string ClockedIn = "I";
		public const string ClockedOut = "O";
	}
}
