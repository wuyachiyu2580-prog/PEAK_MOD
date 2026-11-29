using System;
using System.Collections.Generic;
using System.Text;

namespace WhereIsThing;

internal sealed class ScanCoverage
{
	internal sealed class Row
	{
		internal long Skipped;

		internal long Starts;

		internal long Complete;

		internal long Partial;

		internal long Zero;

		internal long Interrupted;

		internal long Queries;

		internal long Initial;

		internal long Fallback;

		internal long Candidates;

		internal long Matches;

		internal long Created;

		internal long Reused;

		internal long Unavailable;

		internal long SubtreeQueries;

		private long hitsAtStart;

		internal bool Open { get; private set; }

		internal void Begin()
		{
			Interrupt();
			Open = true;
			hitsAtStart = Matches;
			Starts++;
		}

		internal void End()
		{
			if (Open)
			{
				Complete++;
				if (Matches == hitsAtStart)
				{
					Zero++;
				}
			}
			else
			{
				Partial++;
			}
			Open = false;
		}

		internal void Interrupt()
		{
			if (Open)
			{
				Interrupted++;
			}
			Open = false;
		}

		internal void Match(LabelOutcome outcome)
		{
			Matches++;
			if (outcome == LabelOutcome.Created)
			{
				Created++;
			}
			if (outcome == LabelOutcome.Reused)
			{
				Reused++;
			}
		}
	}

	private sealed class Group
	{
		internal int Scene;

		internal int Selection;

		internal readonly Dictionary<string, Row> Rows = new Dictionary<string, Row>();
	}

	private const int MaxGroups = 8;

	private readonly List<Group> groups = new List<Group>();

	private Group current;

	private int scene;

	private int selection;

	private long omittedLookups;

	private bool active;

	private static readonly string[] targetNames = Enum.GetNames(typeof(ThingSceneTargetType));

	internal static string Name(ThingSceneTargetType type)
	{
		return targetNames[(int)type];
	}

	internal void Start()
	{
		groups.Clear();
		current = null;
		omittedLookups = 0L;
		active = true;
	}

	internal void SetContext(int newScene, int newSelection)
	{
		if (scene == newScene && selection == newSelection)
		{
			return;
		}
		if (current != null)
		{
			foreach (Row value in current.Rows.Values)
			{
				value.Interrupt();
			}
		}
		scene = newScene;
		selection = newSelection;
		current = null;
	}

	internal Row For(string name)
	{
		if (!active)
		{
			return null;
		}
		if (current == null)
		{
			if (groups.Count == 8)
			{
				omittedLookups++;
				return null;
			}
			current = new Group
			{
				Scene = scene,
				Selection = selection
			};
			groups.Add(current);
		}
		if (!current.Rows.TryGetValue(name, out var value))
		{
			current.Rows.Add(name, value = new Row());
		}
		return value;
	}

	internal Row Begin(string name, bool selected)
	{
		Row row = For(name);
		if (row == null)
		{
			return null;
		}
		if (selected)
		{
			row.Begin();
			return row;
		}
		row.Skipped++;
		return null;
	}

	internal void Finish(StringBuilder output)
	{
		active = false;
		foreach (Group group in groups)
		{
			foreach (KeyValuePair<string, Row> row in group.Rows)
			{
				Row value = row.Value;
				output.AppendLine().Append("ScanCoverage path=").Append(row.Key)
					.Append(" scene=")
					.Append(group.Scene)
					.Append(" selection=")
					.Append(group.Selection)
					.Append(" skipped=")
					.Append(value.Skipped)
					.Append(" starts=")
					.Append(value.Starts)
					.Append(" complete=")
					.Append(value.Complete)
					.Append(" zeroHitPasses=")
					.Append(value.Zero)
					.Append(" partialEnds=")
					.Append(value.Partial)
					.Append(" interrupted=")
					.Append(value.Interrupted)
					.Append(" openAtEnd=")
					.Append(value.Open ? 1 : 0)
					.Append(" queries=")
					.Append(value.Queries)
					.Append(" unavailable=")
					.Append(value.Unavailable)
					.Append(" initialQueries=")
					.Append(value.Initial)
					.Append(" fallbackQueries=")
					.Append(value.Fallback)
					.Append(" candidates=")
					.Append(value.Candidates)
					.Append(" matched=")
					.Append(value.Matches)
					.Append(" created=")
					.Append(value.Created)
					.Append(" reused=")
					.Append(value.Reused);
				if (row.Key == "SporeCloud")
				{
					output.Append(" subtreeQueries=").Append(value.SubtreeQueries);
				}
			}
		}
		output.AppendLine().Append("coverageOmittedLookups=").Append(omittedLookups);
	}
}
