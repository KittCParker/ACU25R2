using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing a promotion value on the seller's account.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]	
    public class Promotion : BCAPIEntity
	{
        /// <summary>
        /// The seller-specified identifier for the promotion.
        /// </summary>
        /// <value>The seller-specified identifier for the promotion.</value>
        [JsonProperty("PromotionId")]
        public string PromotionId { get; set; }

        /// <summary>
        /// The type of promotion.
        /// </summary>
        /// <value>The type of promotion.</value>
        [JsonProperty("PromotionType")]
        public string PromotionType { get; set; }

        /// <summary>
        /// The amount of promotional discount applied to the item.
        /// </summary>
        /// <value>The amount of promotional discount applied to the item.</value>
        [JsonProperty("PromotionAmount")]
        public Currency PromotionAmount { get; set; }

		/// <summary>
		/// Defines if the instance contains all necessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instance is valid; otherwise - false.</value>
		public bool IsValid =>
			this.PromotionAmount?.IsValid == true
			&& !string.IsNullOrWhiteSpace(this.PromotionType);
	}
}
