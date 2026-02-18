using GraphQL;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents one or more GraphQL errors that occurred during execution of a GraphQL request.
	/// </summary>
	public class GraphQLAggregateException : PXException
	{
		/// <summary>
		/// The GraphQLExceptions describe the list of errors.
		/// </summary>
		public GraphQLException[] Exceptions { get; }

		/// <summary>
		/// Constructs a <see cref="GraphQLAggregateException"/> from an array of <see cref="GraphQLException"/>s.
		/// </summary>
		/// <param name="exceptions">The array of inner <see cref="GraphQLException"/>.</param>
		public GraphQLAggregateException(GraphQLException[] exceptions)
			: base(GraphQLMessages.AggregateExceptionMessage, GetErrorMessages(exceptions))
		{
			Exceptions = exceptions;
		}

		public static string GetErrorMessages(GraphQLException[] exceptions)
		{
			StringBuilder errorMessages = new StringBuilder();
			foreach (var exception in exceptions)
			{
				if (!string.IsNullOrEmpty(exception.Message))
				{
					errorMessages.Append(exception.Message);
				}
				else if (!string.IsNullOrEmpty(exception.InnerException?.Message))
				{
					errorMessages.Append(exception.InnerException?.Message);
				}
				else
					continue;
				errorMessages.Append(";");
			}
			return errorMessages.ToString();
		}

		protected GraphQLAggregateException(SerializationInfo info, StreamingContext context) : base(info, context)
		{
			ReflectionSerializer.RestoreObjectProps(this, info);
		}

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			ReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}

		/// <summary>
		/// Gets the extension value for the specified <paramref name="extensionKey"/> from the errors list.
		/// </summary>
		/// <param name="extensionKey">The key for the value to be obtained.</param>
		/// <returns>The collection of extension values that are stored along the errors for the specified <paramref name="extensionKey"/>.</returns>
		public IEnumerable<string> GetExtensionValues(string extensionKey)
		{
			if (string.IsNullOrWhiteSpace(extensionKey) || !this.Exceptions.CheckedAny())
				yield break;

			foreach (GraphQLException graphQLException in this.Exceptions)
			{
				if (graphQLException.GraphQLError?.Extensions?.TryGetValue(extensionKey, out object extensionValue) != true)
					continue;

				string extensionValueString = extensionValue?.ToString();

				if (string.IsNullOrWhiteSpace(extensionValueString))
					continue;

				yield return extensionValueString;
			}

			yield break;
		}

		/// <summary>
		/// Gets the value that defines if the current instance contains a <see cref="GraphQLError"/> with code extension that refers to the <see cref="ShopifyGraphQLConstants.ExceptionExtensionTooManyRequestsForProduct"/> extension code.
		/// </summary>
		/// <value>True, if the current instance was thrown due to the <see cref="ShopifyGraphQLConstants.ExceptionExtensionTooManyRequestsForProduct"/>.</value>
		public bool IsTooManyRequestsToTheProduct => this.GetExtensionValues(ShopifyGraphQLConstants.ExceptionExtensionCodeKey)
			.Any(extensionValue => string.Equals(extensionValue, ShopifyGraphQLConstants.ExceptionExtensionTooManyRequestsForProduct, StringComparison.OrdinalIgnoreCase));

		/// <summary>
		/// Gets the value that defines if the current instance contains a <see cref="GraphQLError"/> with code extension that refers to the <see cref="ShopifyGraphQLConstants.ExceptionExtensionThrottled"/> extension code.
		/// </summary>
		/// <value>True, if the current instance was thrown due to throttling.</value>
		public bool IsThrottled => this.GetExtensionValues(ShopifyGraphQLConstants.ExceptionExtensionCodeKey)
			.Any(extensionValue => string.Equals(extensionValue, ShopifyGraphQLConstants.ExceptionExtensionThrottled, StringComparison.OrdinalIgnoreCase));

		/// <summary>
		/// Gets the value that defines if the current instance contains a <see cref="GraphQLError"/> with code extension that refers to the <see cref="ShopifyGraphQLConstants.ExceptionExtensionInternalServerError"/> extension code.
		/// </summary>
		/// <value>True, if the current instance was thrown due to Internal error.</value>
		public bool IsInternalError => this.GetExtensionValues(ShopifyGraphQLConstants.ExceptionExtensionCodeKey)
			.Any(extensionValue => string.Equals(extensionValue, ShopifyGraphQLConstants.ExceptionExtensionInternalServerError, StringComparison.OrdinalIgnoreCase));
	}
}
