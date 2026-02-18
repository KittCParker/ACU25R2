using PX.Data;

namespace PX.Objects.GL.Consolidation
{
	public class ConsolAccountMaint : PXGraph<ConsolAccountMaint>
	{
		public PXSavePerRow<GLConsolAccount, GLConsolAccount.accountCD> Save;
		public PXCancel<GLConsolAccount> Cancel;
		[PXImport(typeof(GLConsolAccount))]
		[PXFilterable]
		public PXSelect<GLConsolAccount, Where<True, Equal<True>>, OrderBy<Asc<GLConsolAccount.accountCD>>> AccountRecords;

		public PXSelect<Account, Where<Account.gLConsolAccountCD, Equal<Required<Account.gLConsolAccountCD>>>> Accounts;

		public ConsolAccountMaint()
		{
		}

		protected virtual void GLConsolAccount_RowDeleted(PXCache sender, PXRowDeletedEventArgs e)
		{
			GLConsolAccount consol = (GLConsolAccount)e.Row;
			foreach (Account acct in Accounts.Select(consol.AccountCD))
			{
				acct.GLConsolAccountCD = null;
				Accounts.Update(acct);
			}
		}
	}
}
