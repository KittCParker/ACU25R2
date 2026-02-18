using Newtonsoft.Json;
using PX.Commerce.Core;
using System;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The role for a company contact.
	/// </summary>
	[GraphQLObject(NodeName = "companyContactRole")]
	public class CompanyContactRoleDataGQL : BCAPIEntity, INode
	{
		/// <summary>
		/// A globally-unique identifier.
		/// </summary>
		[JsonProperty("id")]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string Id { get; set; }

		/// <summary>
		/// The name of a role. For example, admin or buyer.
		/// </summary>
		[JsonProperty("name")]
		[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Name { get; set; }

		/// <summary>
		/// A note for the role.
		/// </summary>
		[JsonProperty("note")]
		[GraphQLField("note", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Note { get; set; }

		[JsonIgnore]
		public Guid? LocalID { get; set; }
	}
}
