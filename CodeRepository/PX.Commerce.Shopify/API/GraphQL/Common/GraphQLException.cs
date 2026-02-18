using GraphQL;
using PX.Data;
using System.Runtime.Serialization;
using PX.Common;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Represents errors that occur during execution of a GraphQL request.
	/// </summary>
	public class GraphQLException : PXException
	{
		/// <summary>
		/// The <see cref="GraphQLError"/> that describes this exception.
		/// </summary>
		public GraphQLError GraphQLError { get; }

		/// <summary>
		/// Constructs a <see cref="GraphQLException"/> from a <see cref="GraphQLError"/>.
		/// </summary>
		/// <param name="error">The <see cref="GraphQLError"/> that caused this exception.</param>
		public GraphQLException(GraphQLError error) : base(GraphQLMessages.ExceptionMessage, error.Message)
		{
			GraphQLError = error;
		}

		protected GraphQLException(SerializationInfo info, StreamingContext context) : base(info, context)
		{
			ReflectionSerializer.RestoreObjectProps(this, info);
		}

		public override void GetObjectData(SerializationInfo info, StreamingContext context)
		{
			ReflectionSerializer.GetObjectData(this, info);
			base.GetObjectData(info, context);
		}
	}
}
