using System.Collections.Generic;
using Newtonsoft.Json;
using System;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents a publication query class.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[GraphQLObject(NodeName = "publication", ConnectionName = "publications")]
	public class PublicationGQL : BCAPIEntity, INode
	{
		/// <summary>
		/// A globally-unique identifier.
		/// </summary>
		[JsonProperty("id")]
		[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string Id { get; set; }

		/// <summary>
		/// Whether new products are automatically published to this publication.
		/// </summary>
		[JsonProperty("autoPublish")]
		[GraphQLField("autoPublish", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
		public bool? AutoPublish { get; set; }

		/// <summary>
		/// The catalog associated with the publication.
		/// </summary>
		[JsonProperty("catalog")]
		[GraphQLField("catalog", GraphQLConstants.DataType.Object, typeof(CompanyLocationCatalogGQL))]
		public CompanyLocationCatalogGQL Catalog { get; set; }

		/// <summary>
		/// Whether the publication supports future publishing.
		/// </summary>
		[JsonProperty("supportsFuturePublishing", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("supportsFuturePublishing", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
		public bool? SupportsFuturePublishing { get; set; }

		/// <summary>
		/// Gets or sets a resource publication date.
		/// </summary>
		[JsonIgnore]
		public DateTime PublicationDate { get; set; } = DateTime.UtcNow;

		/// <summary>
		/// Gets or sets the products connection.
		/// </summary>
		[JsonProperty("products", NullValueHandling = NullValueHandling.Ignore)]
		[GraphQLField("products", GraphQLConstants.DataType.Connection, typeof(ProductDataGQL))]
		public Connection<ProductDataGQL> ProductsConnection { get; set; }

		/// <summary>
		/// Gets or sets the collection of products associated with the publication.
		/// </summary>
		/// <value>The collection of products associated with the publication.</value>
		/// <remarks>The proxy property of the <see cref="PublicationGQL.ProductsConnection"/>.</remarks>
		public IEnumerable<ProductDataGQL> ProductsList
		{
			get
			{
				this.ProductsConnection ??= new Connection<ProductDataGQL>();

				if (this.ProductsConnection.Nodes is not null)
					return this.ProductsConnection.Nodes;

				return this.ProductsConnection.Nodes = [];
			}
		}
	}
}
