using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Assigns roles on a company contact.
	/// </summary>
	public class CompanyContactAssignRoles
	{
		/// <summary>
		/// The contact whose roles are being assigned.
		/// </summary>
		public string CompanyContactId { get; set; }

		/// <summary>
		/// The new roles to assign.
		/// </summary>
		[JsonProperty("rolesToAssign")]
		public List<CompanyContactRoleAssign> RolesToAssigns { get; set; }

	}
}
