namespace PX.Objects.GL.Consolidation
{
	internal class BranchAPITmp
	{
		public virtual ApiProperty<string> BranchCD { get; set; }
		public virtual ApiProperty<string> OrganizationCD { get; set; }
		public virtual ApiProperty<string> AcctName { get; set; }
		public virtual ApiProperty<string> LedgerCD { get; set; }
	}
	internal class BranchAPI
	{
		public virtual string BranchCD { get; set; }
		public virtual string OrganizationCD { get; set; }
		public virtual string AcctName { get; set; }
		public virtual string LedgerCD { get; set; }
	}
}
