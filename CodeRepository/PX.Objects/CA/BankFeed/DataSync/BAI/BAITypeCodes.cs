namespace PX.Objects.CA.BankFeed.DataSync
{
	/// <summary>
	/// Type of code in a BAI2 code dictionary
	/// </summary>
	public enum BAICodeType
	{
		Skip,
		Debit,
		Credit
	}

	/// <summary>
	/// Information about BAI2 codes
	/// </summary>
	public class BAICode
	{
		public int Code { get; set; }
		public BAICodeType CodeType { get; set; }
		public string Descripton { get; set; }

		public BAICode(int code, BAICodeType codeType, string descripton)
		{
			Code = code;
			CodeType = codeType;
			Descripton = descripton;
		}
	}
}
