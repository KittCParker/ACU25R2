using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the CompanyContactCreate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyContactRevokeRoles")]
	public class CompanyContactRevokeRolesPayload : MutationPayload
	{
		/// <summary>
		/// The created or updated contact.
		/// </summary>
		[JsonProperty("revokedRoleAssignmentIds")]
		[GraphQLField("revokedRoleAssignmentIds", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public List<string> RevokedRoleAssignmentIds { get; set; }

		public class Arguments
		{
			[GraphQLArgument("companyContactId", "ID", false)]
			public abstract class CompanyContactId { }

			[GraphQLArgument("revokeAll", "Boolean", false)]
			public abstract class RevokeAll { }

			[GraphQLArgument("roleAssignmentIds", "[ID!]", true)]
			public abstract class RoleAssignmentIds { }
		}
	}
}
