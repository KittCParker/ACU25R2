namespace PX.Objects.GL.Consolidation
{
	internal class ConsolidationItemAPITmp
	{
		public virtual ApiProperty<string> AccountCD { get; set; }
		public virtual ApiProperty<decimal?> ConsolAmtCredit { get; set; }
		public virtual ApiProperty<decimal?> ConsolAmtDebit { get; set; }
		public virtual ApiProperty<string> FinPeriodID { get; set; }
		public virtual ApiProperty<string> MappedValue { get; set; }
		public virtual ApiProperty<int?> MappedValueLength { get; set; }
		public ConsolidationItemAPI ToApiItem()
		{
			return new ConsolidationItemAPI()
			{
				AccountCD = AccountCD.value,
				ConsolAmtCredit = ConsolAmtCredit.value,
				ConsolAmtDebit = ConsolAmtDebit.value,
				FinPeriodID = string.IsNullOrEmpty(FinPeriodID.value) ? string.Empty : FinPeriodID.value.Substring(2, 4) + FinPeriodID.value.Substring(0, 2),
				MappedValue = MappedValue.value,
				MappedValueLength = MappedValueLength.value
			};

		}
	}
	internal class ConsolidationItemAPI
	{
		public virtual string AccountCD { get; set; }
		public virtual decimal? ConsolAmtCredit { get; set; }
		public virtual decimal? ConsolAmtDebit { get; set; }
		public virtual string FinPeriodID { get; set; }
		public virtual string MappedValue { get; set; }
		public virtual int? MappedValueLength { get; set; }
	}
}
