namespace PX.Objects.PM
{
	public interface IProjectAccountsSource
	{
		int? ProjectID { get; set; }

		int? DefaultSalesAccountID { get; set; }
		int? DefaultSalesSubID { get; set; }
		
		int? DefaultExpenseAccountID { get; set; }
		
		int? DefaultExpenseSubID { get; set; }
		int? DefaultAccrualAccountID { get; set; }
		
		int? DefaultAccrualSubID { get; set; }
	}
}
