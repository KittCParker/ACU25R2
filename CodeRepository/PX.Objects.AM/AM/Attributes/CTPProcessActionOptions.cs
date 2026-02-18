using PX.Data;

namespace PX.Objects.AM.Attributes
{
    public class CTPProcessActionOptions
    {
        /// <summary>
        /// Run CTP Process
        /// </summary>
        public const string RunCTP = "R";

        /// <summary>
        /// Accept CTP 
        /// </summary>
        public const string Accept = "A";

        /// <summary>
        /// Reject CTP 
        /// </summary>
        public const string Reject = "X";

		/// <summary>
		/// Undefined "SELECT" option - no processing mode.
		/// </summary>
		public const string Undefined = "U";

        public class ListAttribute : PXStringListAttribute
        {
            public ListAttribute()
                : base(new string[]{ Undefined, RunCTP, Accept, Reject}
                , new string[]{ "<SELECT>", Messages.RunCTP, Messages.Accept, Messages.Reject }) { }
        }

        /// <summary>
        /// Run CTP Process
        /// </summary>
        public class runCTP : PX.Data.BQL.BqlString.Constant<runCTP>
        {
            public runCTP() : base(RunCTP) { ;}
        }

        /// <summary>
        /// Accept CTP
        /// </summary>
        public class accept : PX.Data.BQL.BqlString.Constant<accept>
        {
            public accept() : base(Accept) { ;}
        }

        /// <summary>
        /// Reject CTP
        /// </summary>
        public class reject : PX.Data.BQL.BqlString.Constant<reject>
        {
            public reject() : base(Reject) {; }
        }

		/// <summary>
		/// Undefined "SELECT" option - no processing mode.
		/// </summary>
		public class undefined : PX.Data.BQL.BqlString.Constant<undefined>
		{
			public undefined() : base(Undefined) { }
		}
	}
}
