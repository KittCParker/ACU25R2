#nullable enable
using GraphQL;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Container for all items required for request
/// </summary>
/// <param name="request">Request to send</param>
/// <param name="requestRateController">Service to handle rate limiting and delay amount generation</param>
/// <param name="queryCost">Cost calculated for query enclosed in request</param>
public class GraphQLCallContext(
	GraphQLRequest request,
	RequestRateController requestRateController,
	int queryCost)
{
	private object? _response;

	public GraphQLRequest Request { get; } = request;
	public RequestRateController RequestRateController { get; } = requestRateController;
	public int QueryCost { get; } = queryCost;

	public GraphQLCallContext WithResponse<T>(GraphQLResponse<T> response)
	{
		_response = response;
		return this;
	}

	public GraphQLResponse<T>? GetResponse<T>() => _response as GraphQLResponse<T>;

	public void Deconstruct(out GraphQLRequest request, out RequestRateController requestRateController,
		out int queryCost)
	{
		request = Request;
		requestRateController = RequestRateController;
		queryCost = QueryCost;
	}
}
