using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest
{
    /// <summary>
	/// A currency type and amount.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class Currency
    {
        /// <summary>
        /// The three-digit currency code. In ISO 4217 format.
        /// </summary>
        /// <value>The three-digit currency code. In ISO 4217 format.</value>
        [JsonProperty("CurrencyCode")]
        [CommerceDescription(AmazonCaptions.CurrencyCode, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
        public string CurrencyCode { get; set; }

        /// <summary>
        /// The currency amount.
        /// </summary>
        /// <value>The currency amount.</value>
        [JsonProperty("CurrencyAmount")]
        [CommerceDescription(AmazonCaptions.Amount, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
        public decimal? CurrencyAmount { get; set; }

		/// <summary>
		/// Defines if the instance contains all nesessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instanse is valid; otherwise - false.</value>
		public bool IsValid => !string.IsNullOrWhiteSpace(this.CurrencyCode) &&
			CurrencyAmount.HasValue &&
			CurrencyAmount is not decimal.Zero;
	}
}
