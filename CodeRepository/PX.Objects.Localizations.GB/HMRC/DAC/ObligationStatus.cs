using PX.Data;

namespace PX.Objects.Localizations.GB.HMRC.DAC
{
	/// <summary>
	/// Allowed obligation statuses
	/// </summary>
	public class ObligationStatus
	{
		/// <summary>
		/// List attribute of the obligation status.
		/// </summary>
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { Fulfilled, Open },
				new string[] { Messages.Fulfilled, Messages.Open })
			{; }
		}

		public const string Fulfilled = "F";
		public const string Open = "O";

		/// <summary>
		/// Fulfilled obligation status
		/// </summary>
		public class fulfilled : PX.Data.BQL.BqlString.Constant<fulfilled>
		{
			public fulfilled() : base(Fulfilled) {; }
		}

		/// <summary>
		/// Open obligation status
		/// </summary>
		public class open : PX.Data.BQL.BqlString.Constant<open>
		{
			public open() : base(Open) {; }
		}
	}
}
