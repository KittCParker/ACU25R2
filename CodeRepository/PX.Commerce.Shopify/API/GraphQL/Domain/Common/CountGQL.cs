using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The precision of the value returned by a count field.
	/// </summary>
	public class CountGQL : BCAPIEntity
	{
		/// <summary>
		/// Count of elements.
		/// </summary>
		[JsonProperty("count")]
		[GraphQLField("count", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
		public int? Count { get; set; }

		/// <summary>
		/// Precision of count, how exact is the value.<br/>
		/// Usually a <see cref="CountPrecision"/>.
		/// </summary>
		[JsonProperty("precision")]
		[GraphQLField("precision", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Precision { get; set; }
	}
}
