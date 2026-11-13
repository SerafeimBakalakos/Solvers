namespace MGroup.Solvers.Multigrid.Logging
{
	using System;
	using System.Collections.Generic;
	using System.Text;

	using MGroup.MSolve.Solution;

	public interface IMultigridSolverLogger : ISolverLogger
	{
		void ExecuteAndTime(string taskName, Action operation);

		MultigridOperatorHierarchyLog GetOperatorHierarchy(int analysisStep);


		void LogOperatorHierarchy(MultigridOperatorHierarchyLog hierarchyLog);
	}
}
