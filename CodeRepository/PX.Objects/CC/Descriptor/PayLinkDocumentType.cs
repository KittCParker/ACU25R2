using PX.Data;
using PX.Objects.AR;
using System;

namespace PX.Objects.CC
{
	public static class PayLinkDocumentType
	{
		public const string Payment = ARDocType.Payment;
		public const string Prepayment = ARDocType.Prepayment;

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
				new Tuple<string,string>(Payment, AR.Messages.Payment),
				new Tuple<string,string>(Prepayment, AR.Messages.Prepayment)
			};
			return arr;
		}
	}
}
