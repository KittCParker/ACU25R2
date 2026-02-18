using System;
using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.PM;

namespace PX.Objects.IN.Services
{
	public class InventoryAccountService : IInventoryAccountService
	{
		[Obsolete(PX.Objects.Common.Messages.ItemIsObsoleteAndWillBeRemoved2025R1)]
		public virtual int? GetAcctID<Field>(PXGraph graph, string AcctDefault, InventoryItem item, INSite site, INPostClass postclass)
			 where Field : IBqlField
			=> GetAcctID<Field>(graph, AcctDefault, InventoryAccountServiceHelper.Params(item, site, postclass));

		public virtual int? GetAcctID<Field>(PXGraph graph, string AcctDefault, InventoryAccountServiceParams @params)
		   where Field : IBqlField
		{
			AcctDefault = UseDifferentDefaultIfProjectIsNonProjOrNull<Field>(AcctDefault, @params.Postclass, @params.Project, @params.Task);

			switch (AcctDefault)
            {
                case INAcctSubDefault.MaskItem:
                default:
                    {
                        PXCache cache = graph.Caches[typeof(InventoryItem)];
                        try
                        {
                            return (int)cache.GetValue<Field>(@params.Item);
                        }
                        catch (NullReferenceException)
                        {
                            object keyval = cache.GetStateExt<InventoryItem.inventoryCD>(@params.Item);
                            if (@params.Item.StkItem == true)
                            {
                                throw new PXMaskArgumentException(Messages.MaskItem, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
                            }

							var fieldDesr = GetSubstFieldDesr<Field>(graph.Caches[typeof(NonStockItem)]);
							throw new PXMaskArgumentException(Messages.MaskItem, fieldDesr, keyval);
                        }
                    }
                case INAcctSubDefault.MaskSite:
                    {
                        PXCache cache = graph.Caches[typeof(INSite)];
                        try
                        {
                            return (int)cache.GetValue<Field>(@params.Site);
                        }
                        catch (NullReferenceException)
                        {
                            object keyval = cache.GetStateExt<INSite.siteCD>(@params.Site);
                            throw new PXMaskArgumentException(Messages.MaskSite, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
                        }
                    }
                case INAcctSubDefault.MaskClass:
                    {
                        PXCache cache = graph.Caches[typeof(INPostClass)];
                        try
                        {
                            return (int)cache.GetValue<Field>(@params.Postclass);
                        }
                        catch (NullReferenceException)
                        {
                            object keyval = cache.GetStateExt<INPostClass.postClassID>(@params.Postclass);
                            throw new PXMaskArgumentException(Messages.MaskClass, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
                        }
                    }
				case INAcctSubDefault.MaskProject:
					{
						PXCache cache = graph.Caches[typeof(PMProject)];
						try
						{
							if (typeof(Field) == typeof(INPostClass.salesAcctID))
							{
								return (int)@params.Project.DefaultSalesAccountID;
							}

							if (typeof(Field) == typeof(INPostClass.cOGSAcctID))
							{
								return (int)@params.Project.DefaultExpenseAccountID;
							}

							throw new NullReferenceException();
						}
						catch (NullReferenceException)
						{
							object keyval = cache.GetStateExt<PMProject.contractID>(@params.Project);
							throw new PXMaskArgumentException(Messages.MaskProject, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
						}

					}
				case INAcctSubDefault.MaskTask:
					{
						PXCache cache = graph.Caches[typeof(PMTask)];
						try
						{
							if (typeof(Field) == typeof(INPostClass.salesAcctID))
							{
								return (int)@params.Task.DefaultSalesAccountID;
							}

							if (typeof(Field) == typeof(INPostClass.cOGSAcctID))
							{
								return (int)@params.Task.DefaultExpenseAccountID;
							}

							throw new NullReferenceException();
						}
						catch (NullReferenceException)
						{
							object keyval = cache.GetStateExt<PMTask.taskID>(@params.Task);
							throw new PXMaskArgumentException(Messages.MaskTask, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
						}
					}
			}
        }

		private static string UseDifferentDefaultIfProjectIsNonProjOrNull<Field>(string AcctDefault, INPostClass postclass, IProjectAccountsSource project, IProjectTaskAccountsSource task) where Field : IBqlField
		{
			int? projectAccountID = project?.DefaultExpenseAccountID;
			int? taskAccountID = task?.DefaultExpenseAccountID;

			if (AcctDefault == INAcctSubDefault.MaskProject && (project?.ProjectID == GetNonProjectCode() || project == null || projectAccountID == null))
			{
				AcctDefault = INAcctSubDefault.MaskClass;
			}

			if (AcctDefault == INAcctSubDefault.MaskTask && (project?.ProjectID == GetNonProjectCode() || project == null || task == null || taskAccountID == null))
			{
				AcctDefault = INAcctSubDefault.MaskClass;
			}

			return AcctDefault;
		}

		public virtual string GetSubstFieldDesr<Field>(PXCache cache)
           where Field : IBqlField
        {
            if (typeof(Field) == typeof(INPostClass.invtAcctID))
            {
                return PXUIFieldAttribute.GetDisplayName<NonStockItem.invtAcctID>(cache);
            }
            if (typeof(Field) == typeof(INPostClass.cOGSAcctID))
            {
                return PXUIFieldAttribute.GetDisplayName<NonStockItem.cOGSAcctID>(cache);
            }
            return PXUIFieldAttribute.GetDisplayName<Field>(cache);
        }

		[Obsolete(PX.Objects.Common.Messages.ItemIsObsoleteAndWillBeRemoved2025R1)]
		public virtual int? GetSubID<Field>(PXGraph graph, string AcctDefault, string SubMask, InventoryItem item, INSite site, INPostClass postclass, INTran tran)
		   where Field : IBqlField
			=> GetSubID<Field>(graph, AcctDefault, SubMask, InventoryAccountServiceHelper.Params(item, site, postclass, tran));
		public virtual int? GetSubID<Field>(PXGraph graph, string AcctDefault, string SubMask, InventoryAccountServiceParams @params)
		   where Field : IBqlField
		{
			if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.UseTransaction && @params.Postclass.COGSSubFromSales == true)
            {
                PXCache cache = graph.Caches[typeof(INTran)];

                object tran_SubID = cache.GetValueExt<INTran.subID>(@params.INTran);
                object value = (tran_SubID is PXFieldState) ? ((PXFieldState)tran_SubID).Value : tran_SubID;

                cache.RaiseFieldUpdating<Field>(@params.INTran, ref value);
                return (int?)value;
            }
            else
            {
                int? item_SubID = null;
                int? site_SubID = null;
                int? class_SubID = null;
				int? project_SubID = null;
				int? projectTask_SubID = null;

				if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales == true)
                {
                    item_SubID = (int?)graph.Caches[typeof(InventoryItem)].GetValue<InventoryItem.salesSubID>(@params.Item);
                    site_SubID = (int?)graph.Caches[typeof(INSite)].GetValue<INSite.salesSubID>(@params.Site);
                    class_SubID = (int?)graph.Caches[typeof(INPostClass)].GetValue<INPostClass.salesSubID>(@params.Postclass);
                }
                else
                {
                    item_SubID = (int?)graph.Caches[typeof(InventoryItem)].GetValue<Field>(@params.Item);
                    site_SubID = (int?)graph.Caches[typeof(INSite)].GetValue<Field>(@params.Site);
                    class_SubID = (int?)graph.Caches[typeof(INPostClass)].GetValue<Field>(@params.Postclass);
                }

				GetProjectAndTaskSub<Field>(graph, ref SubMask, @params, class_SubID, out project_SubID, out projectTask_SubID);

				object value = null;

                try
                {
                    if (@params.Item.StkItem == true && typeof(Field) == typeof(INPostClass.invtSubID))
                        value = SubAccountMaskAttribute.MakeSub<INPostClass.invtSubMask>(graph, SubMask, @params.Item.StkItem, new object[] { item_SubID, site_SubID, class_SubID }, new Type[] { typeof(InventoryItem.invtSubID), typeof(INSite.invtSubID), typeof(INPostClass.invtSubID) });
                    if (@params.Item.StkItem != true && typeof(Field) == typeof(INPostClass.invtSubID))
                        value = SubAccountMaskAttribute.MakeSub<INPostClass.invtSubMask>(graph, SubMask, @params.Item.StkItem, new object[] { item_SubID, site_SubID, class_SubID }, new Type[] { typeof(NonStockItem.invtSubID), typeof(INSite.invtSubID), typeof(INPostClass.invtSubID) });
					if (@params.Item.StkItem == true && typeof(Field) == typeof(INPostClass.cOGSSubID))
						value = SalesCOGSSubAccountMaskAttribute.MakeSub<INPostClass.cOGSSubMask>(graph, SubMask, @params.Item.StkItem, new object[] { item_SubID, site_SubID, class_SubID, project_SubID, projectTask_SubID }, new Type[] { typeof(InventoryItem.cOGSSubID), typeof(INSite.cOGSSubID), typeof(INPostClass.cOGSSubID), typeof(PMProject.defaultExpenseSubID), typeof(PMTask.defaultExpenseSubID) });
					if (@params.Item.StkItem != true && typeof(Field) == typeof(INPostClass.cOGSSubID))
						value = SalesCOGSSubAccountMaskAttribute.MakeSub<INPostClass.cOGSSubMask>(graph, SubMask, @params.Item.StkItem, new object[] { item_SubID, site_SubID, class_SubID, project_SubID, projectTask_SubID }, new Type[] { typeof(NonStockItem.cOGSSubID), typeof(INSite.cOGSSubID), typeof(INPostClass.cOGSSubID), typeof(PMProject.defaultExpenseSubID), typeof(PMTask.defaultExpenseSubID) });
					if (typeof(Field) == typeof(INPostClass.salesSubID))
						value = SalesCOGSSubAccountMaskAttribute.MakeSub<INPostClass.salesSubMask>(graph, SubMask, new object[] { item_SubID, site_SubID, class_SubID, project_SubID, projectTask_SubID }, new Type[] { typeof(InventoryItem.salesSubID), typeof(INSite.salesSubID), typeof(INPostClass.salesSubID), typeof(PMProject.defaultExpenseSubID), typeof(PMTask.defaultExpenseSubID) });
                    if (typeof(Field) == typeof(INPostClass.stdCstVarSubID))
                        value = SubAccountMaskAttribute.MakeSub<INPostClass.stdCstVarSubMask>(graph, SubMask, new object[] { item_SubID, site_SubID, class_SubID }, new Type[] { typeof(InventoryItem.stdCstVarSubID), typeof(INSite.stdCstVarSubID), typeof(INPostClass.stdCstVarSubID) });
                    if (typeof(Field) == typeof(INPostClass.stdCstRevSubID))
                        value = SubAccountMaskAttribute.MakeSub<INPostClass.stdCstRevSubMask>(graph, SubMask, new object[] { item_SubID, site_SubID, class_SubID }, new Type[] { typeof(InventoryItem.stdCstRevSubID), typeof(INSite.stdCstRevSubID), typeof(INPostClass.stdCstRevSubID) });
                    if (typeof(Field) == typeof(INPostClass.pOAccrualSubID))
                        throw new NotImplementedException();
                    if (typeof(Field) == typeof(INPostClass.pPVSubID))
                        value = SubAccountMaskAttribute.MakeSub<INPostClass.pPVSubMask>(graph, SubMask, new object[] { item_SubID, site_SubID, class_SubID }, new Type[] { typeof(InventoryItem.pPVSubID), typeof(INSite.pPVSubID), typeof(INPostClass.pPVSubID) });
                    if (typeof(Field) == typeof(INPostClass.lCVarianceSubID))
                        value = SubAccountMaskAttribute.MakeSub<INPostClass.lCVarianceSubMask>(graph, SubMask, new object[] { item_SubID, site_SubID, class_SubID }, new Type[] { typeof(InventoryItem.lCVarianceSubID), typeof(INSite.lCVarianceSubID), typeof(INPostClass.lCVarianceSubID) });
                }
                catch (PXMaskArgumentException ex)
                {
                    object keyval;
                    switch (ex.SourceIdx)
                    {
                        case 0:
                        default:
                            keyval = graph.Caches[typeof(InventoryItem)].GetStateExt<InventoryItem.inventoryCD>(@params.Item);
                            break;
                        case 1:
                            keyval = graph.Caches[typeof(INSite)].GetStateExt<INSite.siteCD>(@params.Site);
                            break;
                        case 2:
                            keyval = graph.Caches[typeof(INPostClass)].GetStateExt<INPostClass.postClassID>(@params.Postclass);
                            break;
						case 3:
							keyval = graph.Caches[typeof(PMProject)].GetStateExt<PMProject.contractCD>(@params.Project);
							break;
						case 4:
							keyval = graph.Caches[typeof(PMTask)].GetStateExt<PMTask.taskCD>(@params.Task);
							break;
					}
                    throw new PXMaskArgumentException(ex, keyval);
                }

                switch (AcctDefault)
                {
                    case INAcctSubDefault.MaskItem:
                    default:
                        RaiseFieldUpdating<Field>(graph.Caches[typeof(InventoryItem)], @params.Item, ref value);
                        break;
                    case INAcctSubDefault.MaskSite:
                        RaiseFieldUpdating<Field>(graph.Caches[typeof(INSite)], @params.Site, ref value);
                        break;
                    case INAcctSubDefault.MaskClass:
                        RaiseFieldUpdating<Field>(graph.Caches[typeof(INPostClass)], @params.Postclass, ref value);
						break;
					case INAcctSubDefault.MaskProject:
						if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales == true || typeof(Field) == typeof(INPostClass.salesSubID))
						{
							RaiseFieldUpdating<PMProject.defaultSalesSubID>(graph.Caches[typeof(PMProject)], @params.Project, ref value);
						}
						if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales != true)
						{
							RaiseFieldUpdating<PMProject.defaultExpenseSubID>(graph.Caches[typeof(PMProject)], @params.Project, ref value);
						}
						break;
					case INAcctSubDefault.MaskTask:
						if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales == true || typeof(Field) == typeof(INPostClass.salesSubID))
						{
							RaiseFieldUpdating<PMTask.defaultSalesSubID>(graph.Caches[typeof(PMTask)], @params.Task, ref value);
						}

						if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales != true)
						{
							RaiseFieldUpdating<PMTask.defaultExpenseSubID>(graph.Caches[typeof(PMTask)], @params.Task, ref value);
						}
						break;
                }
                return (int?)value;
            }
        }

		private static void GetProjectAndTaskSub<Field>(PXGraph graph, ref string SubMask, InventoryAccountServiceParams @params, int? class_SubID, out int? project_SubID, out int? projectTask_SubID) where Field : IBqlField
		{
			project_SubID = null;
			projectTask_SubID = null;

			if (!ProjectsEnabled() && SubMask != null)
			{
				SubMask = SubMask.Replace(INAcctSubDefault.MaskProject, INAcctSubDefault.MaskClass).Replace(INAcctSubDefault.MaskTask, INAcctSubDefault.MaskClass);
			}

			if (!ProjectsEnabled() || @params.Project?.ProjectID == GetNonProjectCode() || @params.Project == null)
			{
				project_SubID = class_SubID;
			}
			else
			{
				if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales == true || typeof(Field) == typeof(INPostClass.salesSubID))
				{
					project_SubID = @params.Project?.DefaultSalesSubID ?? class_SubID;
				}

				if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales != true)
				{
					project_SubID = @params.Project?.DefaultExpenseSubID ?? class_SubID;
				}
			}

			if (!PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>() || @params.Project?.ProjectID == GetNonProjectCode() || @params.Project == null || @params.Task == null)
			{
				projectTask_SubID = class_SubID;
			}
			else
			{
				if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales == true || typeof(Field) == typeof(INPostClass.salesSubID))
				{
					projectTask_SubID = @params.Task.DefaultSalesSubID ?? class_SubID;
				}

				if (typeof(Field) == typeof(INPostClass.cOGSSubID) && @params.Postclass.COGSSubFromSales != true)
				{
					projectTask_SubID = @params.Task.DefaultExpenseSubID ?? class_SubID;
				}
			}
		}

		private static bool ProjectsEnabled() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
		private static int? GetNonProjectCode() => PX.Objects.PM.ProjectDefaultAttribute.NonProject();

		public static void RaiseFieldUpdating<Field>(PXCache cache, object item, ref object value)
           where Field : IBqlField
        {
            try
            {
                cache.RaiseFieldUpdating<Field>(item, ref value);
            }
            catch (PXSetPropertyException ex)
            {
                string fieldname = typeof(Field).Name;
                string itemname = PXUIFieldAttribute.GetItemName(cache);
                string dispname = PXUIFieldAttribute.GetDisplayName(cache, fieldname);
                string errortext = ex.Message;

                if (dispname != null && fieldname != dispname)
                {
                    int fid = errortext.IndexOf(fieldname, StringComparison.OrdinalIgnoreCase);
                    if (fid >= 0)
                    {
                        errortext = errortext.Remove(fid, fieldname.Length).Insert(fid, dispname);
                    }
                }
                else
                {
                    dispname = fieldname;
                }

                dispname = string.Format("{0} {1}", itemname, dispname);

                throw new PXSetPropertyException(ErrorMessages.ValueDoesntExist, dispname, value);
            }
        }

        public virtual int? GetPOAccrualAcctID<Field>(PXGraph graph, string AcctDefault, InventoryItem item, INSite site, INPostClass postclass, Vendor vendor)
            where Field : IBqlField
        {
            switch (AcctDefault)
            {
                case INAcctSubDefault.MaskItem:
                default:
                    {
                        PXCache cache = graph.Caches[typeof(InventoryItem)];
                        try
                        {
                            return (int?)cache.GetValue<Field>(item);
                        }
                        catch (NullReferenceException)
                        {
                            object keyval = cache.GetStateExt<InventoryItem.inventoryCD>(item);
                            throw new PXMaskArgumentException(Messages.MaskItem, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
                        }
                    }
                case INAcctSubDefault.MaskSite:
                    {
                        PXCache cache = graph.Caches[typeof(INSite)];
                        try
                        {
                            return (int?)cache.GetValue<Field>(site);
                        }
                        catch (NullReferenceException)
                        {
                            object keyval = cache.GetStateExt<INSite.siteCD>(site);
                            throw new PXMaskArgumentException(Messages.MaskSite, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
                        }
                    }
                case INAcctSubDefault.MaskClass:
                    {
                        PXCache cache = graph.Caches[typeof(INPostClass)];
                        try
                        {
                            return (int?)cache.GetValue<Field>(postclass);
                        }
                        catch (NullReferenceException)
                        {
                            object keyval = cache.GetStateExt<INPostClass.postClassID>(postclass);
                            throw new PXMaskArgumentException(Messages.MaskClass, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
                        }
                    }
                case INAcctSubDefault.MaskVendor:
                    {
                        PXCache cache = graph.Caches[typeof(Vendor)];
                        try
                        {
                            return (int?)cache.GetValue<Field>(vendor);
                        }
                        catch (NullReferenceException)
                        {
                            object keyval = cache.GetStateExt<Vendor.bAccountID>(vendor);
                            throw new PXMaskArgumentException(Messages.MaskVendor, PXUIFieldAttribute.GetDisplayName<Field>(cache), keyval);
                        }
                    }
            }
        }

        public virtual int? GetPOAccrualSubID<Field>(PXGraph graph, string AcctDefault, string SubMask, InventoryItem item, INSite site, INPostClass postclass, Vendor vendor)
            where Field : IBqlField
        {
            int? item_SubID = (int?)graph.Caches[typeof(InventoryItem)].GetValue<Field>(item);
            int? site_SubID = (int?)graph.Caches[typeof(INSite)].GetValue<Field>(site);
            int? class_SubID = (int?)graph.Caches[typeof(INPostClass)].GetValue<Field>(postclass);
            int? vendor_SubID = (int?)graph.Caches[typeof(Vendor)].GetValue<Field>(vendor);

            object value = null;

            try
            {
                value = POAccrualSubAccountMaskAttribute.MakeSub<INPostClass.pOAccrualSubMask>(graph, SubMask, new object[] { item_SubID, site_SubID, class_SubID, vendor_SubID }, new Type[] { typeof(InventoryItem.pOAccrualSubID), typeof(INSite.pOAccrualSubID), typeof(INPostClass.pOAccrualSubID), typeof(Vendor.pOAccrualSubID) });
            }
            catch (PXMaskArgumentException ex)
            {
                object keyval;
                switch (ex.SourceIdx)
                {
                    case 0:
                    default:
                        keyval = graph.Caches[typeof(InventoryItem)].GetStateExt<InventoryItem.inventoryCD>(item);
                        break;
                    case 1:
                        keyval = graph.Caches[typeof(INSite)].GetStateExt<INSite.siteCD>(site);
                        break;
                    case 2:
                        keyval = graph.Caches[typeof(INPostClass)].GetStateExt<INPostClass.postClassID>(postclass);
                        break;
                    case 3:
                        keyval = graph.Caches[typeof(Vendor)].GetStateExt<Vendor.bAccountID>(vendor);
                        break;
                }
                throw new PXMaskArgumentException(ex, keyval);
            }

            switch (AcctDefault)
            {
                case INAcctSubDefault.MaskItem:
                default:
                    RaiseFieldUpdating<Field>(graph.Caches[typeof(InventoryItem)], item, ref value);
                    break;
                case INAcctSubDefault.MaskSite:
                    RaiseFieldUpdating<Field>(graph.Caches[typeof(INSite)], site, ref value);
                    break;
                case INAcctSubDefault.MaskClass:
                    RaiseFieldUpdating<Field>(graph.Caches[typeof(INPostClass)], postclass, ref value);
                    break;
                case INAcctSubDefault.MaskVendor:
                    RaiseFieldUpdating<Field>(graph.Caches[typeof(Vendor)], vendor, ref value);
                    break;
            }
            return (int?)value;
        }
    }


	[PXHidden]
	public class NonStockItem : PXBqlTable, IBqlTable
	{
		#region InvtAcctID
		public abstract class invtAcctID : PX.Data.BQL.BqlInt.Field<invtAcctID> { }
		protected Int32? _InvtAcctID;
		[PXInt]
		[PXUIField(DisplayName = "Expense Accrual Account")]
		public virtual Int32? InvtAcctID
		{
			get
			{
				return this._InvtAcctID;
			}
			set
			{
				this._InvtAcctID = value;
			}
		}
		#endregion
		#region InvtSubID
		public abstract class invtSubID : PX.Data.BQL.BqlInt.Field<invtSubID> { }
		protected Int32? _InvtSubID;
		[PXInt]
		[PXUIField(DisplayName = "Expense Accrual Sub.")]
		public virtual Int32? InvtSubID
		{
			get
			{
				return this._InvtSubID;
			}
			set
			{
				this._InvtSubID = value;
			}
		}
		#endregion
		#region COGSAcctID
		public abstract class cOGSAcctID : PX.Data.BQL.BqlInt.Field<cOGSAcctID> { }
		protected Int32? _COGSAcctID;
		[PXInt]
		[PXUIField(DisplayName = "Expense Account")]
		public virtual Int32? COGSAcctID
		{
			get
			{
				return this._COGSAcctID;
			}
			set
			{
				this._COGSAcctID = value;
			}
		}
		#endregion
		#region COGSSubID
		public abstract class cOGSSubID : PX.Data.BQL.BqlInt.Field<cOGSSubID> { }
		protected Int32? _COGSSubID;
		[PXInt]
		[PXUIField(DisplayName = "Expense Sub.")]
		public virtual Int32? COGSSubID
		{
			get
			{
				return this._COGSSubID;
			}
			set
			{
				this._COGSSubID = value;
			}
		}
		#endregion
	}
}
