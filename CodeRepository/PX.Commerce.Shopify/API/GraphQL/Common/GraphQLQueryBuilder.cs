using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Create the query and related cost points info
/// </summary>
public class GraphQLQueryBuilder
{
	/// <summary>
	/// Setup the depth of the path for Union type object
	/// </summary>
	public int UnionPathDepth { get => defaultUnionPathDepth; set => defaultUnionPathDepth = value > 0 ? value : 0; }
	/// <summary>
	/// Setup the depth of the path for Object type object
	/// </summary>
	public int ObjectPathDepth { get => defaultObjectPathDepth; set => defaultObjectPathDepth = value > 0 ? value : 0; }
	/// <summary>
	/// Setup the depth of the path for Connection type object
	/// </summary>
	public int ConnectionPathDepth { get => defaultConnectionPathDepth; set => defaultConnectionPathDepth = value > 0 ? value : 0; }
	/// <summary>
	/// Setup whether allow recursive search if the sub object is the same type with the top query object
	/// </summary>
	public bool AllowRecursiveObject { get => allowRecursiveObject; set => allowRecursiveObject = value; }

	private List<QueryNode> queryNodesList = [];
	private List<GraphQLArgument> totalQueryArguments = [];
	private Dictionary<Type, object> queryArguments = [];
	private Dictionary<string, List<string>> includedFields = [];
	private Dictionary<string, List<string>> excludedFields = [];
	private Type typeOfQueryObject = null;
	private int queryOrder = 0;
	private int defaultUnionPathDepth = 2;
	private int defaultObjectPathDepth = 2;
	private int defaultConnectionPathDepth = 2;
	private bool allowRecursiveObject = false;

	/// <inheritdoc cref="GraphQLQueryBuilder(int, int, int)"/>
	public GraphQLQueryBuilder() { }

	/// <summary>
	/// Instantiates a new <see cref="GraphQLQueryBuilder"/>.
	/// </summary>
	/// <param name="unionPathDepth">The depth allowed for <see cref="GraphQLConstants.DataType.Union"/> relations.</param>
	/// <param name="objectPathDepth">The depth allowed for <see cref="GraphQLConstants.DataType.Object"/> relations.</param>
	/// <param name="connectionPathDepth">The depth allowed for <see cref="GraphQLConstants.DataType.Connection"/> relations.</param>
	public GraphQLQueryBuilder(int unionPathDepth, int objectPathDepth, int connectionPathDepth)
	{
		defaultUnionPathDepth = unionPathDepth;
		defaultObjectPathDepth = objectPathDepth;
		defaultConnectionPathDepth = connectionPathDepth;
	}

	/// <inheritdoc cref="GetQueryResult(Type, GraphQLQueryType, Dictionary{Type, object},	bool, bool, string[])"/>
	public virtual GraphQLQueryInfo GetQueryResult(
		Type typeOfQueryObject,
		GraphQLQueryType queryType,
		Dictionary<Type, object> variables,
		GraphQLQueryBuilderConfig graphQLQueryConfig,
		params string[] includedFieldsOnly)
	=> GetQueryResult(typeOfQueryObject, queryType, variables, graphQLQueryConfig.HasFlag(GraphQLQueryBuilderConfig.WithSubFields), graphQLQueryConfig.HasFlag(GraphQLQueryBuilderConfig.IncludedSubConnections), includedFieldsOnly);

	/// <summary>
	/// The method will generate the GraphQL query and cost point calculation expression
	/// </summary>
	/// <param name="typeOfQueryObject">The top object that the query generates from </param>
	/// <param name="queryType">The query type, should be the value from <see cref="GraphQLQueryType"/> </param>
	/// <param name="variables">The variables that apply to the arguments</param>
	/// <param name="includedSubFields">Whether includes the sub fields in the query</param>
	/// <param name="includedSubConnections">Whether includes the sub connections in the query</param>
	/// <param name="includedFieldsOnly">The generated query is based on the specified fields only </param>
	/// <param name="queryOptions">The queryOptions provides the option to set up the variable of arguments, included fields, excluded fields and GraphQLQueryBuilderConfig </param>
	/// <returns>A <see cref="GraphQLQueryInfo"/> object representing the generated query and cost calculation expression.</returns>
	public virtual GraphQLQueryInfo GetQueryResult(Type typeOfQueryObject, GraphQLQueryType queryType, Dictionary<Type, object> variables,
		bool includedSubFields = false, bool includedSubConnections = false, params string[] includedFieldsOnly)
	{
		this.typeOfQueryObject = typeOfQueryObject;

		if (variables is not null)
			queryArguments = new(variables);

		GenerateSpecifiedNamesDictionary(includedFieldsOnly);
		ParseTopQueryObject(queryType, includedSubFields, includedSubConnections);

		return new GraphQLQueryInfo(string.Concat(queryNodesList.OrderBy(x => x.QueryOrder).Select(x => x.QueryStr)), totalQueryArguments, GetCostPointExpression(queryType));
	}

	/// <inheritdoc cref="GetQueryResult(Type, GraphQLQueryType, Dictionary{Type, object}, bool, bool, string[])"/>
	public virtual GraphQLQueryInfo GetQueryResult(Type typeOfQueryObject, GraphQLQueryType queryType, GraphQLQueryOptions queryOptions = null)
	{
		this.typeOfQueryObject = typeOfQueryObject;

		if (queryOptions?.Variables is not null)
			queryArguments = new(queryOptions.Variables);

		GenerateSpecifiedNamesDictionary(queryOptions);
		ParseTopQueryObject(queryType, queryOptions?.QueryBuilderConfig.HasFlag(GraphQLQueryBuilderConfig.WithSubFields) == true, queryOptions?.QueryBuilderConfig.HasFlag(GraphQLQueryBuilderConfig.IncludedSubConnections) == true);

		string finalQueryStr = string.Concat(queryNodesList.OrderBy(x => x.QueryOrder).Select(x => x.QueryStr));
		return new GraphQLQueryInfo(finalQueryStr, totalQueryArguments, GetCostPointExpression(queryType));
	}

	/// <summary>
	/// The method will generate the GraphQL query for fetching the single object that inherited from Node interface
	/// </summary>
	/// <param name="id">The integer ID for the single object</param>
	/// <param name="queryOptions">The queryOptions provides the option to set up the variable of arguments, included fields, excluded fields and GraphQLQueryBuilderConfig </param>
	/// <returns>Returns the created <see cref="GraphQLQueryInfo"/>.</returns>
	public virtual GraphQLQueryInfo GetSingleNodeQueryResult<TQueryObject>(string id, GraphQLQueryOptions queryOptions = null)
		where TQueryObject : class, INode, new()
	{
		typeOfQueryObject = typeof(TQueryObject);
		Type typeOfId = typeof(QueryArgument.ID<TQueryObject>);

		string typeName = typeOfQueryObject.GetCustomAttribute<GraphQLObjectAttribute>()?.TypeNameInNodeInterface;
		if (string.IsNullOrEmpty(typeName))
		{
			throw new ArgumentNullException(nameof(GraphQLObjectAttribute.TypeNameInNodeInterface));
		}

		string guidName = id.ConvertIdToGid(typeName);
		if (queryOptions?.Variables is not null)
			queryArguments = new(queryOptions.Variables);

		if (!queryArguments.TryGetValue(typeOfId, out var argValue) || argValue is null)
		{
			if (string.IsNullOrEmpty(guidName))
				throw new ArgumentNullException(nameof(id));

			queryArguments.Add(typeOfId, guidName);
		}

		GenerateSpecifiedNamesDictionary(queryOptions);
		ParseSingleNodeObject(typeName, queryOptions?.QueryBuilderConfig.HasFlag(GraphQLQueryBuilderConfig.WithSubFields) == true, queryOptions?.QueryBuilderConfig.HasFlag(GraphQLQueryBuilderConfig.IncludedSubConnections) == true);

		string queryStr = string.Concat(queryNodesList.OrderBy(x => x.QueryOrder).Select(x => x.QueryStr));
		return new GraphQLQueryInfo(queryStr, totalQueryArguments, GetCostPointExpression(GraphQLQueryType.Node));
	}

	/// <summary>
	/// Parses the top-level query object for a GraphQL request, handling various query types
	/// (Node, Connection, Mutation). It sets up the query header and prepares the query string
	/// based on the specified query type and attributes defined on the object type.
	/// </summary>
	/// <param name="queryType">The type of GraphQL query being processed (Node, Connection, or Mutation).</param>
	/// <param name="includedSubFields">Indicates if subfields should be included in the parsing.</param>
	/// <param name="includedSubConnections">Indicates if sub-connections should be included in the parsing.</param>
	protected virtual void ParseTopQueryObject(GraphQLQueryType queryType, bool includedSubFields = false, bool includedSubConnections = false)
	{
		var graphObjectAttr = typeOfQueryObject.GetCustomAttribute<GraphQLObjectAttribute>();
		if (graphObjectAttr == null || (queryType == GraphQLQueryType.Node && string.IsNullOrEmpty(graphObjectAttr.NodeName))
			|| (queryType == GraphQLQueryType.Connection && string.IsNullOrEmpty(graphObjectAttr.ConnectionName))
			|| (queryType == GraphQLQueryType.Mutation && string.IsNullOrEmpty(graphObjectAttr.MutationName)))
		{
			return;
		}

		var queryName = queryType == GraphQLQueryType.Node ? graphObjectAttr.NodeName : (queryType == GraphQLQueryType.Connection ? graphObjectAttr.ConnectionName : graphObjectAttr.MutationName);
		int queryPath = 0, parentQueryOrder = 0;
		queryNodesList.Clear();

		string queryHeaderStr = QueryString.SetQueryHeader(queryName, queryType == GraphQLQueryType.Mutation);
		QueryNode queryHeader = CreateQueryNode(typeOfQueryObject.Name, queryPath++, typeOfQueryObject, parentQueryOrder, QueryNodeKind.Header, queryHeaderStr);

		var arguments = GetArgumentVariables(typeOfQueryObject, queryType == GraphQLQueryType.Mutation ? false : (bool?)null);
		var queryStr = QueryString.SetNodeHeader(arguments, queryName, false, queryType == GraphQLQueryType.Connection);
		string costPointExp;
		if (queryType == GraphQLQueryType.Connection)
		{
			var arg = GetArgumentForCostPoint(arguments);
			costPointExp = QueryString.SetCostHeader(CostPoint.Connection, true, arg.VariableName);
		}
		else if (queryType == GraphQLQueryType.Mutation)
		{
			includedSubFields = true;
			if (arguments?.Count <= 0) throw new PXException(GraphQLMessages.MutationWithoutAgruments, queryName);
			costPointExp = null;
		}
		else
			costPointExp = QueryString.SetCostHeader(CostPoint.Object);

		QueryNode queryObjVariable = CreateQueryNode(typeOfQueryObject.Name, queryPath++, typeOfQueryObject, parentQueryOrder, QueryNodeKind.Header, queryStr, costPointExp, arguments);

		ParseTopQueryNode(queryType, queryHeader, queryObjVariable, queryPath, parentQueryOrder, includedSubFields, includedSubConnections);
	}

	/// <summary>
	/// Parses a single GraphQL node object and constructs the query structure accordingly.
	/// </summary>
	/// <param name="queryObjectName">The name of the GraphQL query object to be processed.</param>
	/// <param name="includedSubFields">Indicates whether subfields should be included in the query.</param>
	/// <param name="includedSubConnections">Indicates whether sub-connections should be included in the query.</param>
	/// <exception cref="PXException">Thrown when no query fields are found for the specified object.</exception>
	protected virtual void ParseSingleNodeObject(string queryObjectName, bool includedSubFields = false, bool includedSubConnections = false)
	{
		var nodeObjectAttr = typeof(Node).GetCustomAttribute<GraphQLObjectAttribute>();

		if (nodeObjectAttr == null || string.IsNullOrEmpty(queryObjectName))
		{
			return;
		}

		string queryName = nodeObjectAttr.NodeName;
		int queryPath = 0, parentQueryOrder = 0;
		queryNodesList.Clear();

		QueryNode queryHeader = CreateQueryNode(nameof(Node), queryPath++, typeof(Node), parentQueryOrder, QueryNodeKind.Header, QueryString.SetQueryHeader(queryObjectName));

		var arguments = GetArgumentVariables(typeOfQueryObject);
		var queryStr = QueryString.SetNodeHeader(arguments, queryName);
		var costPointExp = QueryString.SetCostHeader(CostPoint.Object);

		QueryNode queryObjVariable = CreateQueryNode(nameof(Node), queryPath++, typeof(Node), parentQueryOrder, QueryNodeKind.Header, queryStr, costPointExp, arguments);
		QueryNode subHeader = CreateQueryNode(typeOfQueryObject.Name, queryPath, null, parentQueryOrder, QueryNodeKind.Header, QueryString.SetAbstractNodeHeader(queryObjectName));
		ParseTopQueryNode(GraphQLQueryType.Node, queryHeader, queryObjVariable, queryPath, parentQueryOrder, includedSubFields, includedSubConnections);
		AddQueryNodeEnding(subHeader, queryPath, QueryString.NodeEnd, null);
	}

	/// <summary>
	/// Parses the top-level query node and ensures it is valid for execution.
	/// </summary>
	/// <param name="queryType">The type of GraphQL query (Node, Connection or Mutation).</param>
	/// <param name="queryHeader">The main query node that represents the entry point of the query.</param>
	/// <param name="subQueryHeader">The sub-query node representing nested fields within the query.</param>
	/// <param name="queryPath">The depth level of the current query node.</param>
	/// <param name="parentQueryOrder">The order in which the field appears within its parent node.</param>
	/// <param name="includedSubFields">Indicates whether subfields should be included in the query.</param>
	/// <param name="includedSubConnections">Indicates whether sub-connections should be included in the query.</param>
	/// <exception cref="PXException">Thrown if no valid fields are found in the query object.</exception>
	private void ParseTopQueryNode(GraphQLQueryType queryType, QueryNode queryHeader, QueryNode subQueryHeader, int queryPath, int parentQueryOrder, bool? includedSubFields, bool? includedSubConnections)
	{
		bool subItemFound = ParseSubQueryObject(queryPath, parentQueryOrder, includedSubFields, includedSubConnections);

		//only there are sub fields were found in the object, we should add the object to the query result.
		//graphQL doesn't allow empty object in the query
		if (!subItemFound)
			throw new PXException(GraphQLMessages.NoQueryFields, typeOfQueryObject.Name);

		if (queryType == GraphQLQueryType.Mutation)
			AddUserErrorNodeForMutation(queryPath, parentQueryOrder);

		string endStr = QueryString.SetQueryEnd(queryType == GraphQLQueryType.Connection);
		string costEndStr = QueryString.SetCostEnd(queryType == GraphQLQueryType.Connection);
		AddQueryNodeEnding(subQueryHeader, queryPath, endStr, costEndStr);
		AddQueryHeader(queryHeader);
	}

	/// <summary>
	/// Parses subfields of the main query object and processes their GraphQL attributes.
	/// </summary>
	/// <param name="queryPath">The depth level of the current query node.</param>
	/// <param name="parentQueryOrder">The order in which the field appears within its parent node.</param>
	/// <param name="includedSubFields">Indicates whether subfields should be included in the query.</param>
	/// <param name="includedSubConnections">Indicates whether sub-connections should be included in the query.</param>
	/// <returns>True if any subfields were successfully parsed, otherwise false.</returns>
	private bool ParseSubQueryObject(int queryPath, int parentQueryOrder, bool? includedSubFields = null, bool? includedSubConnections = null)
	{
		bool subItemFound = false;
		var fieldsInfo = typeOfQueryObject.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
		foreach (var oneFieldInfo in fieldsInfo)
		{
			if (IsSpecifiedFieldName(oneFieldInfo.Name) == false)
				continue;

			var attr = oneFieldInfo.GetCustomAttributes<GraphQLFieldAttribute>().FirstOrDefault();
			var ignoreAttr = oneFieldInfo.GetCustomAttribute<JsonIgnoreAttribute>();

			if (attr == null || ignoreAttr != null) continue;

			attr.AttachedFieldName = oneFieldInfo.Name;
			attr.AttachedFieldType ??= oneFieldInfo.PropertyType;

			subItemFound = ParseField(attr, queryPath, null, parentQueryOrder, includedSubFields, includedSubConnections) || subItemFound;
		}

		return subItemFound;
	}

	/// <summary>
	/// Parses a GraphQL field and determines how it should be processed based on its type (scalar, object, union, interface, connection).
	/// </summary>
	/// <param name="attr">The GraphQL field attribute containing metadata about the field.</param>
	/// <param name="queryPath">The depth level of the current query node.</param>
	/// <param name="allowPathDepth">The remaining depth allowed for recursive parsing.</param>
	/// <param name="parentQueryOrder">The order in which the field appears within its parent node.</param>
	/// <param name="includedSubFields">Indicates whether subfields should be included in the query.</param>
	/// <param name="includedSubConnections">Indicates whether sub-connections should be included in the query.</param>
	/// <returns>True if the field or any of its subfields were successfully parsed, otherwise false.</returns>
	private bool ParseField(GraphQLFieldAttribute attr, int queryPath, int? allowPathDepth, int parentQueryOrder, bool? includedSubFields = null, bool? includedSubConnections = null)
	{
		bool subItemFound = false;
		//To avoid recursive query for the same object.
		if (!allowRecursiveObject && attr.AttachedFieldType == typeOfQueryObject) return subItemFound;

		bool isDepthAllowed = (!allowPathDepth.HasValue || allowPathDepth.Value > 1);
		bool hasIncludedSubfields = (includedSubFields == null || includedSubFields.Value);
		List<GraphQLArgument> objectArguments = new();
		string objectQueryStr = string.Empty;

		if (attr.ArgumentRequired)
		{
			objectArguments = GetArgumentVariables(attr.AttachedFieldType, false);
			if (!objectArguments.Any())
				return subItemFound;
		}

		if (attr.FieldDataType.IsIn(GraphQLConstants.DataType.Scalar, GraphQLConstants.DataType.Enum))
		{
			objectQueryStr = QueryString.SetNodeHeader(objectArguments, attr.FieldName, true);
			queryNodesList.Add(CreateQueryNode(attr.AttachedFieldName, queryPath, attr.AttachedFieldType, parentQueryOrder, QueryNodeKind.Node, objectQueryStr));
			subItemFound = true;
		}
		else if (attr.FieldDataType.IsIn(GraphQLConstants.DataType.Union, GraphQLConstants.DataType.Interface) && attr.AttachedFieldType != null
			&& hasIncludedSubfields && isDepthAllowed)
		{
			objectQueryStr = QueryString.SetNodeHeader(objectArguments, attr.FieldName);
			var costPointExp = QueryString.SetCostHeader(CostPoint.Union);
			QueryNode subHeader = CreateQueryNode(attr.AttachedFieldName, queryPath, attr.AttachedFieldType, parentQueryOrder, QueryNodeKind.Header, objectQueryStr, costPointExp);
			subItemFound = ParseAbstractObject(subHeader, queryPath, allowPathDepth == null ? defaultUnionPathDepth : (allowPathDepth.Value - 1)) || subItemFound;
		}
		else if (attr.FieldDataType == GraphQLConstants.DataType.Object && attr.AttachedFieldType != null
			&& hasIncludedSubfields && isDepthAllowed)
		{
			objectQueryStr = QueryString.SetNodeHeader(objectArguments, attr.FieldName);
			var costPointExp = QueryString.SetCostHeader(CalculateCostPoints(attr.AttachedFieldType, CostPoint.Object));
			QueryNode subHeader = CreateQueryNode(attr.AttachedFieldName, queryPath, attr.AttachedFieldType, parentQueryOrder, QueryNodeKind.Header, objectQueryStr, costPointExp, objectArguments);
			subItemFound = ParseObject(subHeader, queryPath, allowPathDepth == null ? defaultObjectPathDepth : (allowPathDepth.Value - 1)) || subItemFound;
		}
		else if (attr.FieldDataType == GraphQLConstants.DataType.Connection && attr.AttachedFieldType != null
			&& (includedSubConnections == null || includedSubConnections.Value) && isDepthAllowed)
		{
			objectArguments = GetArgumentVariables(attr.AttachedFieldType);
			if (objectArguments.Count > 0)
			{
				objectQueryStr = QueryString.SetNodeHeader(objectArguments, attr.FieldName, false, true);
				var arg = GetArgumentForCostPoint(objectArguments);
				var conCostPointExp = QueryString.SetCostHeader(CostPoint.Connection, true, arg.VariableName);//$"({CostPoint.Connection} + [{arg.VariableName}] * ({CostPoint.Object} ";

				QueryNode subHeader = CreateQueryNode(attr.AttachedFieldName, queryPath, attr.AttachedFieldType, parentQueryOrder, QueryNodeKind.Header, objectQueryStr, conCostPointExp, objectArguments);
				subItemFound = attr.IsConnectionWithAbstractType != true
					? ParseObject(subHeader, queryPath, allowPathDepth == null ? defaultConnectionPathDepth : (allowPathDepth.Value - 1), true) || subItemFound
					: ParseAbstractObject(subHeader, queryPath, allowPathDepth == null ? defaultUnionPathDepth : (allowPathDepth.Value - 1), true) || subItemFound; ;
			}
		}

		return subItemFound;
	}

	/// <summary>
	/// Parses an abstract GraphQL object by processing its fields and determining if subfields exist.
	/// </summary>
	/// <param name="header">The query node representing the header of the object being parsed.</param>
	/// <param name="parentQueryPath">The current query path depth to track nesting levels.</param>
	/// <param name="allowPathDepth">The remaining allowed depth for field traversal.</param>
	/// <param name="isConnection">Indicates whether the object represents a connection type in GraphQL.</param>
	/// <returns>
	/// True if subfields are found and processed, otherwise false.
	/// </returns>
	/// <remarks>
	/// This method iterates through the properties of the abstract object and groups them based on 
	/// their associated union/interface types. It then recursively processes each field while respecting 
	/// the allowed path depth. If fields are found, appropriate query nodes are added.
	/// </remarks>
	protected virtual bool ParseAbstractObject(QueryNode header, int parentQueryPath, int allowPathDepth, bool isConnection = false)
	{
		bool subItemFound = false;
		int parentQueryOrder = queryOrder, queryPath = parentQueryPath + 1;

		//stop if the depth of path is reached.
		if (allowPathDepth <= 0) return subItemFound;

		var fieldsInfo = header.QueryDataType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
		IEnumerable<GraphQLFieldAttribute> interfaceFieldAttrs = fieldsInfo?.SelectMany(oneFieldInfo => GetGraphQLFieldAttributes(oneFieldInfo, header.QueryFieldName, true));

		//all fields with same Interfaces (UnionObjectType) must be combined in the same union object type.
		foreach (var groupedAttrs in interfaceFieldAttrs.GroupBy(x => x.AbstractObjectType) ?? [])
		{
			QueryNode subHeader = CreateQueryNode(header.QueryFieldName, queryPath, null, parentQueryOrder, QueryNodeKind.Header, QueryString.SetAbstractNodeHeader(groupedAttrs.Key));
			bool subfieldFound = false;
			foreach (GraphQLFieldAttribute oneAttr in groupedAttrs)
			{
				subfieldFound = ParseField(oneAttr, queryPath, allowPathDepth, parentQueryOrder) || subfieldFound;
			}

			if (subfieldFound)
			{
				AddQueryNodeEnding(subHeader, queryPath, QueryString.NodeEnd, null);
				subItemFound = true;
			}
		}

		if (subItemFound)
		{
			AddQueryNodeEnding(header, queryPath, QueryString.SetNodeEnd(isConnection), QueryString.SetCostEnd(isConnection));
		}

		return subItemFound;
	}

	/// <summary>
	/// Parses a GraphQL field with object type, extracting its fields and subfields recursively while respecting 
	/// the specified query depth and connection type.
	/// </summary>
	/// <param name="header">The header node representing the GraphQL object being parsed.</param>
	/// <param name="parentQueryPath">The depth level of the parent query node.</param>
	/// <param name="allowPathDepth">The maximum allowed depth for recursive parsing.</param>
	/// <param name="isConnection">Indicates whether the object represents a GraphQL connection.</param>
	/// <returns>True if subfields are found and processed, otherwise false.</returns>
	protected virtual bool ParseObject(QueryNode header, int parentQueryPath, int allowPathDepth, bool isConnection = false)
	{
		bool subItemFound = false;
		int parentQueryOrder = queryOrder, queryPath = parentQueryPath + 1;

		//stop if the depth of path is reached.
		if (allowPathDepth <= 0) return subItemFound;

		var fieldsInfo = header.QueryDataType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
		var graphQLFieldAttributes = fieldsInfo
			.SelectMany(oneFieldInfo => GetGraphQLFieldAttributes(oneFieldInfo, header.QueryFieldName, false))
			.ToList();
		foreach (var attribute in graphQLFieldAttributes)
		{
			subItemFound = ParseField(attribute, queryPath, allowPathDepth, parentQueryOrder) || subItemFound;
		}

		if (subItemFound)
		{
			AddQueryNodeEnding(header, queryPath, QueryString.SetNodeEnd(isConnection), QueryString.SetCostEnd(isConnection));
		}

		return subItemFound;
	}

	/// <summary>
	/// Retrieves GraphQL field attributes from a given property
	/// and ignoring properties that marked with <see cref="JsonIgnoreAttribute"/> or no GraphQLFieldAttribute attached
	/// </summary>
	/// <param name="oneFieldInfo">The property from which to extract GraphQL attributes.</param>
	/// <param name="queryFieldName">The name of the query field for constructing field paths.</param>
	/// <param name="checkAbstractObjectType"> Determines whether to check for AbstractObjectType if property is an interface or union.</param>
	/// <returns>A list of <see cref="GraphQLFieldAttribute"/> instances associated with the property.</returns>
	private List<GraphQLFieldAttribute> GetGraphQLFieldAttributes(PropertyInfo oneFieldInfo, string queryFieldName, bool checkAbstractObjectType = true)
	{
		IEnumerable<GraphQLFieldAttribute> attributes = oneFieldInfo.GetCustomAttributes<GraphQLFieldAttribute>();
		JsonIgnoreAttribute ignoreAttr = oneFieldInfo.GetCustomAttribute<JsonIgnoreAttribute>();
		List<GraphQLFieldAttribute> listOfResults = new List<GraphQLFieldAttribute>();
		foreach (GraphQLFieldAttribute attribute in attributes)
		{
			if (attribute == null || (checkAbstractObjectType && string.IsNullOrEmpty(attribute.AbstractObjectType)) || ignoreAttr != null) continue;

			if (IsSpecifiedFieldName($"{queryFieldName}.{oneFieldInfo.Name}",
				attribute.FieldDataType.IsIn(GraphQLConstants.DataType.Object, GraphQLConstants.DataType.Connection, GraphQLConstants.DataType.Union, GraphQLConstants.DataType.Interface)) == false)
				continue;

			attribute.AttachedFieldName = oneFieldInfo.Name;
			attribute.AttachedFieldType ??= oneFieldInfo.PropertyType;

			listOfResults.Add(attribute);
		}

		return listOfResults;
	}

	protected QueryNode CreateQueryNode(string fieldName, int queryPath, Type queryDataType, int? parentQueryOrder, QueryNodeKind? nodeKind, string queryStr, string costPointExpression = null, List<GraphQLArgument> arguments = null)
	{
		return new QueryNode()
		{
			QueryOrder = queryOrder++,
			QueryPath = queryPath,
			QueryDataType = queryDataType,
			ParentQueryOrder = parentQueryOrder,
			QueryStr = queryStr,
			Arguments = arguments,
			QueryFieldName = fieldName,
			QueryNodeKind = nodeKind,
			CostPointExpression = costPointExpression
		};
	}

	protected string GetCostPointExpression(GraphQLQueryType? queryType = null)
	{
		//For all mutations, Shopify has a fixed 10 cost points.We don't need to do the calculation 
		if (queryType != null && queryType == GraphQLQueryType.Mutation)
		{
			return $"={CostPoint.Mutation}";
		}

		StringBuilder costPointExpr = new StringBuilder();
		bool isFirstExp = true;
		foreach (var queryNode in queryNodesList.OrderBy(x => x.QueryOrder).Where(x => x.CostPointExpression != null))
		{
			if (isFirstExp)
			{
				costPointExpr.Clear();
				costPointExpr.Append($"={queryNode.CostPointExpression}");
				isFirstExp = false;
			}
			else if (queryNode.QueryNodeKind == QueryNodeKind.End)
				costPointExpr.Append($"{queryNode.CostPointExpression}");
			else
				costPointExpr.Append($"+{queryNode.CostPointExpression}");
		}
		return costPointExpr.ToString();
	}

	protected GraphQLArgument GetArgumentForCostPoint(List<GraphQLArgument> arguments)
	{
		if (arguments.All(x => x.AllowNull == false && x.ArgumentValue == null))
			throw new Exception(GraphQLMessages.QueryAgrumentWithoutValue);

		//Find the first argument has value and need to include in the cost point calculation.
		var arg = arguments.FirstOrDefault(x => x.ArgumentValue != null && x.CostCalculationRequired == true);
		if (arg == null)
			throw new Exception(GraphQLMessages.QueryWithoutAgruments);

		return arg;
	}

	protected List<GraphQLArgument> GetArgumentVariables(Type typeOfQueryObject, bool? costCalculationRequired = null)
	{
		List<GraphQLArgument> arguments = new List<GraphQLArgument>();
		int argumentOrder = 0;
		List<Type> removedKey = new List<Type>();
		foreach (var variable in queryArguments)
		{
			if (variable.Key.GetGenericArguments().FirstOrDefault() == typeOfQueryObject ||
				typeOfQueryObject.GetNestedTypes().Any(nestedClass => variable.Key.DeclaringType.ReflectedType != null && nestedClass.FullName.StartsWith(variable.Key.DeclaringType.ReflectedType?.FullName)))
			{
				var attr = variable.Key.GetCustomAttribute<GraphQLArgumentAttribute>();
				if (attr != null)
				{
					arguments.Add(new GraphQLArgument()
					{
						QueryNodeOrder = queryOrder,
						ArgumentOrder = argumentOrder++,
						ArgumentName = attr.AgrumentLabel,
						VariableName = $"{typeOfQueryObject.Name}_{attr.AgrumentLabel}{queryOrder}",
						ArgumentType = attr.AllowNull == false ? $"{attr.AgrumentType}!" : attr.AgrumentType,
						AttachedObjType = typeOfQueryObject,
						ArgumentValue = variable.Value,
						AllowNull = attr.AllowNull,
						CostCalculationRequired = costCalculationRequired != null ? costCalculationRequired.Value : attr.CostCalculationRequired
					});
					removedKey.Add(variable.Key);
				}

			}
		}

		if (arguments.Count > 0) totalQueryArguments.AddRange(arguments);

		//if the key has used, should remove it to avoid recursive usage.
		removedKey.ForEach(key => queryArguments.Remove(key));

		return arguments;
	}

	/// <summary>
	/// Calculates the cost points for a given object type. 
	/// Returns 0 if the type is <see cref="Money"/> or <see cref="MoneyBag"/>; otherwise, returns the original cost point.
	/// </summary>
	/// <param name="objectType">The type of the object to evaluate.</param>
	/// <param name="originalCostPoint">The original cost point value.</param>
	/// <returns>The adjusted cost point based on the object type.</returns>
	private int CalculateCostPoints(Type objectType, int originalCostPoint)
	{
		return objectType == typeof(Money) || objectType == typeof(MoneyBag)
			? 0
			: originalCostPoint;
	}

	private void AddQueryHeader(QueryNode queryHeader)
	{
		queryHeader.QueryStr += QueryString.SetHeaderEnd(totalQueryArguments?.Select(a => a.GetArgumentDefinition())?.ToList());

		queryNodesList.Add(queryHeader);
	}

	private void AddQueryNodeEnding(QueryNode header, int queryPath, string queryNodeEndingStr, string costPointEndingStr = null)
	{
		queryNodesList.Add(header);
		queryNodesList.Add(CreateQueryNode(header.QueryFieldName, queryPath, header.QueryDataType, header.ParentQueryOrder, QueryNodeKind.End, queryNodeEndingStr, costPointEndingStr));
	}

	private void AddUserErrorNodeForMutation(int queryPath, int? parentQueryOrder)
	{
		if (queryNodesList.Any(x => x.ParentQueryOrder == parentQueryOrder && x.QueryFieldName.EndsWith(QueryString.UserErrorsName, StringComparison.OrdinalIgnoreCase)) != true)
			queryNodesList.Add(CreateQueryNode(QueryString.UserErrorsName, queryPath, typeof(MutationUserError), parentQueryOrder, QueryNodeKind.End, QueryString.UserErrorNode, null));
	}

	private void GenerateSpecifiedNamesDictionary(string[] specifiedFieldsOnly)
	{
		GenerateFieldsDictionary(includedFields, specifiedFieldsOnly);
	}

	private void GenerateSpecifiedNamesDictionary(GraphQLQueryOptions queryOptions)
	{
		if (queryOptions?.IncludedFields != null)
			GenerateFieldsDictionary(includedFields, queryOptions.IncludedFields.ToArray());

		if (queryOptions?.ExcludedFields != null)
			GenerateFieldsDictionary(excludedFields, queryOptions.ExcludedFields.ToArray());
	}

	private void GenerateFieldsDictionary(Dictionary<string, List<string>> fieldsDic, string[] fieldsList)
	{
		foreach (string field in fieldsList?.Where(x => !string.IsNullOrEmpty(x)) ?? [])
		{
			var singleField = field.ToLower();
			var fieldWithObjectName = singleField.Split(new string[] { "." }, StringSplitOptions.RemoveEmptyEntries);

			if (fieldsDic.ContainsKey(fieldWithObjectName[0]) == false)
				fieldsDic[fieldWithObjectName[0]] = new List<string>() { singleField };
			else if (fieldsDic[fieldWithObjectName[0]].Any(x => string.Equals(x, singleField, StringComparison.OrdinalIgnoreCase)) == false)
			{
				fieldsDic[fieldWithObjectName[0]].Add(singleField);
			}
		}
	}

	private bool IsSpecifiedFieldName(string fieldName, bool isSubObject = false)
	{
		bool isSpecified = false;

		if (includedFields.IsNullOrEmpty() || string.IsNullOrEmpty(fieldName))
		{
			isSpecified = true;
		}
		else
		{
			isSpecified = IsFieldInFieldsDic(includedFields, fieldName, isSubObject);
		}

		if (isSpecified && excludedFields.CheckedAny())
		{
			if (excludedFields.TryGetValue(fieldName.ToLower(), out var matchedKey))
			{
				isSpecified = matchedKey?.Any(x => string.Equals(x, fieldName, StringComparison.OrdinalIgnoreCase)) != true;
			}
			else
			{
				isSpecified = !IsFieldInFieldsDic(excludedFields, fieldName, isSubObject);
			}
		}

		return isSpecified;
	}

	private bool IsFieldInFieldsDic(Dictionary<string, List<string>> fieldsDic, string fieldName, bool isSubObject = false)
	{
		//If the field name is in the list
		var key = fieldName.ToLower();
		if (fieldsDic.ContainsKey(key) == true) return true;

		//If the field name is not in the list, we should check the object type. If the object type name is in the list, we should include the fields of the object type
		//For example: if specify the name is "LineItems", we should allow to get all field under "LineItems"; if the name is "LineItems.CreatedAt", we should only get "CreatedAt" field.
		var keys = key.Split(new string[] { "." }, StringSplitOptions.RemoveEmptyEntries);

		if (keys.Length <= 1 || !fieldsDic.TryGetValue(keys[0], out var specifiedValues))
		{
			return false;
		}

		if (specifiedValues.Any(value => value == keys[0] || value == key))
		{
			if (isSubObject && fieldsDic.ContainsKey(keys[1]) == false)
			{
				fieldsDic[keys[1]] = [keys[1]];
			}
			return true;
		}

		return false;
	}

	protected class QueryNode
	{
		public int QueryOrder { get; set; } = 0;
		public int QueryPath { get; set; } = 0;
		public int? ParentQueryOrder { get; set; }
		public string QueryStr { get; set; }
		public List<GraphQLArgument> Arguments { get; set; } = new List<GraphQLArgument>();
		public Type QueryDataType { get; set; }
		public string QueryFieldName { get; set; }
		public QueryNodeKind? QueryNodeKind { get; set; }
		public string CostPointExpression { get; set; }
	}

	protected class CostPoint
	{
		public const int Connection = 2;
		public const int Enum = 0;
		public const int Union = 1;
		public const int Interface = 1;
		public const int Object = 1;
		public const int Mutation = 10;
	}

	protected enum QueryNodeKind
	{
		Header,
		Node,
		End
	}

	/// <summary>
	/// Provides predefined GraphQL query string templates and helper methods for constructing GraphQL queries dynamically.
	/// </summary>
	protected class QueryString
	{
		public const string UserErrorsName = "UserErrors";
		public const string UserErrorNode = " userErrors{ field message } ";
		public const string PaginationNode = " pageInfo{ hasNextPage endCursor hasPreviousPage startCursor} ";

		public const string NodeHeader = " {0} {{";
		public const string ScalarNodeHeader = " {0} ";
		public const string NodeHeaderWithArgs = " {0}({1}) {{";
		public const string ScalarNodeHeaderWithArgs = " {0}({1}) ";
		public const string ConnectionNodeHeader = " {0}({1}) {{ nodes {{ ";
		public const string AbstractNodeHeader = " ... on {0} {{";
		public const string MutationHeader = "mutation {0}";
		public const string QueryHeader = "query get{0}";
		public const string CostHeader = "({0} ";
		public const string ConnectionCostHeader = "({0} + [{1}] * ({2} ";

		public const string NodeEnd = " } ";
		public const string ConnectionNodeEnd = $" }} {PaginationNode} }}";
		public const string HeaderEnd = " { ";
		public const string HeaderEndWithArgs = "({0}) {{";
		public const string QueryEnd = " } }";
		public const string ConnectionQueryEnd = $" }} {PaginationNode} }} }}";
		public const string CostEnd = ")";
		public const string ConnectionCostEnd = "))";

		/// <summary>
		/// Constructs a GraphQL node header with optional arguments, scalar handling, and connection type support.
		/// </summary>
		/// <param name="arguments">A list of GraphQL arguments.</param>
		/// <param name="name">The name of the GraphQL node.</param>
		/// <param name="isScalar">Indicates if the node is a scalar field.</param>
		/// <param name="isConnection">Indicates if the node represents a connection.</param>
		/// <returns>A formatted GraphQL node header string.</returns>
		/// <exception cref="Exception">Thrown if a connection node is created without arguments.</exception>
		public static string SetNodeHeader(List<GraphQLArgument> arguments, string name, bool isScalar = false, bool isConnection = false)
		{
			switch (isConnection)
			{
				case true when arguments.IsNullOrEmpty(): throw new Exception(GraphQLMessages.QueryWithoutAgruments);
				case true when arguments.CheckedAny():
					return string.Format(ConnectionNodeHeader, name, string.Join(" , ", arguments.OrderBy(x => x.ArgumentOrder).Select(x => x.GetArgumentExpression())));
				case false when isScalar && arguments.CheckedAny():
					return string.Format(ScalarNodeHeaderWithArgs, name, string.Join(" , ", arguments.OrderBy(x => x.ArgumentOrder).Select(x => x.GetArgumentExpression())));
				case false when isScalar && arguments.IsNullOrEmpty():
					return string.Format(ScalarNodeHeader, name);
				case false when !isScalar && arguments.CheckedAny():
					return string.Format(NodeHeaderWithArgs, name, string.Join(" , ", arguments.OrderBy(x => x.ArgumentOrder).Select(x => x.GetArgumentExpression())));
				default: return string.Format(NodeHeader, name);
			}
		}

		/// <summary>
		/// Constructs a GraphQL abstract node header.
		/// </summary>
		/// <param name="name">The name of the abstract type.</param>
		/// <returns>A formatted abstract node header string.</returns>
		public static string SetAbstractNodeHeader(string name)
			=> string.Format(AbstractNodeHeader, name);

		/// <summary>
		/// Constructs the header for a GraphQL query or mutation.
		/// </summary>
		/// <param name="name">The name of the query or mutation.</param>
		/// <param name="isMutation">Indicates if the operation is a mutation.</param>
		/// <returns>A formatted GraphQL header string.</returns>
		public static string SetQueryHeader(string name, bool isMutation = false)
			=> isMutation
				? string.Format(MutationHeader, name)
				: string.Format(QueryHeader, name);

		/// <summary>
		/// Constructs the query header ending, optionally including argument definitions.
		/// </summary>
		/// <param name="argumentDefinitions">A list of argument definitions.</param>
		/// <returns>A formatted GraphQL header ending string.</returns>
		public static string SetHeaderEnd(List<string> argumentDefinitions)
			=> argumentDefinitions.IsNullOrEmpty()
				? HeaderEnd
				: string.Format(HeaderEndWithArgs, string.Join(",", argumentDefinitions));

		/// <summary>
		/// Constructs the query node ending, supporting both standard and connection nodes.
		/// </summary>
		/// <param name="isConnection">Indicates if the node is a connection node.</param>
		/// <returns>A formatted GraphQL node ending string.</returns>
		public static string SetNodeEnd(bool isConnection = false)
			=> isConnection
				? ConnectionNodeEnd
				: NodeEnd;

		/// <summary>
		/// Constructs the query end statement, supporting both standard and connection queries.
		/// </summary>
		/// <param name="isConnection">Indicates if the query involves a connection.</param>
		/// <returns>A formatted GraphQL query ending string.</returns>
		public static string SetQueryEnd(bool isConnection = false)
			=> isConnection
				? ConnectionQueryEnd
				: QueryEnd;

		/// <summary>
		/// Constructs the cost estimation header for a query, supporting both standard and connection queries.
		/// </summary>
		/// <param name="costPoint">The estimated cost point of the query.</param>
		/// <param name="isConnection">Indicates if the query is a connection query.</param>
		/// <param name="variableName">Optional variable name used in cost estimation.</param>
		/// <returns>A formatted cost header string.</returns>
		public static string SetCostHeader(int costPoint, bool isConnection = false, string variableName = null)
			=> isConnection
				? string.Format(ConnectionCostHeader, CostPoint.Connection, variableName, costPoint)
				: string.Format(CostHeader, costPoint);

		/// <summary>
		/// Constructs the cost estimation ending for a query, supporting both standard and connection queries.
		/// </summary>
		/// <param name="isConnection">Indicates if the query is a connection query.</param>
		/// <returns>A formatted cost estimation ending string.</returns>
		public static string SetCostEnd(bool isConnection = false)
			=> isConnection
				? ConnectionCostEnd
				: CostEnd;
	}
}
