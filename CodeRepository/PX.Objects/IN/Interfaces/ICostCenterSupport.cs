using PX.Data;
using System;
using System.Collections.Generic;

namespace PX.Objects.IN
{
	public interface ICostCenterSupport<TLine>
		where TLine : class, IItemPlanMaster, IBqlTable, new()
	{
		int SortOrder { get; }

		IEnumerable<Type> GetFieldsDependOn();

		bool IsSpecificCostCenter(TLine line);

		int GetCostCenterID(TLine line);

		INCostCenter GetCostCenter(TLine line);
	}

	public interface IINTranCostCenterSupport : ICostCenterSupport<INTran>
	{		
		bool IsSupported(string inventorySource);
		bool IsSupported(INTran tran);

		string GetInventorySource(INTran tran);
		string GetDestinationInventorySource(INTran tran);

		IEnumerable<Type> GetDestinationFieldsDependOn();

		bool IsDestinationSpecificCostCenter(INTran tran);

		INCostCenter GetDestinationCostCenter(INTran tran);

		void OnInventorySourceChanged(INTran tran, string newInventorySource, bool isExternalCall);
		void OnDestinationInventorySourceChanged(INTran tran, string newInventorySource, bool isExternalCall);

		void ValidateForPersisting(INTran tran);
		void ValidateDestinationForPersisting(INTran tran);
	}
}
