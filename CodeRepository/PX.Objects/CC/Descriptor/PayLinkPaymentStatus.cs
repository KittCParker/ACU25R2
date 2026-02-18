using PX.Data;
using System;

namespace PX.Objects.CC
{
	public static class PayLinkPaymentStatus
	{
		public const string None = "N";
		public const string Unpaid = "U";
		public const string Paid = "P";
		public const string Incomplete = "I";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(ValueLabelPairs())
			{

			}

			public static Tuple<string, string>[] ValueLabelPairs()
			{
				var arr = new Tuple<string, string>[]
				{
					new Tuple<string, string>(None, Messages.PayLinkPaymentStatusNone),
					new Tuple<string, string>(Unpaid, Messages.PayLinkPaymentStatusUnpaid),
					new Tuple<string, string>(Paid, Messages.PayLinkPaymentStatusPaid),
					new Tuple<string, string>(Incomplete, Messages.PayLinkPaymentStatusIncomplete)
				};
				return arr;
			}

		}
	}
}
