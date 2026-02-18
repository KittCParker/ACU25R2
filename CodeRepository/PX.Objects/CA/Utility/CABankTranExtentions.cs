namespace PX.Objects.CA.MultiCurrency
{
	public static class CABankTranExtentions
	{
		public static bool CanCreateCurrencyInfo(this CABankTran cABankTran)
		{
			if (cABankTran is null)
			{
				return false;
			}

			return cABankTran.CreateDocument == true || cABankTran.MultipleMatching == true;
		}
	}
}
