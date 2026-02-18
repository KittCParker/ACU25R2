#nullable enable

using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Threading;
using System;
using PX.Commerce.Core;
using AutoMapper;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Performs data operations with shop through Shopify's GraphQL API.
/// </summary>
public class ShopGQLDataProvider : SPGraphQLDataProvider, IShopGQLDataProvider
{
	/// <inheritdoc/>
	public ShopGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
	{
	}

	/// <inheritdoc/>
	public virtual async Task<ShopGQL?> GetShop(GraphQLQueryBuilderConfig graphQLQueryConfig, CancellationToken cancellationToken = default)
	{
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(ShopGQL), GraphQLQueryType.Node, [], graphQLQueryConfig);

		(ShopGQL shopData, HttpResponseHeaders responseHeaders) = await GetSingleAsyncWithHeaders<ShopGQL, ShopGQLResponse>(queryInfo, cancellationToken);

		if (!responseHeaders.Date.HasValue)
			throw new InvalidOperationException(string.Format(BCMessages.ExpectedMissingValue, nameof(shopData.ResponseTime)));

		shopData.ResponseTime = responseHeaders.Date!.Value.LocalDateTime;
		
		return shopData;
	}

	/// <inheritdoc/>
	public virtual async Task<List<PaymentTermsTemplateGQL>> GetPaymentTermsTemplateList(GraphQLQueryOptions? options = null, CancellationToken cancellationToken = default)
	{
		options ??= GraphQLQueryOptions.CreateOptions();
		GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(PaymentTermsTemplateGQL), GraphQLQueryType.Node, options);

		return await GetListAsync<PaymentTermsTemplateGQL, PaymentTermsTemplateGQLResponse>(queryInfo, cancellationToken);
	}
}
