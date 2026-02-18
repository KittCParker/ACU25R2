#nullable enable

using PX.Data;
using PX.Data.BQL;
using PX.Objects.GL;

using GLMessages = PX.Objects.GL.Messages;

namespace PX.Objects.PM.DAC
{
	public static class PMTranModules
	{
		public const string AllModules = "**";

		public class allModules : BqlString.Constant<allModules>
		{
			public allModules() : base(AllModules) {}
		}

		public class StringListWithAllAttribute : PXStringListAttribute
		{
			public StringListWithAllAttribute() : base(
				new[]
				{
					AllModules,
					BatchModule.AP,
					BatchModule.AR,
					BatchModule.CA,
					BatchModule.DR,
					BatchModule.GL,
					BatchModule.IN,
					BatchModule.PM,
					BatchModule.PR
				},
				new[]
				{
					Messages.AllModules,
					GLMessages.ModuleAP,
					GLMessages.ModuleAR,
					GLMessages.ModuleCA,
					GLMessages.ModuleDR,
					GLMessages.ModuleGL,
					GLMessages.ModuleIN,
					GLMessages.ModulePM,
					GLMessages.ModulePR
				})
			{
			}
		}
	}
}
