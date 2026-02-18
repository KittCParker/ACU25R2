#nullable enable
using PX.Commerce.Shopify.API.GraphQL;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.Utilities;

/// <summary>
/// Provides functionality to convert weight.
/// </summary>
public static class WeightGQLExtensions
{
	/// <summary>
	/// A dictionary containing conversion rates between different weight units.
	/// The key is a tuple of source and target units, and the value is the conversion rate.
	/// </summary>
	private static Dictionary<(string, string), decimal> fromToConversionRates = new()
	{
		{ (WeightUnitGQL.Grams, WeightUnitGQL.Grams), 1m },
		{ (WeightUnitGQL.Kilograms, WeightUnitGQL.Grams), 1000m },
		{ (WeightUnitGQL.Ounces, WeightUnitGQL.Grams), 28.3495m },
		{ (WeightUnitGQL.Pounds, WeightUnitGQL.Grams), 453.592m },
		{ (WeightUnitGQL.Grams, WeightUnitGQL.Kilograms), 0.001m },
		{ (WeightUnitGQL.Kilograms, WeightUnitGQL.Kilograms), 1m },
		{ (WeightUnitGQL.Ounces, WeightUnitGQL.Kilograms), 0.0283495m },
		{ (WeightUnitGQL.Pounds, WeightUnitGQL.Kilograms), 0.453592m },
		{ (WeightUnitGQL.Grams, WeightUnitGQL.Ounces), 0.035274m },
		{ (WeightUnitGQL.Kilograms, WeightUnitGQL.Ounces), 35.274m },
		{ (WeightUnitGQL.Ounces, WeightUnitGQL.Ounces), 1m },
		{ (WeightUnitGQL.Pounds, WeightUnitGQL.Ounces), 16m },
		{ (WeightUnitGQL.Grams, WeightUnitGQL.Pounds), 0.00220462m },
		{ (WeightUnitGQL.Kilograms, WeightUnitGQL.Pounds), 2.20462m },
		{ (WeightUnitGQL.Ounces, WeightUnitGQL.Pounds), 0.0625m },
		{ (WeightUnitGQL.Pounds, WeightUnitGQL.Pounds), 1m }
	};

	/// <summary>
	/// A dictionary mapping ERP weight units to their corresponding GraphQL weight units.
	/// The key is the ERP unit, and the value is the GraphQL unit.
	/// </summary>
	private static Dictionary<string, string> erpUnitPerGqlUnit = new()
	{
		{ ERPWeightUnitOfMeasureId.GramUnit, WeightUnitGQL.Grams },
		{ ERPWeightUnitOfMeasureId.KilogramUnit, WeightUnitGQL.Kilograms },
		{ ERPWeightUnitOfMeasureId.OunceUnit, WeightUnitGQL.Ounces },
		{ ERPWeightUnitOfMeasureId.PoundUnit, WeightUnitGQL.Pounds },
		{ ERPWeightUnitOfMeasureId.PoundSingularUnit, WeightUnitGQL.Pounds },
		{ ERPWeightUnitOfMeasureId.PoundPluralUnit, WeightUnitGQL.Pounds },
	};

	/// <summary>
	/// A dictionary mapping GraphQL weight units to their corresponding ERP weight units.
	/// The key is the GraphQL unit, and the value is the ERP unit.
	/// </summary>
	private static Dictionary<string, string> gqlUnitPerErpUnit = new()
	{
		{ WeightUnitGQL.Grams, ERPWeightUnitOfMeasureId.GramUnit },
		{ WeightUnitGQL.Kilograms, ERPWeightUnitOfMeasureId.KilogramUnit },
		{ WeightUnitGQL.Ounces, ERPWeightUnitOfMeasureId.OunceUnit },
		{ WeightUnitGQL.Pounds, ERPWeightUnitOfMeasureId.PoundUnit }
	};

	/// <summary>
	/// Converts current weight to the specified <paramref name="toUnit"/> unit of measure.
	/// </summary>
	/// <param name="weightGQL">The weight to be converted.</param>
	/// <param name="toUnit">Unit to which the weight to be converted.</param>
	/// <returns>The weight in the specified <paramref name="toUnit"/> unit of measure.</returns>
	public static decimal? ConvertTo(this WeightGQL weightGQL, string toUnit = WeightUnitGQL.Kilograms)
	{
		if (weightGQL is null
			|| string.IsNullOrWhiteSpace(weightGQL.Unit)
			|| !weightGQL.Value.HasValue
			|| string.IsNullOrWhiteSpace(toUnit))
			return null;

		if (!fromToConversionRates.TryGetValue((weightGQL.Unit!, toUnit), out decimal rate))
			return null;

		return weightGQL.Value * rate;
	}

	/// <summary>
	/// Converts the specified <paramref name="internalUnit"/> to the <see cref="WeightUnitGQL"/>
	/// </summary>
	/// <param name="internalUnit">The ERP unit of measure.</param>
	/// <returns>The corresponding <see cref="WeightUnitGQL"/> unit of measure.</returns>
	public static string? ToGQLUnit(this string internalUnit)
	{
		if (string.IsNullOrWhiteSpace(internalUnit))
			return null;

		if (erpUnitPerGqlUnit.TryGetValue(internalUnit, out string externalUnit))
			return externalUnit;

		return internalUnit;
	}

	/// <summary>
	/// Converts the specified <paramref name="externalUnit"/> to the <see cref="WeightUnitGQL"/>
	/// </summary>
	/// <param name="externalUnit">The Shopify GQL unit of measure.</param>
	/// <returns>The corresponding ERP unit of measure.</returns>
	public static string? ToERPUnit(this string externalUnit)
	{
		if (string.IsNullOrWhiteSpace(externalUnit))
			return null;

		if (gqlUnitPerErpUnit.TryGetValue(externalUnit, out string internalUnit))
			return internalUnit;

		return internalUnit;
	}
}
