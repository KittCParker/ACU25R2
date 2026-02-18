namespace PX.Objects.GL.Consolidation
{
	internal class LedgerAPITmp
	{
		public virtual ApiProperty<string> LedgerCD { get; set; }
		public virtual ApiProperty<string> Descr { get; set; }
		public virtual ApiProperty<string> BalanceType { get; set; }
	}
	internal class LedgerAPI
	{
		public virtual string LedgerCD { get; set; }
		public virtual string Descr { get; set; }
		public virtual string BalanceType { get; set; }
	}
}
