using System;

namespace PX.Objects.AM
{
	public interface IProdCostTran : IProdOper
	{
		string DocType { get; set; }
		string TranType { get; set; }
		int? SubcontractSource { get; set; }
		bool? IsScrap { get; set; }
		bool? IsByproduct { get; set; }
		bool? LastOper { get; set; }
		Decimal? TranAmt { get; set; }
		Int32? LaborTime { get; set; }
		Decimal? BaseQty { get; set; }
		Int32? LineNbr { get; set; }
		bool? IsGLEntry { get; set; }
		bool? IsWIPDebit { get; set; }
		int? WIPAcctID { get; set; }
		int? GLLineNbr { get; set; }
		int? AcctID { get; set; }
		int? WIPSubID { get; set; }
		int? SubID { get; set; }
		int? ProjectID { get; set; }
		int? TaskID { get; set; }
		int? CostCodeID { get; set; }
		string TranDesc { get; set; }
		DateTime? TranDate { get; set; }
		int? BranchID { get; set; }
		string BatNbr { get; set; }
	}
}
