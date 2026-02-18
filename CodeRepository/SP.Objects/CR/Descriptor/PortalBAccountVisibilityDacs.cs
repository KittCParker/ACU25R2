using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PX.Common;
using PX.Data;
using PX.Data.BQL;

namespace SP.Objects.CR.PortalBAccountVisibilityDacs
{
	// readonly
	[PXInternalUseOnly]
	[PXHidden]
	public class BAccount : PXBqlTable, IBqlTable
	{
		[PXDBInt]
		public virtual int? BAccountID { get; set; }
		public abstract class bAccountID : BqlInt.Field<bAccountID> { }

		[PXDBInt]
		public virtual int? ParentBAccountID { get; set; }
		public abstract class parentBAccountID : BqlInt.Field<parentBAccountID> {}

		[PXDBBool]
		public virtual bool? DeletedDatabaseRecord { get; set; }
		public abstract class deletedDatabaseRecord : BqlBool.Field<deletedDatabaseRecord> {}

		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> {}
	}

	// readonly
	[PXInternalUseOnly]
	[PXHidden]
	public class Contact : PXBqlTable, IBqlTable
	{
		[PXDBInt]
		public virtual int? ContactID { get; set; }
		public abstract class contactID : BqlInt.Field<contactID> {}

		[PXDBGuid]
		public virtual Guid? UserID { get; set; }
		public abstract class userID : BqlGuid.Field<userID> {}

		[PXDBInt]
		public virtual int? BAccountID { get; set; }
		public abstract class bAccountID : BqlInt.Field<bAccountID> {}

		[PXDBBool]
		public virtual bool? DeletedDatabaseRecord { get; set; }
		public abstract class deletedDatabaseRecord : BqlBool.Field<deletedDatabaseRecord> {}

		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> {}
	}
}
