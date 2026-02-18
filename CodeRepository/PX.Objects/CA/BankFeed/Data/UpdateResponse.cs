using System.Text.Json.Serialization;

namespace PX.Objects.CA.BankFeed
{
	internal class UpdateResponse
	{
		[JsonPropertyName("updated")]
		public bool Updated { get; set; }
		[JsonPropertyName("error_reason")]
		public string ErrorReason { get; set; }
	}
}
