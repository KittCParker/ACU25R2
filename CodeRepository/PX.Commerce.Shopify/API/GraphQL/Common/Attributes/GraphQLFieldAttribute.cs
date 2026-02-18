using System;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The Attribute that using for the field in GraphQL data object
	/// </summary>
	[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
	public class GraphQLFieldAttribute : System.Attribute
	{
		/// <summary>
		/// The field name in the external data object
		/// </summary>
		public virtual string FieldName { get; protected set; }

		/// <summary>
		/// The data type in the external data object
		/// The value should be one of the following value: Scalar, Object, Enum, Union, Connection
		/// </summary>
		public virtual string FieldDataType { get; protected set; }

		/// <summary>
		/// The basic data type if the FieldDataType is Scalar
		/// </summary>
		public virtual string FieldScalarType { get; protected set; }

		/// <summary>
		/// The specified data object name in the external platform if the FieldDataType is Union or interface
		/// </summary>
		public virtual string AbstractObjectType { get; set; }

		/// <summary>
		/// The type of the attached field
		/// </summary>
		public virtual Type AttachedFieldType { get; set; }

		/// <summary>
		/// The name of the attached field
		/// </summary>
		public virtual string AttachedFieldName { get; set; }

		/// <summary>
		/// If the field is required the argument mandatory, the query builder will check whether has argument in the variables if this property is true.
		/// </summary>
		public virtual bool ArgumentRequired { get; set; } = false;

		/// <summary>
		/// Specify the AttachedFieldType in the connection is an abstract object type or not. 
		/// </summary>
		public virtual bool IsConnectionWithAbstractType { get; set; } = false;

		private GraphQLFieldAttribute(string fieldName, string fieldDataType, Type fieldType, string fieldScalarType, string abstractObjectType = null, bool argumentRequired = false)
		{
			FieldName = fieldName?.Trim();
			FieldDataType = fieldDataType?.Trim();
			FieldScalarType = fieldScalarType?.Trim();
			AttachedFieldType = fieldType;
			AbstractObjectType = abstractObjectType?.Trim();
			ArgumentRequired = argumentRequired;
		}

		public GraphQLFieldAttribute(string fieldName, string fieldDataType, string fieldScalarType, string abstractObjectType = null)
		 : this(fieldName, fieldDataType, null, fieldScalarType, abstractObjectType, false) { }

		public GraphQLFieldAttribute(string fieldName, string fieldDataType, Type fieldType, string abstractObjectType = null, bool argumentRequired = false)
		 : this(fieldName, fieldDataType, fieldType, null, abstractObjectType, argumentRequired) { }

		public GraphQLFieldAttribute(string fieldName, string fieldDataType, Type fieldType, bool argumentRequired)
		 : this(fieldName, fieldDataType, fieldType, null, null, argumentRequired) { }
	}
}
