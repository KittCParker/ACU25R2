using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using System;

namespace PX.Objects.CA
{
	public sealed class CABankTranFeedSource : PXCacheExtension<CABankTran>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.bankFeedIntegration>();
		}

		public static class FK
		{
			public class BankFeedAccountMappingRow : CA.CABankFeedAccountMapping.PK.ForeignKeyOf<CABankFeedAccountMapping>.By<bankFeedAccountMapID> { }
		}

		#region Source
		public abstract class source : BqlString.Field<source> { }
		[PXUIField(DisplayName = "Source")]
		[CABankFeedType.List]
		[PXDBString(1, IsFixed = true)]
		public string Source { get; set; }
		#endregion

		#region BankFeedAccountMapID
		public abstract class bankFeedAccountMapID : PX.Data.BQL.BqlGuid.Field<bankFeedAccountMapID> { }
		/// <summary>
		/// Indicates that the bank transaction was retrieved from the bank feed account that relates to the bank feed in the multiple mapping mode.
		/// </summary>
		[PXDBGuid]
		[PXUIField(DisplayName = "Bank Feed Account", Enabled = false)]
		[PXSelector(typeof(Search<CABankFeedAccountMapping.bankFeedAccountMapID>),
			typeof(CABankFeedAccountMapping.accountName),
			DescriptionField = typeof(CABankFeedAccountMapping.accountNameMask))]
		public Guid? BankFeedAccountMapID { get; set; }
		#endregion
	}
}
