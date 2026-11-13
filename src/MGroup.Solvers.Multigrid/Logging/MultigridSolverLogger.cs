namespace MGroup.Solvers.Multigrid.Logging
{
	using System;
	using System.Collections.Generic;
	using System.Diagnostics;
	using System.Text;

	using MGroup.Solvers.Logging;

	public class MultigridSolverLogger : SolverLogger, IMultigridSolverLogger
	{
		protected readonly List<MultigridOperatorHierarchyLog> operatorHierarchies = new();

		public MultigridSolverLogger(string solverName)
			: base(solverName)
		{
		}

		public void ExecuteAndTime(string taskName, Action operation)
		{
			var watch = new Stopwatch();
			watch.Start();
			operation();
			watch.Stop();
			LogTaskDuration(taskName, watch.ElapsedMilliseconds);
		}

		public MultigridOperatorHierarchyLog GetOperatorHierarchy(int analysisStep) => operatorHierarchies[analysisStep];


		public void LogOperatorHierarchy(MultigridOperatorHierarchyLog hierarchyLog) => operatorHierarchies.Add(hierarchyLog);
	}
}
