using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The CompanyContactRoleAssign  fields to use when creating or updating a ContactRoleAssign .
	/// </summary>
	public class CompanyContactRoleAssign
	{
		/// <summary>
		/// A unique externally-supplied identifier for the company contact role.
		/// </summary>
		[JsonProperty("companyContactRoleId")]
		public string CompanyContactRoleId { get; set; }

		/// <summary>
		/// The unique externally-supplied identifier of the company location.
		/// </summary>
		[JsonProperty("companyLocationId")]
		public string CompanyLocationId { get; set; }

		[JsonIgnore]
		public string RoleAssignmentId { get; set; }

	}
}
