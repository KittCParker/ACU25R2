using PX.Data.BQL;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL.Attributes;
using PX.Objects.Localizations.CA.Messages;
using System;
using PX.Objects.GL.FinPeriods.TableDefinition;

namespace PX.Objects.Localizations.CA
{
	[Serializable]
	[PXHidden]
	public class T4ASlipFilter : PXBqlTable, IBqlTable
	{
		#region ActionType
		public abstract class actionType : BqlType<IBqlInt, int>.Field<actionType>
		{
			public const int Print = 0;
			public class print : BqlInt.Constant<print>
			{
				public print() :
					base(Print)
				{ }
			}

			public const int Email = 1;
			public class email : BqlInt.Constant<email>
			{
				public email() :
					base(Email)
				{ }
			}
		}
		[PXInt()]
		[PXIntList(new int[] { actionType.Print, actionType.Email }, new string[] { "Print T4A Slips", "Email T4A Slips" })]
		[PXDefault(actionType.Print, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Action", Required = true)]
		public virtual int? ActionType
		{
			get;
			set;
		}
		#endregion

		#region OrgBAccountID
		public abstract class orgBAccountID : BqlInt.Field<orgBAccountID> { }
		[OrganizationTree(
			typeof(organizationID),
			typeof(branchID),
			onlyActive: true,
			treeDataMember: typeof(CRATaxReportingPayerTreeSelect),
			DisplayName = "Payer", IsDBField = false)]
		public int? OrgBAccountID { get; set; }
		#endregion

		#region OrganizationID
		public abstract class organizationID : BqlInt.Field<organizationID> { }
		public virtual int? OrganizationID
		{
			get;
			set;
		}
		#endregion

		#region BranchID
		public abstract class branchID : BqlInt.Field<branchID> { }
		[PXInt()]
		public virtual int? BranchID { get; set; }
		#endregion

		#region Year
		public abstract class year : BqlString.Field<year> { }
		[PXString(4)]
		[PXUIField(DisplayName = "Calendar Year", Required = true)]
		[T4ASlipYearSelector(typeof(FinYear.year), ValidateValue = false)]
		public virtual string Year
		{
			get;
			set;
		}
		#endregion

		#region ShowAll
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Show All")]
		public virtual Boolean? ShowAll { get; set; }
		public abstract class showAll : PX.Data.BQL.BqlBool.Field<showAll> { }
		#endregion

		#region PrintWithDeviceHub
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Print with DeviceHub")]
		public virtual bool? PrintWithDeviceHub { get; set; }
		public abstract class printWithDeviceHub : PX.Data.BQL.BqlBool.Field<printWithDeviceHub> { }
		#endregion

		#region DefinePrinterManually
		[PXBool]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Define Printer Manually")]
		public virtual bool? DefinePrinterManually { get; set; } = false;
		public abstract class definePrinterManually : PX.Data.BQL.BqlBool.Field<definePrinterManually> { }
		#endregion

		#region PrinterID
		[PX.SM.PXPrinterSelector]
		[PXFormula(typeof(
			Null.When<
				printWithDeviceHub.IsNotEqual<True>.
				Or<definePrinterManually.IsNotEqual<True>>>.
			Else<printerID>))]
		public virtual Guid? PrinterID { get; set; }
		public abstract class printerID : PX.Data.BQL.BqlGuid.Field<printerID> { }
		#endregion

		#region NumberOfCopies
		[PXInt(MinValue = 1)]
		[PXDefault(1, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Number of Copies", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual int? NumberOfCopies { get; set; }
		public abstract class numberOfCopies : PX.Data.BQL.BqlInt.Field<numberOfCopies> { }
		#endregion
	}
}
