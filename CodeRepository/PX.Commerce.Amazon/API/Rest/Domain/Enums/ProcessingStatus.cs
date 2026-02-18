using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Holds the values for processing statuses.
	/// </summary>
	[JsonConverter(typeof(StringEnumConverter))]
	public enum ProcessingStatus
	{
		/// <summary>
		/// Open processing status.
		/// </summary>
		[EnumMember(Value = "Open")]
		Open = 1,

		/// <summary>
		/// Closed processing status.
		/// </summary>
		[EnumMember(Value = "Closed")]
		Closed = 2,

		/// <summary>
		/// Pending processing status.
		/// </summary>
		[EnumMember(Value = "Pending")]
		Pending = 4
	}
}
