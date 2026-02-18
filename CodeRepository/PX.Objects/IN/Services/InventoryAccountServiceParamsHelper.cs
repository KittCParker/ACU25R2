using PX.Objects.PM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static PX.Web.UI.SharedColumnSettings;

namespace PX.Objects.IN.Services
{
	public static class InventoryAccountServiceHelper
	{
		public static InventoryAccountServiceParams Params(InventoryItem item, INSite site, INPostClass postclass)
			=> Params(item, site, postclass, null, null);

		public static InventoryAccountServiceParams Params(InventoryItem item, INSite site, INPostClass postclass, INTran tran)
			=> Params(item, site, postclass, tran, null, null);

		public static InventoryAccountServiceParams Params(InventoryItem item, INSite site, INPostClass postclass, IProjectAccountsSource project, IProjectTaskAccountsSource task)
			=> Params(item, site, postclass, null, project, task);

		public static InventoryAccountServiceParams Params(InventoryItem item, INSite site, INPostClass postclass, INTran tran, IProjectAccountsSource project, IProjectTaskAccountsSource task)
			=> new InventoryAccountServiceParams(item, site, postclass, tran, project, task, false);

		public static InventoryAccountServiceParams Params(InventoryItem item, INSite site, INPostClass postclass, INTran tran, IProjectAccountsSource project, IProjectTaskAccountsSource task, bool useTransaction)
			=> new InventoryAccountServiceParams(item, site, postclass, tran, project, task, useTransaction);
	}
}
