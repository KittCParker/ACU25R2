using PX.Commerce.Objects;

namespace PX.Commerce.BigCommerce.API.REST
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PaymentMethod : IPaymentMethod
	{
		public string Name { get; set; }

		public string Currency { get; set; }

		public bool CreatePaymentfromOrder { get; set; }

		public PaymentMethod(string name, string Currency, bool CreatePaymentfromOrder = false)
		{
			this.Name = name;
			this.Currency = Currency;
			this.CreatePaymentfromOrder = CreatePaymentfromOrder;
		}
	}
}
