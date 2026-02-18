namespace PX.Objects.PR
{
	/// <summary>
	/// PR and wildcard, to use with Like BQL operator
	/// </summary>
	public class pr_ : PX.Data.BQL.BqlString.Constant<pr_>
	{
		public pr_() : base(PRWildCard) { }
		public const string PRWildCard = "PR%";
	}

	internal static class PRSubAccountMaskConstants
	{
		public const string EarningMaskName = "PREarnings";
		public const string AlternateEarningMaskName = "PREarningsAlternate";
		public const string DeductionMaskName = "PRDeductions";
		public const string BenefitExpenseMaskName = "PRBenefitExpense";
		public const string AlternateBenefitExpenseMaskName = "PRBenefitExpenseAlternate";
		public const string TaxMaskName = "PRTaxes";
		public const string TaxExpenseMaskName = "PRTaxExpense";
		public const string AlternateTaxExpenseMaskName = "PRTaxExpenseAlternate";
		public const string PTOMaskName = "PRPTO";
		public const string PTOExpenseMaskName = "PRPTOExpense";
		public const string AlternatePTOExpenseMaskName = "PRPTOExpenseAlternate";
	}

	public static class PRQueryParameters
	{
		public const string DownloadAuf = "DbgDownloadAuf";
	}

	internal static class PRFileNames
	{
		public const string Auf = "auf.txt";
	}

	public static class PayChecksReportParameters
	{
		public const string BaseReportID = "PR641010";
		public const string DetailedReportID = "PR642000";
	}

	public static class PayStubsReportParameters
	{
		public const string BaseReportID = "PR641000";
		public const string DetailedReportID = "PR642010";
	}

	public static class PayStubsDirectDepositReportParameters
	{
		public const string BaseReportID = "PR641015";
		public const string DetailedReportID = "PR642015";
		public const string BatchNbr = "DDBatchID";
	}

	public class GLAccountSubSource
	{
		public const string Branch = "B";
		public const string Employee = "E";
		public const string DeductionCode = "D";
		public const string LaborItem = "L";
		public const string PayGroup = "G";
		public const string EarningType = "R";
		public const string TaxCode = "X";
		public const string Project = "J";
		public const string Task = "T";
		public const string PTOBank = "O";
	}

	public static class DateConstants
	{
		public const byte HoursPerDay = 24;
		public const byte HoursPerWeek = 7 * HoursPerDay;
		public const byte WeeksPerYear = 52;
		public const byte MonthsPerYear = 12;
	}
	
	public static class WebserviceContants
	{
		// Has to match the first value defined in PX.Payroll.Data.AatrixPredefinedFields in the payrollws repo
		public const int FirstAatrixPredefinedField = 4000;

		// Has to be greater than the last value defined in PX.Payroll.Data.AatrixPredefinedFields in the payrollws repo
		public const int LastAatrixPredefinedField = 4999;
		
		public const string IncludeRailroadTaxesSetting = "IncludeRailroadTaxes";
		public const string CompanyWagesYtdSetting = "CompanyWagesYtd";
		public const string CompanyWagesQtdSetting = "CompanyWagesQtd";
	}

	public static class RL1BoxNames
	{
		public const string RL1BoxO = "O_AutreRevenu";
		public const string RL1BoxOAmount = "MontantCaseO";
	}

	internal static class PRSelectionPeriodIDs
	{
		public const string LastMonth = "LastMonth";
		public const string Last12Months = "Last12Months";
		public const string CurrentQuarter = "CurrentQuarter";
		public const string CurrentCalYear = "CurrentCalYear";
		public const string CurrentFinYear = "CurrentFinYear";
	}

	// TO-DO: Remove temporary EmploymentCodes during implementation of AC-275100: PX.Payroll 2b: Move Reporting Type information to the App
	public static class EmploymentCodes
	{
		public const string PlacementAgencyWorker = "11";
		public const string TaxiDrivers = "12";
		public const string Barbers = "13";
		public const string WithdrawalFromPrescribedSalary = "14";
		public const string SeasonalAgricultural = "15";
		public const string DetachedEmployee = "16";
		public const string Fishers = "17";
	}

	// TO-DO: Remove temporary ReportingCodes during implementation of AC-275100: PX.Payroll 2b: Move Reporting Type information to the App
	public static class ReportingCodesForT4OtherSection
	{
		/*
		 * The following codes are used for the T4 slip only. They are not used for the RL-1 slip.
		 *	Box30	Board and lodging
		 *	Box32	Travel in a prescribed zone
		 *	Box34	Personal use of employer's automobile or motor vehicle
		 *	Box36	Interest-free and low-interest loans
		 *	Box38	Security options benefits
		 *	Box40	Other taxable allowances and benefits
		 *	Box42	Employment commissions
		 *	Box43	Canadian Armed Forces personnel and police deduction
		 *	Box57	Employment income – March 15 to May 9
		 *	Box58	Employment income – May 10 to July 4
		 *	Box59	Employment income – July 5 to August 29
		 *	Box60	Employment income – August 30 to September 26
		 */

		public const string BoardAndLodging = "Box30";
		public const string SpecialWorkSite = "Box31";
		public const string TravelInPrescribedZone = "Box32";
		public const string PersonalUseOfVehicle = "Box34";
		public const string LowInterestLoans = "Box36";
		public const string SecurityOptionsBenefits = "Box38";
		public const string OtherTaxableAllowances = "Box40";
		public const string EmploymentCommissions = "Box42";
		public const string CanadianArmedForcesPersonnelAndPoliceDeduction = "Box43";
	}

	public static class DefaultEFTRemittanceDetails
	{
		public const string OriginatorLongName = "1";
		public const string OriginatorShortName = "2";
		public const string InstitutionalIdentificationNumberBankForReturns = "3";
		public const string InstitutionalIdentificationNumberBranchForReturns = "4";
		public const string AccountNumberForReturns = "5";
		public const string OriginatorID = "6";
		public const string OriginatingDirectClearerUserID = "6";
		public const string DestinationDataCenter = "7";
		public const string CompressToZIPFormat = "8";
	}

	public static class FileExtensions
	{
		public const string TXT = ".txt";
		public const string ZIP = ".zip";
	}

	// https://www.canada.ca/en/employment-social-development/programs/ei/ei-list/ei-roe/user-requirements/appendix-d.html
	public static class ROEConstants
	{
		public const int HoursInYear = 8904; // (53 WEEKS X 7 DAYS) X 24 HOURS
		public const decimal MaxInsurableEarningsAmount = 9999999.99m;
	}

	public static class PhoneNumberConstants
	{
		public const char NorthAmericanCountryCode = '1';
	}
}
