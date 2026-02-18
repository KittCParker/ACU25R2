using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Specifies the weight unit and value inputs.
/// </summary>
public class WeightInput
{
	/// <summary>
	/// Unit of measurement for value.
	/// </summary>
	/// <remarks>The values to use are here <see cref="WeightUnitGQL"/>.</remarks>
	[JsonProperty("unit", NullValueHandling = NullValueHandling.Ignore)]
	public string Unit { get; set; }

	/// <summary>
	/// The weight value using the unit system specified with weight_unit.
	/// </summary>
	[JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
	public decimal? Value { get; set; }

	/// <summary>
	/// Gets the value that defines if the input model is valid.
	/// </summary>
	[JsonIgnore]
	public bool IsValid => !string.IsNullOrWhiteSpace(this.Unit) && this.Value.HasValue && this.Value != decimal.Zero;
}
