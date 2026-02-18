#nullable enable
using GraphQL;
using GraphQL.Client.Http;
using GraphQL.Client.Serializer.Newtonsoft;
using Newtonsoft.Json;
using Polly;
using Polly.Retry;
using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// A GraphQL client for performing GraphQL queries to Shopify's GraphQL API.
	/// </summary>
	public class SPGraphQLAPIClient : GraphQLHttpClient, IGraphQLAPIClient
	{
		private readonly int _maxAttemptRecallAPI = WebConfig.GetInt(ShopifyConstants.CommerceShopifyMaxAttempts, 5); //How many times should we retry....???
		private readonly int _delayApiCallTime = WebConfig.GetInt(ShopifyConstants.CommerceShopifyDelayTimeIfFailed, 500); //500ms
		private readonly string _apiIdentifyId;
		private readonly Serilog.ILogger _logger;

		/// <summary>
		/// Retry pipeline for request invocation
		/// </summary>
		protected readonly ResiliencePipeline<GraphQLCallContext> pipeline;


		/// <summary>
		/// Initializes a new instance of the client for the specified endpoint that uses the
		/// provided HttpClient and optional JsonSerialize settings.
		/// </summary>
		/// <param name="endpoint">The end point of the GraphQL API.</param>
		/// <param name="token">The API IdentifyID.</param>
		/// <param name="logger">The Logger to be used.</param>
		/// <param name="serializerSettings">Optional Json serializer settings.</param>
		public SPGraphQLAPIClient(string endpoint, string token, Serilog.ILogger logger, JsonSerializerSettings serializerSettings = null) :
			base(endpoint, new NewtonsoftJsonSerializer(serializerSettings ?? NewtonsoftJsonSerializer.DefaultJsonSerializerSettings))
		{
			if (string.IsNullOrEmpty(endpoint))
				throw new PXException(GraphQLMessages.GraphQLClientEmptyEndpoint);
			Uri endpointUri = null;
			try
			{
				endpointUri = new Uri(endpoint);
			}
			catch (UriFormatException e)
			{
				throw new UriFormatException(GraphQLMessages.GraphQLClientInvalidEndpointFormat, e);
			}

			HttpClient.DefaultRequestHeaders.Add(ShopifyGraphQLConstants.TokenHeaderName, token);
			_apiIdentifyId = token;

			pipeline = new ResiliencePipelineBuilder<GraphQLCallContext>()
				.AddRetry(new RetryStrategyOptions<GraphQLCallContext>
				{
					MaxRetryAttempts = _maxAttemptRecallAPI + 1,
					DelayGenerator = args => GetDelay(args.Outcome, args.AttemptNumber),
					OnRetry = HandleError,
					ShouldHandle = args => ShouldHandle(args.Outcome.Exception)
				})
				.Build();
			_logger = logger;
		}

		/// <summary>
		/// Prepares a GraphQLRequest object from the passed query and variables.
		/// </summary>
		/// <param name="query">The query to use in the request.</param>
		/// <param name="variables">Any variables to use in the request.</param>
		/// <returns>A GraphQLRequest object.</returns>
		protected virtual GraphQLRequest PrepareRequest(string query, Dictionary<string, object> variables) =>
			new GraphQLRequest(query, variables);

		/// <summary>
		/// Prepares and sends the query to the GraphQL API and returns the results or an exception.
		/// </summary>
		/// <typeparam name="TQueryRoot">The <see cref="BCAPIEntity"/> type to be fetched.</typeparam>
		/// <param name="query">The query to send.</param>
		/// <param name="queryCost">The cost point of the query</param>
		/// <param name="variables">Variables to include in the request</param>
		/// <param name="cancellationToken">Cancellation token for the task.</param>
		/// <returns>A  containing the response as an instance of <typeparamref name="TQueryRoot"/>.</returns>
		/// <exception cref="GraphQLAggregateException">Thrown if there are any errors in the query.
		/// An aggregate exception that contains a list of <see cref="GraphQLException"/>s describing
		/// errors from the GraphQL API.</exception>
		public async Task<TQueryRoot> ExecuteAsync<TQueryRoot>(string query, int queryCost, Dictionary<string, object> variables = null, CancellationToken cancellationToken = default)
		{
			(TQueryRoot queryRoot, _) = await ExecuteAsyncWithHeaders<TQueryRoot>(query, queryCost, variables, cancellationToken);
			return queryRoot;
		}

		/// <summary>
		/// Prepares and sends the query to the GraphQL API with headers and returns the results or an exception.
		/// </summary>
		/// <typeparam name="TQueryRoot">The <see cref="BCAPIEntity"/> type to be fetched.</typeparam>
		/// <param name="query">The query to send.</param>
		/// <param name="queryCost">The cost point of the query</param>
		/// <param name="variables">Variables to include in the request</param>
		/// <param name="cancellationToken">Cancellation token for the task.</param>
		/// <returns>A response as an instance of <typeparamref name="TQueryRoot"/> and response headers.</returns>
		/// <exception cref="GraphQLAggregateException">Thrown if there are any errors in the query.
		/// An aggregate exception that contains a list of <see cref="GraphQLException"/>s describing
		/// errors from the GraphQL API.</exception>
		public async Task<(TQueryRoot externData, HttpResponseHeaders httpResponseHeaders)> ExecuteAsyncWithHeaders<TQueryRoot>(string query, int queryCost, Dictionary<string, object> variables = null,
			CancellationToken cancellationToken = default)
		{
			var request = PrepareRequest(query, variables);
			var requestRateController = RequestRateControllers.GetController(_apiIdentifyId);

			if (requestRateController == null) throw new PXException(ShopifyMessages.TooManyApiCalls);

			var context = new GraphQLCallContext(request, requestRateController, queryCost);

			_logger
				.ForContext(LogMessages.GraphQLQuery, context.Request.Query)
				.ForContext(LogMessages.GraphQLVariale, context.Request.Variables)
				.LogCommerceInfo(BCLogScopeFactory.ForAPIClient(GetType()),
					LogMessages.GraphQLExecutingRequest,
					GetType().Name, typeof(TQueryRoot).Name);

			GraphQLCallContext result = await pipeline.ExecuteAsync(PerformRequest<TQueryRoot>, context, cancellationToken);

			var response = result.GetResponse<TQueryRoot>();

			_logger
				.ForContext(LogMessages.GraphQLQuery, context.Request.Query)
				.ForContext(LogMessages.GraphQLVariale, context.Request.Variables)
				.ForContext(LogMessages.Content, response, true)
				.LogCommerceInfo(BCLogScopeFactory.ForAPIClient(GetType()),
					LogMessages.GraphQLExecutedRequest,
					GetType().Name, typeof(TQueryRoot).Name);

			return (externData: HandleResponse(response), httpResponseHeaders: response is GraphQLHttpResponse<TQueryRoot> ? response.AsGraphQLHttpResponse()?.ResponseHeaders : null);
		}

		/// <summary>
		/// Takes a GraphQLResponse object and returns the data.
		/// </summary>
		/// <param name="response">The GraphQL response to handle.</param>
		/// <returns>The data inside the response.</returns>
		protected virtual TQueryRoot HandleResponse<TQueryRoot>(GraphQLResponse<TQueryRoot> response)
		{
			return response.Data;
		}

		private async ValueTask<GraphQLCallContext> PerformRequest<TQueryRoot>(GraphQLCallContext context,
			CancellationToken cancellationToken)
		{
			(GraphQLRequest request, RequestRateController requestRateController, int queryCost) = context;

			await requestRateController.GrantAccessAsync(queryCost);

			var response = await SendQueryProxyAsync<TQueryRoot>(request, cancellationToken);
			var cost = GetCostExtension(response);
			await requestRateController.UpdateControllerAsync(cost);

			if (response.Errors?.Any() == true)
			{
				throw new GraphQLAggregateException(response.Errors
					.Select(e => new GraphQLException(e)).ToArray());
			}

			return context.WithResponse(response);
		}

		private ValueTask<bool> ShouldHandle(Exception exception)
		{
			if (exception is not GraphQLAggregateException graphQLAggregateException)
				return new ValueTask<bool>(false);

			if (graphQLAggregateException.IsTooManyRequestsToTheProduct
				|| graphQLAggregateException.IsThrottled || graphQLAggregateException.IsInternalError)
				return new ValueTask<bool>(true);

			return new ValueTask<bool>(false);
		}

		private ValueTask HandleError(OnRetryArguments<GraphQLCallContext> args)
		{
			string message = string.Empty;

			if (args.Outcome.Exception is GraphQLHttpRequestException ex)
				message = ex.Message;

			if (args.Outcome.Exception is GraphQLAggregateException graphQLAggregateException)
				message = $"{graphQLAggregateException.Message}";

			_logger.LogCommerceError(BCLogScopeFactory.ForAPIClient(GetType()), LogMessages.LogErrorDuringACallToGraphQLClient, message);

			if (args.AttemptNumber >= _maxAttemptRecallAPI)
				throw new PXException(ShopifyMessages.TooManyApiCalls);

			return default;
		}

		protected virtual Task<GraphQLResponse<T>> SendQueryProxyAsync<T>(GraphQLRequest request,
			CancellationToken cancellationToken) =>
			SendQueryAsync<T>(request, cancellationToken);

		/// <summary>
		/// Try to get <see cref="ShopifyGraphQLConstants.Cost"/> from <paramref name="response"/>.
		/// </summary>
		/// <typeparam name="TQueryRoot">The data type from the response.</typeparam>
		/// <param name="response">The graphQL response to be evaluated.</param>
		/// <returns>The <see cref="CostExtension"/> or null.</returns>
		protected virtual CostExtension GetCostExtension<TQueryRoot>(GraphQLResponse<TQueryRoot> response)
		{
			return (response?.Extensions?.TryGetValue(ShopifyGraphQLConstants.Cost, out object costExtension) ?? false && costExtension is not null)
				? JsonConvert.DeserializeObject<CostExtension>(JsonConvert.SerializeObject(costExtension))
				: null;
		}

		/// <summary>
		/// Get delay amount for current retry.
		/// </summary>
		/// <param name="outcome">The operation outcome.</param>
		/// <param name="attemptNumber">Current number of attempt, 0-based.</param>
		protected virtual ValueTask<TimeSpan?> GetDelay(Outcome<GraphQLCallContext> outcome, int attemptNumber)
		{
			GraphQLAggregateException graphQLAggregateException = (GraphQLAggregateException)outcome.Exception!;

			if (graphQLAggregateException.IsThrottled)
				return new ValueTask<TimeSpan?>(TimeSpan.FromMilliseconds(_delayApiCallTime));

			if (graphQLAggregateException.IsTooManyRequestsToTheProduct)
				return new ValueTask<TimeSpan?>(TimeSpan.FromMilliseconds(_delayApiCallTime) + TimeSpan.FromSeconds(++attemptNumber));

			return new ValueTask<TimeSpan?>(TimeSpan.FromMilliseconds(_delayApiCallTime));
		}
	}
}
