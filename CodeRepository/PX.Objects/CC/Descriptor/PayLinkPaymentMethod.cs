using PX.Data;
using System;

namespace PX.Objects.CC
{
	public static class PayLinkPaymentMethod
	{
		public const string NotSpecified = "N";
		public const string Eft = "E";
		public const string CreditCard = "C";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(ValueLabelPairs())
			{

			}
		}

		public static Tuple<string, string>[] ValueLabelPairs()
		{
			var arr = new Tuple<string, string>[]
			{
				new Tuple<string,string>(NotSpecified, "EFT & Credit Card"),
				new Tuple<string,string>(CreditCard, "Credit Card"),
				new Tuple<string,string>(Eft, "EFT"),
			};
			return arr;
		}
	}
}
