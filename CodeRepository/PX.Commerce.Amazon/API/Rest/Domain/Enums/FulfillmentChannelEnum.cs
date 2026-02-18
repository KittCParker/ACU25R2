using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace PX.Commerce.Amazon.API.Rest
{
    /// <summary>
    /// Whether the order was fulfilled by Amazon (AFN) or by the seller (MFN).
    /// </summary>
    /// <value>Whether the order was fulfilled by Amazon (AFN) or by the seller (MFN).</value>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum FulfillmentChannelEnum
    {
		/// <summary>
		/// Enum MFN for value: MFN
		/// </summary>
		[EnumMember(Value = "MFN")]
		MFN = 1,

		/// <summary>
		/// Enum AFN for value: AFN
		/// </summary>
		[EnumMember(Value = "AFN")]
		AFN = 2
    }
}
