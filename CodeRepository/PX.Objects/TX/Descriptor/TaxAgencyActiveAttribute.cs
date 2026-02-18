using System;
using PX.Data;
using PX.Objects.AP;

namespace PX.Objects.TX.Descriptor
{
	/// <summary>
	/// Displays only Active or OneTime tax agency
	/// </summary>
	[PXRestrictor(typeof(Where<Vendor.taxAgency, Equal<True>,
						And<Where<Vendor.vStatus, Equal<VendorStatus.active>,
									Or<Vendor.vStatus, Equal<VendorStatus.oneTime>>>>>), 
						Messages.TaxAgencyStatusIs, 
						typeof(Vendor.vStatus))]
	public class TaxAgencyActiveAttribute : VendorAttribute
	{
		public TaxAgencyActiveAttribute(Type search)
			: base(search)
		{
		}

		public TaxAgencyActiveAttribute()
			: base()
		{
		}

		protected override void Initialize()
		{
			base.Initialize();

			DisplayName = "Tax Agency";
			DescriptionField = typeof(Vendor.acctName);
		}
	}
}
