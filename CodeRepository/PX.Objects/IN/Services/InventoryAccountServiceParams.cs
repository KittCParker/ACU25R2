using PX.Data;
using PX.Objects.PM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.IN.Services
{
	public class InventoryAccountServiceParams
	{
		public InventoryAccountServiceParams(InventoryItem item, INSite site, INPostClass postclass, INTran tran, IProjectAccountsSource project, IProjectTaskAccountsSource task, bool useTransaction)
		{
			Item = item;
			Site = site;
			Postclass = postclass;
			INTran = tran;
			Project = project;
			Task = task;
			UseTransaction = useTransaction;
		}

		public InventoryItem Item { get; set; }
		public INSite Site { get; set; }
		public INPostClass Postclass { get; set; }
		public INTran INTran { get; set; }
		public IProjectAccountsSource Project { get; set; }
		public IProjectTaskAccountsSource Task { get; set; }
		public bool UseTransaction { get; set; }

		public InventoryAccountServiceParams UsingTransaction()
		{
			if (UseTransaction)
			{
				return this;
			}
			else
			{
				return new InventoryAccountServiceParams(Item, Site, Postclass, INTran, Project, Task, true);
			}
		}	
			
	}
}
