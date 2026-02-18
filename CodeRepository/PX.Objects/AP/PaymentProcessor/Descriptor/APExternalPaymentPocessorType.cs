#nullable enable
using System.Linq;

using PX.Data;

namespace PX.Objects.AP.PaymentProcessor
{
	public class APExternalPaymentPocessorType
	{
		public const string BillCom = "BC";
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute() : base(GetTypes)
			{

			}

			public static (string, string)[] GetTypes => new[] {
				(BillCom, Messages.BillCom)
			};
		}

		public class billCom : PX.Data.BQL.BqlString.Constant<billCom>
		{
			public billCom() : base(BillCom) {; }
		}

		public static string GetLabel(string type)
		{
			var match = ListAttribute.GetTypes.FirstOrDefault(p => p.Item1 == type);
			return match != default ? match.Item2 : type;
		}
	}
}
