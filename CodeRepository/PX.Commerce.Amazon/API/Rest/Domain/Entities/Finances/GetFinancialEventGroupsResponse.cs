using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest.Domain.Entities.Finances
{
	/// <summary>
	/// The response schema for the listFinancialEventGroups operation.
	/// </summary>
	public class GetFinancialEventGroupsResponse : IEntityPayloadResponse<FinancialEventGroupList>
	{
		/// <summary>
		/// Gets or sets the payload for the listFinancialEventGroups operation.
		/// </summary>
		/// <value>The payload for the listFinancialEventGroups operation.</value>
		[JsonProperty("payload")]
		public FinancialEventGroupList Payload { get; set; }
	}
}
