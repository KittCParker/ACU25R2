using System.ComponentModel;

namespace PX.Commerce.BigCommerce.API.REST
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class FilterCustomerFormFieldData : Filter
	{
		[Description("customer_id")]
		public string CustomerId { get; set; }
	}
}
