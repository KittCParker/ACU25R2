using PX.Common;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Contains constants describing messages used by the GraphQL client.
	/// </summary>
	[PXLocalizable]
	public class GraphQLMessages
	{
		public const string AggregateExceptionMessage = "At least one GraphQL error has occurred. {0}";
		public const string ExceptionMessage = "Error: {0}";
		public const string QueryWithoutAgruments = "The query for fetching multiple records must include either the first, or the last argument.";
		public const string QueryAgrumentWithoutValue = "At least one of the query arguments is missing a required value.";
		public const string MutationWithoutAgruments = "No arguments have been found in the mutation {0}.";
		public const string NoQueryFields = "No GraphQL query fields have been found in the query object {0}.";
		public const string NotValidGraphQLField = "GraphQLFieldAttribute must be defined for the {0} field.";
		public const string NotValidGraphQLArgument = "GraphQLArgumentAttribute must be defined for the {0} type.";
		public const string NotDirectField = "{0} contains an invalid expression. Only a direct property or field is permitted.";

		//GraphQL Client error messages
		public const string GraphQLClientEmptyEndpoint = "The endpoint used to initialize the GraphQLAPIClient cannot be null or empty.";
		public const string GraphQLClientInvalidEndpointFormat = "The endpoint format for the GraphQLAPIClient is invalid.";
		public const string GraphQLCostExceed = "The total cost of your queries cannot exceed 1,000 points.";
		public const string GraphQLResponseWithoutHeaders = "The request header cannot be fetched.";
	}
}
