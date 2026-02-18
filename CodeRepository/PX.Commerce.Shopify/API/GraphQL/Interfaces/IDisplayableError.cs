#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents an error in the input of a mutation.
	/// </summary>
	public interface IDisplayableError
	{
		/// <summary>
		/// The path to the input field that caused the error.
		/// </summary>
		[JsonProperty("field")]
		[GraphQLField("field", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string[] Field { get; set; }

		/// <summary>
		/// The error message.
		/// </summary>
		[JsonProperty("message")]
		[GraphQLField("message", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Message { get; set; }
	}
}
