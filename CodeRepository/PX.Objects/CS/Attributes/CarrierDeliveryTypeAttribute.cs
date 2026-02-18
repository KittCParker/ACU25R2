using PX.Data.BQL;
using PX.Data;

namespace PX.Objects.CS
{
	public static class CarrierDeliveryTypeAttribute
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { NA, Parcel, LTL },
				new string[] { Messages.NADeliveryType, Messages.ParcelDeliveryType, Messages.LTLFTLDeliveryType })
			{; }
		}
		public const string NA = "N";
		public const string Parcel = "P";
		public const string LTL = "L";

		public sealed class na : BqlString.Constant<na>
		{
			public na() : base(NA) { }
		}

		public sealed class parcel : BqlString.Constant<parcel>
		{
			public parcel() : base(Parcel) { }
		}

		public sealed class ltl : BqlString.Constant<ltl>
		{
			public ltl() : base(LTL) { }
		}
	}
}
