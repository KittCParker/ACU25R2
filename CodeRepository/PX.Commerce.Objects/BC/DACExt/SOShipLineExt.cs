using PX.Commerce.Core;
using PX.Data;
using PX.Objects.SO;
using System;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// DAC extension of SOShipLine to add additional properties.
	/// </summary>
	[Serializable]
	public sealed class BCSOShipLineExt : PXCacheExtension<SOShipLine>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		#region AssociatedOrderLineNbr
		/// <summary>
		/// An optional associated order line number.
		/// </summary>
		[PXDBInt()]
		[PXUIField(DisplayName = "Associated Order Line Nbr.", Visible = false, Enabled = false)]
		public int? AssociatedOrderLineNbr { get; set; }
		/// <inheritdoc cref="AssociatedOrderLineNbr"/>
		public abstract class associatedOrderLineNbr : PX.Data.BQL.BqlInt.Field<associatedOrderLineNbr> { }
		#endregion

		#region GiftMessage
		/// <summary>
		/// An optional gift message for this Ship Line.
		/// </summary>
		[PXDBString(200, IsUnicode = true)]
		[PXUIField(DisplayName = "Gift Message", Visible = false, Enabled = false)]
		public string GiftMessage { get; set; }
		/// <inheritdoc cref="GiftMessage"/>
		public abstract class giftMessage : PX.Data.BQL.BqlString.Field<giftMessage> { }
		#endregion
	}
}
