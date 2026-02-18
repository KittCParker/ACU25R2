using PX.Data;

namespace PX.Objects.CA
{
	public class CABankFeedStatus
	{
		public const string Active = "A";
		public const string Suspended = "S";
		public const string Disconnected = "D";
		public const string SetupRequired = "R";
		public const string MigrationRequired = "M";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetStatuses)
			{

			}

			public static (string, string)[] GetStatuses => new[] {
				(Active, Messages.Active), (Suspended, Messages.Suspended),
				(Disconnected, Messages.Disconnected), (SetupRequired, Messages.SetupRequired),
				(MigrationRequired, Messages.MigrationRequired)
			};
		}

		public class active : PX.Data.BQL.BqlString.Constant<active>
		{
			public active() : base(Active) {; }
		}

		public class setupRequired : PX.Data.BQL.BqlString.Constant<setupRequired>
		{
			public setupRequired() : base(SetupRequired) {; }
		}

		public class suspended : PX.Data.BQL.BqlString.Constant<suspended>
		{
			public suspended() : base(Suspended) {; }
		}

		public class disconnected : PX.Data.BQL.BqlString.Constant<disconnected>
		{
			public disconnected() : base(Disconnected) {; }
		}
	}
}
