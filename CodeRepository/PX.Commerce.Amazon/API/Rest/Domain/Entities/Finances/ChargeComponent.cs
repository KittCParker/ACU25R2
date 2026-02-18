using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Objects;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing a charge on the seller's account.
	/// </summary>
	public class ChargeComponent : BCAPIEntity, ICharge
	{
		/// <summary>
		/// Gets or sets the type of charge.
		/// </summary>
		/// <value>The type of charge.</value>
		[JsonProperty("ChargeType")]
		public string ChargeType { get; set; }

		/// <summary>
		/// Gets or sets the amount of the charge.
		/// </summary>
		/// <value>The amount of the charge.</value>
		[JsonProperty("ChargeAmount")]
		public Currency ChargeAmount { get; set; }

		/// <summary>
		/// Defines if the instance contains all necessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instance is valid; otherwise - false.</value>
		public bool IsValid =>
			this.ChargeAmount != null
			&& this.ChargeAmount.IsValid
			&& !string.IsNullOrWhiteSpace(this.ChargeType);

		public bool IsTaxCharge => ChargeType.Contains(AmazonConstants.Tax);

		public bool IsPrincipalCharge => string.Equals(ChargeType, AmazonConstants.Principal, System.StringComparison.OrdinalIgnoreCase);
		public bool IsAdditional => !(IsTaxCharge || ChargeType.Contains(AmazonConstants.Principal));

		///<inheritdoc/>
		[JsonIgnore]
		public decimal ChargedAmount
		{
			get
			{
				if (!IsValid)
					return decimal.Zero;

				return ChargeAmount.CurrencyAmount.Value;
			}
		}

		///<inheritdoc/>
		[JsonIgnore]
		public string ChargeDescription => ChargeType;
	}
}
