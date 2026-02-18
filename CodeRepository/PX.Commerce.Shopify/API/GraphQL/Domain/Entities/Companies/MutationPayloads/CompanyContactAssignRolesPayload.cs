using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the CompanyContactCreate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyContactAssignRoles")]
	public class CompanyContactAssignRolesPayload : MutationPayload
	{
		/// <summary>
		/// The created or updated contact.
		/// </summary>
		[JsonProperty("roleAssignments")]
		[GraphQLField("roleAssignments", GraphQLConstants.DataType.Object, typeof(CompanyContactRoleAssignmentDataGQL))]
		public List<CompanyContactRoleAssignmentDataGQL> RoleAssignments { get; set; }

		public class Arguments
		{
			[GraphQLArgument("companyContactId", "ID", false)]
			public abstract class CompanyContactId { }

			[GraphQLArgument("rolesToAssign", "[CompanyContactRoleAssign!]", false)]
			public abstract class RolesToAssign { }
		}
	}
}
