using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <inheritdoc />
public class CustomerGQLDataProviderFactory : ISPGraphQLDataProviderFactory<CustomerGQLDataProvider>
{
	/// <inheritdoc />
	public CustomerGQLDataProvider GetProvider(IGraphQLAPIClient graphQLAPIService, IMapper mapper)
	{
		return new CustomerGQLDataProvider(graphQLAPIService, mapper);
	}
}

/// <summary>
/// Performs data operations with customers through Shopify's GraphQL API
/// </summary>
public class CustomerGQLDataProvider : SPGraphQLDataProvider, ICustomerGQLDataProvider
{
	private const int DefaultPageSize = 10;
	private const int MaxPageSize = 250;

	/// <summary>
	/// Creates a new instance of the CustomerDataGraphQLProvider that uses the specified GraphQLAPIService.
	/// </summary>
	/// <param name="graphQLAPIClient">The GraphQLAPIService to use to make requests.</param>
	/// <param name="mapper">The AutoMapper instance.</param>
	public CustomerGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
	{
	}

	/// <inheritdoc />
	public async Task<CustomerDataGQL> CreateCustomerAsync(CustomerDataGQL customerData, CancellationToken cancellationToken = default)
	{
		CustomerInput customerInput = Mapper.Map<CustomerInput>(customerData);
		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
												.CreateOptions()
												.WithoutFields<CustomerDataGQL>(customer => customer.CompanyContacts)
												.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
												.WithQueryArguments((typeof(CustomerCreatePayload.Arguments.Input), customerInput));

		var querybuilder = new GraphQLQueryBuilder();
		GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CustomerCreatePayload), GraphQLQueryType.Mutation, queryOptions);

		var response = await MutationAsync<CustomerMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.CustomerCreate?.UserErrors);

		return response?.CustomerCreate?.Customer;
	}

	/// <inheritdoc />
	public async Task<CustomerDataGQL> UpdateCustomerAsync(CustomerDataGQL customerData, CancellationToken cancellationToken = default)
	{
		CustomerInput customerInput = Mapper.Map<CustomerInput>(customerData);
		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
													.CreateOptions()
													.WithoutFields<CustomerDataGQL>(customer => customer.CompanyContacts)
													.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
													.WithQueryArguments((typeof(CustomerUpdatePayload.Arguments.Input), customerInput));

		var querybuilder = new GraphQLQueryBuilder();
		GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CustomerUpdatePayload), GraphQLQueryType.Mutation, queryOptions);

		var response = await MutationAsync<CustomerMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.CustomerUpdate?.UserErrors);

		return response?.CustomerUpdate?.Customer;
	}

	/// <inheritdoc />
	public async Task<CustomerDataGQL> UpdateCustomerDefaultAddressAsync(string customerId, string addressId, CancellationToken cancellationToken = default)
	{
		GraphQLQueryOptions queryOptions = GraphQLQueryOptions
										.CreateOptions()
										.WithoutFields<CustomerDataGQL>(customer => customer.CompanyContacts)
										.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
										.WithQueryArguments((typeof(CustomerUpdateDefaultAddressPayload.Arguments.AddressId),
										addressId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.MailingAddress)),
										(typeof(CustomerUpdateDefaultAddressPayload.Arguments.CustomerId),
										customerId.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Customer))
										);

		var querybuilder = new GraphQLQueryBuilder();
		GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CustomerUpdateDefaultAddressPayload), GraphQLQueryType.Mutation, queryOptions);

		var response = await MutationAsync<CustomerMutation>(queryInfo, cancellationToken);
		CheckIfHaveErrors(response?.CustomerUpdateDefaultAddress?.UserErrors);

		return response?.CustomerUpdateDefaultAddress?.Customer;
	}

	/// <inheritdoc />
	public IAsyncEnumerable<CustomerDataGQL> GetCustomersAsync(IGQLFilter filter, string sortKeyFieldName = OrderSortKeys.UpdatedAt,
		GraphQLQueryOptions graphQLQueryOptions = null, CancellationToken cancellationToken = default)
	{
		GraphQLQueryOptions queryOptions = graphQLQueryOptions ?? GraphQLQueryOptions.CreateOptions();
		queryOptions = queryOptions
						.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
						.WithQueryArguments((typeof(QueryArgument.First<CustomerDataGQL>), DefaultFetchBulkSizeWithSubfields),
											(typeof(QueryArgument.After<CustomerDataGQL>), null),
											(typeof(CustomerDataGQL.Arguments.SortKey), sortKeyFieldName));

		if (filter != null)
			queryOptions.WithQueryArguments((typeof(QueryArgument.Query<CustomerDataGQL>), filter.GetQuery()));

		var queryBuilder = new GraphQLQueryBuilder();
		GraphQLQueryInfo queryInfo = queryBuilder.GetQueryResult(typeof(CustomerDataGQL), GraphQLQueryType.Connection, queryOptions);

		return GetEntitiesDataAsync<CustomerDataGQL, CustomersResponseData, CustomersResponse>(queryInfo, cancellationToken);
	}

	/// <inheritdoc />
	public async Task<CustomerDataGQL> GetCustomerByIDAsync(string id, bool includedMetaFields = false,
		GraphQLQueryOptions graphQLQueryOptions = null, CancellationToken cancellationToken = default)
	{
		GraphQLQueryOptions queryOptions = graphQLQueryOptions ?? GraphQLQueryOptions.CreateOptions();
		queryOptions = queryOptions
						.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections)
						.WithQueryArguments((typeof(QueryArgument.ID<CustomerDataGQL>), id.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Customer)));

		if (includedMetaFields)
		{
			queryOptions.WithQueryArguments((typeof(QueryArgument.First<MetafieldGQL>), DefaultPageSize),
											(typeof(QueryArgument.After<MetafieldGQL>), null));
		}

		var querybuilder = new GraphQLQueryBuilder();
		GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(CustomerDataGQL), GraphQLQueryType.Node, queryOptions);

		return includedMetaFields ? await GetSingleAsync<CustomerDataGQL, MetafieldGQL, CustomerResponse>(queryInfo, nameof(CustomerDataGQL.MetafieldNodes), cancellationToken) :
			await GetSingleAsync<CustomerDataGQL, CustomerResponse>(queryInfo, cancellationToken);
	}
}
