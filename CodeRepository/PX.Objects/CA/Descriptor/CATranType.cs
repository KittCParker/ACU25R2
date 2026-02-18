using System.Collections.Generic;
using System.Linq;
using PX.Objects.Common;

namespace PX.Objects.CA
{
	public class DepositType : CATranType
	{
		public override IEnumerable<ValueLabelPair> ValueLabelPairs => DepositValueLabelList;
	}

	public class CATranType : ILabelProvider
	{
		protected static readonly ValueLabelList ValueLabelList = new ValueLabelList
		{
			{ CATransferOut,	Messages.CATransferOut},
			{ CATransferIn,		Messages.CATransferIn },
			{ CATransferExp,	Messages.CATransferExp},
			{ CAAdjustment,		Messages.CAAdjustment }
		};

		protected static readonly ValueLabelList DepositValueLabelList = new ValueLabelList
		{
			{ CADeposit,					Messages.CADeposit},
			{ CAVoidDeposit,				Messages.CAVoidDeposit},
		};

		protected static readonly ValueLabelList FullValueLabelList = new ValueLabelList
		{
			ValueLabelList,
			DepositValueLabelList,
			{CACashDropTransaction,     Messages.CADeposit},
			{CACashDropVoidTransaction, Messages.CAVoidDeposit},
			{CATransfer,                Messages.CATransfer }
		};

		protected static readonly ValueLabelList FullValueLabelListUI = new ValueLabelList
		{
			ValueLabelList,
			DepositValueLabelList
		};

		public virtual IEnumerable<ValueLabelPair> ValueLabelPairs => ValueLabelList;

		public IEnumerable<ValueLabelPair> FullValueLabelPairs => FullValueLabelList;

		public IEnumerable<ValueLabelPair> FullValueLabelPairsUI => FullValueLabelListUI;

		public static readonly string[] Values = ValueLabelList.Select(pair => pair.Value).ToArray();
		public static readonly string[] Labels = ValueLabelList.Select(pair => pair.Label).ToArray();

		public class ListAttribute : LabelListAttribute
		{
			public ListAttribute()
				: base(ValueLabelList)
			{ }
		}

		/// <summary>
		/// Selector. Defines a list of possible CADeposit types - namely <br/>
		/// CADeposit and CAVoidDeposit <br/>
		/// <example>
		/// [CATranType.DepositList()]
		/// </example>
		/// </summary>
		public class DepositListAttribute : LabelListAttribute
		{
			public DepositListAttribute()
				: base(DepositValueLabelList)
			{ }
		}

		public const string CATransferOut = "CTO";
		public const string CATransferIn = "CTI";
		public const string CATransferExp = "CTE";
		public const string CATransferRGOL = "CTG";
		public const string CAAdjustment = "CAE";
		////<summary>This tran type was previously used for base currency rounding in the CA Release.</summary>
		public const string CAAdjustmentRGOL = "CAG";
		public const string CADeposit = "CDT";
		public const string CAVoidDeposit = "CVD";
		public const string CACashDropTransaction = "CDX";
		public const string CACashDropVoidTransaction = "CVX";
		public const string CABatch = "CBT";
		public const string CATransfer = "CT%";

		public class cATransferOut : PX.Data.BQL.BqlString.Constant<cATransferOut>
		{
			public cATransferOut() : base(CATransferOut) { }
		}

		public class cATransferIn : PX.Data.BQL.BqlString.Constant<cATransferIn>
		{
			public cATransferIn() : base(CATransferIn) { }
		}

		public class cATransferExp : PX.Data.BQL.BqlString.Constant<cATransferExp>
		{
			public cATransferExp() : base(CATransferExp) { }
		}

		public class cAAdjustment : PX.Data.BQL.BqlString.Constant<cAAdjustment>
		{
			public cAAdjustment() : base(CAAdjustment) { }
		}

		public class cADeposit : PX.Data.BQL.BqlString.Constant<cADeposit>
		{
			public cADeposit() : base(CADeposit) { }
		}

		public class cAVoidDeposit : PX.Data.BQL.BqlString.Constant<cAVoidDeposit>
		{
			public cAVoidDeposit() : base(CAVoidDeposit) { }
		}

		public class cACashDropTransaction : PX.Data.BQL.BqlString.Constant<cACashDropTransaction>
		{
			public cACashDropTransaction() : base(CACashDropTransaction) { }
		}

		public class cACashDropVoidTransaction : PX.Data.BQL.BqlString.Constant<cACashDropVoidTransaction>
		{
			public cACashDropVoidTransaction() : base(CACashDropVoidTransaction) { }
		}

		public class cABatch : PX.Data.BQL.BqlString.Constant<cABatch>
		{
			public cABatch() : base(CABatch) { }
		}

		public class cATransfer : PX.Data.BQL.BqlString.Constant<cATransfer>
		{
			public cATransfer() : base(CATransfer) { }
		}

		public static bool IsTransfer(string tranType)
		{
			return tranType == CATransferOut || tranType == CATransferIn;
		}
	}
}
