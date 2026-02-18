#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a product variant selected option.
/// </summary>
public class SelectedOptionGQL : BCAPIEntity
{
	/// <summary>
	/// Gets the default option for a product.
	/// </summary>
	/// <value>The default option for a product.</value>
	public static SelectedOptionGQL? Default { get; } = new SelectedOptionGQL { Name = ShopifyGraphQLConstants.DefaultVariantOptionName, Value = ShopifyGraphQLConstants.DefaultVariantOptionValue };

	/// <summary>
	/// Gets or sets the selected option name. 
	/// </summary>
	/// <value>The selected option name.</value>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the selected option value. 
	/// </summary>
	/// <value>The selected option value.</value>
	[JsonProperty("optionValue")]
	[GraphQLField("optionValue", GraphQLConstants.DataType.Object, typeof(ProductOptionValueGQL))]
	public ProductOptionValueGQL? OptionValue { get; set; }

	/// <summary>
	/// Gets or sets the selected option value. 
	/// </summary>
	/// <value>The selected option value.</value>
	[JsonProperty("value")]
	[GraphQLField("value", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Value { get; set; }

	/// <summary>
	/// Defines if the instance equals to the specified <paramref name="obj"/>.
	/// </summary>
	/// <param name="obj">The object to compare.</param>
	/// <returns>True if the specified <paramref name="obj"/> is equal to the current instance.</returns>
	public override bool Equals(object obj)
	{
		if (obj is not SelectedOptionGQL selectedOption)
			return false;

		return string.Equals(this.Name, selectedOption.Name)
			&& string.Equals(this.Value, selectedOption.Value);
	}

	/// <summary>
	/// Gets the hash code for the instance.
	/// </summary>
	/// <returns>The hash code for the instance.</returns>
	public override int GetHashCode()
	{
		int hashCode = -244751520;
		hashCode = hashCode * -1521134295 + EqualityComparer<string?>.Default.GetHashCode(Name);
		hashCode = hashCode * -1521134295 + EqualityComparer<string?>.Default.GetHashCode(Value);
		return hashCode;
	}
}
