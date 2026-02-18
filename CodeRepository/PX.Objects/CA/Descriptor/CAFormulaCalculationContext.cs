using System;

namespace PX.Objects.CA
{
	public class CAFormulaCalculationContext : IDisposable
	{
		private CABatchEntry graph { get; set; }

		public CAFormulaCalculationContext(CABatchEntry graph)
		{
			this.graph = graph;
			graph.AddendaInfo.AllowSelect = true;
		}
		public void Dispose()
		{
			graph.AddendaInfo.AllowSelect = true;
		}
	}
}
