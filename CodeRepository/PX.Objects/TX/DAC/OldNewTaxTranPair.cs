using PX.Data;

namespace PX.Objects.TX
{
	static class OldNewTaxTranPair
	{
		public static OldNewTaxTranPair<T> Create<T>(T taxTran) where T : TaxTran, new()
		{
			return new OldNewTaxTranPair<T>(taxTran);
		}
	}

	class OldNewTaxTranPair<T> where T : TaxTran, new()
	{
		public T OldTaxTran { get; }
		public T NewTaxTran { get; private set; }

		public OldNewTaxTranPair(T TaxTran)
		{
			OldTaxTran = TaxTran;
			NewTaxTran = new T { TaxID = TaxTran.TaxID };
		}

		public T InsertCurrentNewTaxTran(PXSelectBase<T> view)
		{
			return NewTaxTran = view.Insert(NewTaxTran);
		}
	}
}
