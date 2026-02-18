using System;

namespace PX.Objects.AR.CCPaymentProcessing.Interfaces
{
	public interface IExternalTransaction
	{
		int? TransactionID { get; set; }
		string DocType { get; set; }
		string RefNbr { get; set; }
		string OrigDocType { get; set; }
		string OrigRefNbr { get; set; }
		string VoidDocType { get; set; }
		string VoidRefNbr { get; set; }
		string TranNumber { get; set; }
		string TranApiNumber { get; set; }
		string CommerceTranNumber { get; set; }
		string AuthNumber { get; set; }
		decimal? Amount { get; set; }
		string ProcStatus { get; set; }
		string ProcessingCenterID { get; set; }
		DateTime? LastActivityDate { get; set; }
		string Direction { get; set; }
		bool? Active { get; set; }
		bool? Completed { get; set; }
		bool? NeedSync { get; set; }
		bool? SaveProfile { get; set; }
		int? ParentTranID { get; set; }
		DateTime? ExpirationDate { get; set; }
		string CVVVerification { get; set; }
		string SyncStatus { get; set; }
		string SyncMessage { get; set; }
		Guid? NoteID { get; set; }
		string LastDigits { get; set; }
		string CardType { get; set; }
	}
}
