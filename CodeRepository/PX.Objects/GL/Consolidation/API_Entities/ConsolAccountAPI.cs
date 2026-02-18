namespace PX.Objects.GL.Consolidation
{
	internal class ConsolAccountAPITmp
	{
		public virtual ApiProperty<string> AccountCD { get; set; }
		public virtual ApiProperty<string> Description { get; set; }

		public ConsolAccountAPITmp() { }
		public ConsolAccountAPITmp(string accountCD, string description)
		{
			AccountCD = new ApiProperty<string>(accountCD);
			Description = new ApiProperty<string>(description);
		}
	}
	internal class ConsolAccountAPI
	{
		public virtual string AccountCD { get; set; }
		public virtual string Description { get; set; }
	}
}
