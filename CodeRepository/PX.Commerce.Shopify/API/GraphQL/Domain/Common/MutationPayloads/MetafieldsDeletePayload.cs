#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'metafieldsDelete' mutation.
/// </summary>
[GraphQLObject(MutationName = "metafieldsDelete")]
public class MetafieldsDeletePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the group of changes made by the operation.
	/// </summary>
	/// <value>The group of changes made by the operation.</value>
	[JsonProperty("deletedMetafields")]
	[GraphQLField("deletedMetafields", GraphQLConstants.DataType.Object, typeof(MetafieldIdentifierGQL))]
	public IEnumerable<MetafieldIdentifierGQL>? DeletedMetafields { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the metafields input collection.
		/// </summary>
		[GraphQLArgument("metafields", $"[{nameof(MetafieldIdentifierInput)}!]", allowNull: false)]
		public abstract class Metafields { }
	}
}
