namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The Attribute that using for GraphQL argument
	/// </summary>
	public class GraphQLArgumentAttribute: System.Attribute 
	{
		public virtual string AgrumentLabel { get; protected set; }

		public virtual string AgrumentType { get; protected set; }

		public virtual bool? AllowNull { get; protected set; }

		public virtual bool CostCalculationRequired { get; protected set; }

		public GraphQLArgumentAttribute(string agrumentLabel, string agrumentType, bool allowNull = true, bool costCalculationRequired = false)
		{
			AgrumentLabel = agrumentLabel;
			AgrumentType = agrumentType;
			AllowNull = allowNull;
			CostCalculationRequired = costCalculationRequired;
		}
	}
}
