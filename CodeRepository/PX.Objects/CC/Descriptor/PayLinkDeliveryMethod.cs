using PX.Data;
using System;

namespace PX.Objects.CC
{
	public static class PayLinkDeliveryMethod
	{
		public const string None = "N";
		public const string Email = "E";
	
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
				new Tuple<string,string>(None, "None"),
				new Tuple<string,string>(Email, "Email"),
			};
			return arr;
		}
	}
}

