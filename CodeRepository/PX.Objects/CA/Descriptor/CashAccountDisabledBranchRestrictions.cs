using PX.Data;
using PX.Objects.GL;
using System;
using System.Collections.Generic;
using PX.Common;

namespace PX.Objects.CA
{
	[PXInternalUseOnly]
	class CashAccountDisabledBranchRestrictions : CashAccountAttribute
	{
		public CashAccountDisabledBranchRestrictions() : base(suppressActiveVerification: false, filterBranch: false)
		{

		}

		public CashAccountDisabledBranchRestrictions(Type branchID, Type search) : base(suppressActiveVerification: false, filterBranch: false, branchID, search)
		{
			
		}

		protected override List<Type> GetFilterConditionsList(Type branchID, bool? filterBranch)
		{
			return new List<Type>() { typeof(Where<,>), typeof(CashAccount.branchID), typeof(IsNotNull) };
		}
	}
}
