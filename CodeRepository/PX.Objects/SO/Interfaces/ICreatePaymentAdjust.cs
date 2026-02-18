namespace PX.Objects.SO.Interfaces
{
	public interface ICreatePaymentAdjust
	{
		string AdjdOrderNbr { get; }
		string AdjdOrderType { get; }
		string AdjgRefNbr { get; }
		string AdjgDocType { get; }
		decimal? CuryAdjdAmt { get; }
		decimal? CuryAdjgAmt { get; }
		bool? IsCCPayment { get; }
		bool? IsCCAuthorized { get; }
		bool? IsCCCaptured { get; }
		bool? Voided { get; }
		bool? Released { get; }
	}
}
