using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Objects;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing a fee associated with an event.
	/// </summary>
	public class FeeComponent : BCAPIEntity, ICharge
	{
		/// <summary>
		/// Gets or sets the type of fee.
		/// </summary>
		/// <value>The type of fee.</value>
		[JsonProperty("FeeType")]
		public string FeeType { get; set; }

		/// <summary>
		/// Gets or sets the amount of the fee.
		/// </summary>
		/// <value>The amount of the fee.</value>
		[JsonProperty("FeeAmount")]
		public Currency FeeAmount { get; set; }

		/// <summary>
		/// Defines if the instance contains all necessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instance is valid; otherwise - false.</value>
		public bool IsValid =>
			this.FeeAmount != null
			&& this.FeeAmount.IsValid
			&& !string.IsNullOrWhiteSpace(this.FeeType);

		///<inheritdoc/>
		[JsonIgnore]
		public decimal ChargedAmount
		{
			get
			{
				if (!IsValid)
					return decimal.Zero;

				return FeeAmount.CurrencyAmount.Value;
			}
		}

		///<inheritdoc/>
		[JsonIgnore]
		public string ChargeDescription => FeeType;
	}
}
