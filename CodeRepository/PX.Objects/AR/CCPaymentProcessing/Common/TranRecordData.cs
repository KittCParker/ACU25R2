using System;

namespace PX.Objects.AR.CCPaymentProcessing.Common
{
	public class TranRecordData
	{
		public string ExternalTranId { get; set; }

		public string ExternalTranApiId { get; set; }

		public string CommerceTranNumber { get; set; }

		public string RefExternalTranId { get; set; }

		public string ProcessingCenterId { get; set; }

		public int? RefInnerTranId { get; set; }
		
		public string AuthCode { get; set; }

		public string TranStatus { get; set; }

		public decimal? Amount { get; set; }

		public string ResponseCode { get; set; }

		public string ResponseText { get; set; }

		public DateTime? ExpirationDate { get; set; }

		public DateTime? TransactionDate { get; set; }

		public string CvvVerificationCode { get; set; }

		public string ExtProfileId { get; set; } 

		public bool CreateProfile { get; set; }

		public bool NeedSync { get; set; }

		public bool Imported { get; set; }

		public bool NewDoc { get; set; }

		public bool AllowFillVoidRef { get; set; }

		public bool KeepNewTranDeactivated { get; set; }
		/// <summary>The <see cref="ExternalTransaction.TransactionID" /> identifier after recording operation.</summary>
		public int? InnerTranId { get; set; }
		public string PayLinkExternalId { get; set; }

		public bool ValidateDoc { get; set; } = true;

		public Guid? TranUID { get; set; }
		public CCCardType CardType { get; set; }
		public string ProcCenterCardTypeCode { get; set; }
		public bool IsLocalValidation { get; set; }
		public decimal? Tax { get; set; }
		public decimal? Subtotal { get; set; }
		public bool Level3Support { get; set; }
		public string TerminalID { get; set; }
		public string LastDigits { get; set; }
		public string TranType { get; set; }
	}
}
