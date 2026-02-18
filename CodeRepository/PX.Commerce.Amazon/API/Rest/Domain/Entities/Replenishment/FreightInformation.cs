#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Freight information describes the skus being transported.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class FreightInformation: BCAPIEntity
{
	/// <summary>
	/// Currency definition.
	/// </summary>
	[JsonProperty("declaredValue")]
	public Currency? DeclaredValue { get; set; }

	/// <summary>
	/// Freight class. 
	/// </summary>
	/// <value>Can be: NONE, FC_50, FC_55, FC_60, FC_65, FC_70, FC_77_5, FC_85, FC_92_5, FC_100, FC_110, FC_125, FC_150, FC_175,
	/// FC_200, FC_250, FC_300, FC_400, FC_500.</value>
	[JsonProperty("freightClass")]
	public string? FreightClass { get; set; }
}
