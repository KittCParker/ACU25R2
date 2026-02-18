using PX.Objects.SO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.Portals.SP
{
	public class SPOrdersHelpers
	{
		public static string MakeShortContactStringFrom(SOContact contact)
		{
			if (contact == null) return null;
			var name = contact.Attention ?? "";
			if (name?.Length > 0)
			{
				name += ", ";
			}
			name += contact.FullName;
			return name;
		}

		public static string MakeContactStringFrom(SOContact contact)
		{
			if (contact == null) return null;
			return $"{SPOrdersHelpers.MakeShortContactStringFrom(contact)}, {contact.Phone1}, {contact.Email}";
		}

		public static string MakeAddressStringFrom(SOAddress address)
		{
			if (address == null) return null;
			var addressLines = address.AddressLine1 ?? "";
			if (address.AddressLine1?.Length > 0)
			{
				addressLines += " ";
			}
			addressLines += address.AddressLine2 ?? "";
			if (address.AddressLine2?.Length > 0)
			{
				addressLines += " ";
			}
			addressLines += address.AddressLine3 ?? "";

			var cityInState = address.City;
			if (address.State?.Length > 0)
			{
				cityInState += $" {address.State}";
			}
			return $"{addressLines.Trim()}, {cityInState}, {address.PostalCode}, {address.CountryID}";
		}
	}
}
