namespace PX.Objects.GL.Consolidation
{
	internal class OrganizationAPITmp
	{
		public virtual ApiProperty<string> OrganizationCD { get; set; }
		public virtual ApiProperty<string> OrganizationName { get; set; }
		public virtual ApiProperty<string> LedgerCD { get; set; }
	}
	internal class OrganizationAPI
	{
		public virtual string OrganizationCD { get; set; }
		public virtual string OrganizationName { get; set; }
		public virtual string LedgerCD { get; set; }
	}
}
