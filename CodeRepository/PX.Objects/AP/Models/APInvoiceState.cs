namespace PX.Objects.AP
{
    /// <summary>
    /// This class provide information about state <see cref="APInvoice"></c>
    /// </summary>
    public class APInvoiceState
    {
        public bool DontApprove;
        public bool HasPOLink;
        public bool IsDocumentPrepayment;
        public bool IsDocumentInvoice;
        public bool IsDocumentPrepaymentInvoice;
        public bool IsDocumentDebitAdjustment;
        public bool IsDocumentCreditAdjustment;
        public bool IsDocumentOnHold;
        public bool IsDocumentScheduled;
        public bool IsDocumentPrebookedNotCompleted;
        public bool IsDocumentReleasedOrPrebooked;
        public bool IsDocumentVoided;
        public bool IsDocumentRejected;
        public bool RetainageApply;
        public bool IsRetainageDocument;
        public bool IsRetainageDebAdj;
		public bool IsRetainageReversing;
		public bool IsRetainageApplyDocument;
		public bool IsPrepaymentInvoiceReversing;
		public bool IsDocumentRejectedOrPendingApproval;
        public bool IsDocumentApprovedBalanced;
		public bool PaymentsByLinesAllowed;
		public bool LandedCostEnabled;
        public bool IsFromExpenseClaims;
		[System.Obsolete("This item has been deprecated and will be removed in Acumatica ERP 2025R2. For the details see AC-306704.")]
		public bool AllowAddPOByProject;
		public bool IsCuryEnabled;
		public bool IsFromPO;
		public bool IsAssignmentEnabled;
		public bool IsPrepaymentRequestFromPO => IsDocumentPrepayment && IsFromPO;
        public bool IsDocumentEditable => !IsDocumentReleasedOrPrebooked && !IsDocumentRejectedOrPendingApproval && !IsDocumentApprovedBalanced;
    }
}
