namespace PX.Objects.GL.Consolidation
{
	internal class ConsolidationDataParametersAPITmp
	{
		public virtual ApiProperty<string> LedgerCD { get; set; }
		public virtual ApiProperty<string> BranchCD { get; set; }

		public ConsolidationDataParametersAPITmp() { }
		public ConsolidationDataParametersAPITmp(string ledgerCD, string branchCD)
		{
			LedgerCD = new ApiProperty<string>(ledgerCD);
			BranchCD = new ApiProperty<string>(branchCD);
		}
	}
	internal class ConsolRecordsParametersAPI
	{
		public virtual string LedgerCD { get; set; }
		public virtual string BranchCD { get; set; }

		public ConsolRecordsParametersAPI() { }
		public ConsolRecordsParametersAPI(string ledgerCD, string branchCD)
		{
			this.LedgerCD = ledgerCD;
			this.BranchCD = branchCD;
		}
	}
}
