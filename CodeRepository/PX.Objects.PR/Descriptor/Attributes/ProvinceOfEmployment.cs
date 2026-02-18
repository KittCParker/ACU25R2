using PX.Data;

namespace PX.Objects.PR
{
	public class ProvinceOfEmployment
	{
		public class ListAttribute : PXStringListAttribute
		{
			public ListAttribute()
				: base(
				new string[] { Alberta, BritishColumbia, Manitoba, NewBrunswick, NewfoundlandAndLabrador, NorthwestTerritories, NovaScotia, Nunavut, Ontario, PrinceEdwardIsland, Quebec, Saskatchewan, Yukon },
				new string[] { Messages.Alberta, Messages.BritishColumbia, Messages.Manitoba, Messages.NewBrunswick, Messages.NewfoundlandAndLabrador,
					Messages.NorthwestTerritories, Messages.NovaScotia, Messages.Nunavut, Messages.Ontario, Messages.PrinceEdwardIsland, Messages.Quebec, Messages.Saskatchewan, Messages.Yukon })
			{ }
		}

		public class alberta : PX.Data.BQL.BqlString.Constant<alberta>
		{
			public alberta() : base(Alberta) { }
		}

		public class britishColumbia : PX.Data.BQL.BqlString.Constant<britishColumbia>
		{
			public britishColumbia() : base(BritishColumbia) { }
		}

		public class manitoba : PX.Data.BQL.BqlString.Constant<manitoba>
		{
			public manitoba() : base(Manitoba) { }
		}

		public class newBrunswick : PX.Data.BQL.BqlString.Constant<newBrunswick>
		{
			public newBrunswick() : base(NewBrunswick) { }
		}

		public class newfoundlandAndLabrador : PX.Data.BQL.BqlString.Constant<newfoundlandAndLabrador>
		{
			public newfoundlandAndLabrador() : base(NewfoundlandAndLabrador) { }
		}

		public class northwestTerritories : PX.Data.BQL.BqlString.Constant<northwestTerritories>
		{
			public northwestTerritories() : base(NorthwestTerritories) { }
		}

		public class novaScotia : PX.Data.BQL.BqlString.Constant<novaScotia>
		{
			public novaScotia() : base(NovaScotia) { }
		}

		public class nunavut : PX.Data.BQL.BqlString.Constant<nunavut>
		{
			public nunavut() : base(Nunavut) { }
		}

		public class ontario : PX.Data.BQL.BqlString.Constant<ontario>
		{
			public ontario() : base(Ontario) { }
		}

		public class princeEdwardIsland : PX.Data.BQL.BqlString.Constant<princeEdwardIsland>
		{
			public princeEdwardIsland() : base(PrinceEdwardIsland) { }
		}

		public class quebec : PX.Data.BQL.BqlString.Constant<quebec>
		{
			public quebec() : base(Quebec) { }
		}

		public class saskatchewan : PX.Data.BQL.BqlString.Constant<saskatchewan>
		{
			public saskatchewan() : base(Saskatchewan) { }
		}

		public class yukon : PX.Data.BQL.BqlString.Constant<yukon>
		{
			public yukon() : base(Yukon) { }
		}

		public const string Alberta = "AB";
		public const string BritishColumbia = "BC";
		public const string Manitoba = "MB";
		public const string NewBrunswick = "NB";
		public const string NewfoundlandAndLabrador = "NL";
		public const string NorthwestTerritories = "NT";
		public const string NovaScotia = "NS";
		public const string Nunavut = "NU";
		public const string Ontario = "ON";
		public const string PrinceEdwardIsland = "PE";
		public const string Quebec = "QC";
		public const string Saskatchewan = "SK";
		public const string Yukon = "YT";
	}
}
