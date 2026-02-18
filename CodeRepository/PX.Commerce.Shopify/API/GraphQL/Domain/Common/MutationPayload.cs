using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents the result of a mutation returned from Shopify's GraphQL API.
	/// </summary>
	public abstract class MutationPayload
	{
		/// <summary>
		/// The list of errors that occurred from executing the mutation.
		/// In some new mutation API, Shopify doesn't use userErrors anymore, but they should have a specified mutation error name field,
		/// you can keep to use the same field name "UserErrors" but need to overwrite the name in the attributes and match the specified mutation error name.
		/// </summary>
		[JsonProperty("userErrors")]
		[GraphQLField("userErrors", GraphQLConstants.DataType.Object, typeof(MutationUserError))]
		public virtual IEnumerable<MutationUserError> UserErrors { get; set; }
	}
}
