using AutoMapper;
using PX.Objects.Common.Extensions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.GraphQL
{
public class MetafieldsGQLDataProviderFactory : ISPGraphQLDataProviderFactory<MetaFieldsGQLDataProvider>
	{
		public MetaFieldsGQLDataProvider GetProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper)
		{
			return new MetaFieldsGQLDataProvider(graphQLAPIClient, mapper);
		}
	}

	public class MetaFieldsGQLDataProvider : SPGraphQLDataProvider, IMetafieldsGQLDataProvider
	{
		private const int DefaultPageSize = 20;

		public MetaFieldsGQLDataProvider(IGraphQLAPIClient graphQLAPIClient, IMapper mapper) : base(graphQLAPIClient, mapper)
		{
		}

		public async Task<IEnumerable<MetafieldDefintionGQL>> GetAllForEntityTypeAsync(string entityType, CancellationToken cancellationToken = default)
		{
			var variables = new Dictionary<Type, object>
			{
				{ typeof(QueryArgument.First<MetafieldDefintionGQL>), DefaultPageSize},
				{ typeof(QueryArgument.After<MetafieldDefintionGQL>), null},
				{ typeof(QueryArgument.OwnerType<MetafieldDefintionGQL>), entityType},
			};
			var querybuilder = new GraphQLQueryBuilder();
			GraphQLQueryInfo queryInfo = querybuilder.GetQueryResult(typeof(MetafieldDefintionGQL), GraphQLQueryType.Connection, variables, true);

			return await GetAllAsync<MetafieldDefintionGQL, MetafieldsDefinitionResponseData, MetafieldsDefinitionResponse>(queryInfo, cancellationToken);
		}

		/// <inheritdoc />
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="metafieldsToSet"/> is null.</exception>
		public async Task<IEnumerable<MetafieldGQL>> SetMetafieldsAsync(IEnumerable<MetafieldGQL> metafieldsToSet, CancellationToken cancellationToken = default)
		{
			if (metafieldsToSet is null)
				throw new ArgumentNullException(nameof(metafieldsToSet));

			if (metafieldsToSet.IsEmpty())
				return [];

			IEnumerable<MetafieldsSetInput> metafieldsInput = this.Mapper.Map<IEnumerable<MetafieldsSetInput>>(metafieldsToSet);

			var variables = new Dictionary<Type, object> { { typeof(MetafieldsSetPayload.Arguments.Metafields), metafieldsInput } };

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(MetafieldsSetPayload), GraphQLQueryType.Mutation, variables, true, true);

			var response = await MutationAsync<MetafieldMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response.MetafieldsSetPayload?.UserErrors);

			return response.MetafieldsSetPayload?.Metafields;
		}

		/// <inheritdoc />
		public async Task<IEnumerable<MetafieldIdentifierGQL>> DeleteMetafieldsAsync(IEnumerable<MetafieldGQL> metafieldsToDelete, CancellationToken cancellationToken = default)
		{
			if (metafieldsToDelete is null)
				throw new ArgumentNullException(nameof(metafieldsToDelete));

			if (metafieldsToDelete.IsEmpty())
				return [];

			IEnumerable<MetafieldIdentifierInput> metafieldsInput = this.Mapper.Map<IEnumerable<MetafieldIdentifierInput>>(metafieldsToDelete);

			var variables = new Dictionary<Type, object> { { typeof(MetafieldsDeletePayload.Arguments.Metafields), metafieldsInput } };

			GraphQLQueryInfo queryInfo = new GraphQLQueryBuilder().GetQueryResult(typeof(MetafieldsDeletePayload), GraphQLQueryType.Mutation, variables, true, true);

			var response = await MutationAsync<MetafieldMutation>(queryInfo, cancellationToken);
			CheckIfHaveErrors(response.MetafieldsDeletePayload?.UserErrors);

			return response.MetafieldsDeletePayload?.DeletedMetafields;
		}
	}
}
