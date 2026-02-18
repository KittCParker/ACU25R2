using PX.Data;
using System;

namespace PX.Objects.CC
{
	public static class PayLinkProcessingAction
	{
		public const string Create = "C";
		public const string Sync = "S";

		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(ValueLabelPairs())
			{

			}

			public static Tuple<string, string>[] ValueLabelPairs()
			{
				var arr = new Tuple<string, string>[]
				{
					new Tuple<string, string>(Create, Messages.CreateLink),
					new Tuple<string, string>(Sync, Messages.SyncLink),
				};
				return arr;
			}
		}
	}
}
