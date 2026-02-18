using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// An error that happens during the execution of a mutation.
	/// </summary>
	public class MutationUserError: IDisplayableError
	{
		/// <summary>
		/// The error code
		/// </summary>
		[JsonProperty("code")]
		//Shopify doesn't design the unique UserError object, in some objects it includes the Code field but some doesn't.
		//To avoid unexpected compile error, we don't add this field to the GraphQL query
		//[GraphQLField("code", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
		public string Code { get; set; }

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
