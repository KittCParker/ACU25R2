namespace PX.Objects.GL.Consolidation
{
	internal class ConsolidationDataAPITmp
	{
		public virtual ApiProperty<string> LedgerCD { get; set; }
		public virtual ApiProperty<string> BranchCD { get; set; }
		public virtual ConsolidationItemAPITmp[] Result { get; set; }
	}
}
