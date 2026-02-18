using PX.Data;
using System;

namespace PX.Objects.CC
{
	public static class PayLinkStatus
	{
		public const string None = "N";
		public const string Open = "O";
		public const string Closed = "C";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(ValueLabelPairs())
			{

			}

			public static Tuple<string, string>[] ValueLabelPairs()
			{
				var arr = new Tuple<string, string>[]
				{
					new Tuple<string, string>(None, Messages.PayLinkStatusNone),
					new Tuple<string, string>(Open, Messages.PayLinkStatusOpen),
					new Tuple<string, string>(Closed, Messages.PayLinkStatusClosed),
				};
				return arr;
			}
		}

		public class none : PX.Data.BQL.BqlString.Constant<none>
		{
			public none() : base(None) { }
		}

		public class open : PX.Data.BQL.BqlString.Constant<open>
		{
			public open() : base(Open) { }
		}

		public class closed : PX.Data.BQL.BqlString.Constant<closed>
		{
			public closed() : base(Closed) { }
		}
	}
}
