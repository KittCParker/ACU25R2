#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'metafieldsSet' mutation.
/// </summary>
[GraphQLObject(MutationName = "metafieldsSet")]
public class MetafieldsSetPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the group of changes made by the operation.
	/// </summary>
	/// <value>The group of changes made by the operation.</value>
	[JsonProperty("metafields")]
	[GraphQLField("metafields", GraphQLConstants.DataType.Object, typeof(MetafieldGQL))]
	public IEnumerable<MetafieldGQL>? Metafields { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the metafields input collection.
		/// </summary>
		[GraphQLArgument("metafields", $"[{nameof(MetafieldsSetInput)}!]", allowNull: false)]
		public abstract class Metafields { }
	}
}
