using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace WhereIsThing;

internal sealed class PhotonBatchProfiler
{
	private struct Batch
	{
		internal int Frame;

		internal int Processed;

		internal int ViewId;

		internal long Total;

		internal long LongestView;

		internal long LongestStep;

		internal string Kind;

		internal PhotonStep Step;
	}

	private const int Capacity = 32;

	internal const double ThresholdMs = 5.0;

	private const int Steps = 8;

	private static readonly string[] StepNames = Enum.GetNames(typeof(PhotonStep));

	private static readonly string[] DetailNames = Enum.GetNames(typeof(PhotonDetail));

	private readonly Batch[] saved = new Batch[32];

	private readonly long[,] savedTotals = new long[32, 8];

	private readonly long[] totals = new long[8];

	private readonly long[] viewDetails = new long[DetailNames.Length];

	private readonly long[] longestViewDetails = new long[DetailNames.Length];

	private readonly long[,] savedDetails = new long[32, DetailNames.Length];

	private Batch current;

	private int count;

	private int omitted;

	private long start;

	private long last;

	private long viewStart;

	private long longestStep;

	private long detailStart;

	private PhotonStep viewStep;

	private bool inView;

	private static double Milliseconds(long ticks)
	{
		return (double)ticks * 1000.0 / (double)Stopwatch.Frequency;
	}

	internal void ResetWindow()
	{
		count = (omitted = 0);
	}

	internal void Begin(int frame, long now)
	{
		current = new Batch
		{
			Frame = frame
		};
		start = (last = now);
		inView = false;
		Array.Clear(totals, 0, 8);
	}

	internal void Mark(PhotonStep step)
	{
		Mark(step, Stopwatch.GetTimestamp());
	}

	internal void Mark(PhotonStep step, long now)
	{
		long num = now - last;
		totals[(int)step] += num;
		if (inView && num > longestStep)
		{
			longestStep = num;
			viewStep = step;
		}
		last = (detailStart = now);
	}

	internal void MarkDetail(PhotonDetail detail)
	{
		MarkDetail(detail, Stopwatch.GetTimestamp());
	}

	internal void MarkDetail(PhotonDetail detail, long now)
	{
		viewDetails[(int)detail] += now - detailStart;
		detailStart = now;
	}

	internal void BeginView()
	{
		viewStart = (detailStart = last);
		Array.Clear(viewDetails, 0, viewDetails.Length);
		longestStep = 0L;
		viewStep = PhotonStep.Index;
		current.Processed++;
		inView = true;
	}

	internal bool EndView(long now, PhotonStep finalStep = PhotonStep.Reconcile)
	{
		Mark(finalStep, now);
		inView = false;
		long num = now - viewStart;
		if (num <= current.LongestView)
		{
			return false;
		}
		current.LongestView = num;
		current.LongestStep = longestStep;
		current.Step = viewStep;
		Array.Copy(viewDetails, longestViewDetails, viewDetails.Length);
		return true;
	}

	internal void SetLongestView(int viewId, string kind)
	{
		current.ViewId = viewId;
		current.Kind = kind;
	}

	internal void End(long now)
	{
		Mark(PhotonStep.Finish, now);
		current.Total = now - start;
		if (Milliseconds(current.Total) < 5.0)
		{
			return;
		}
		int num = count;
		if (count == 32)
		{
			omitted++;
			num = 0;
			for (int i = 1; i < count; i++)
			{
				if (saved[i].Total < saved[num].Total)
				{
					num = i;
				}
			}
			if (current.Total <= saved[num].Total)
			{
				return;
			}
		}
		else
		{
			count++;
		}
		saved[num] = current;
		for (int j = 0; j < 8; j++)
		{
			savedTotals[num, j] = totals[j];
		}
		for (int k = 0; k < DetailNames.Length; k++)
		{
			savedDetails[num, k] = ((current.LongestView == 0L) ? 0 : longestViewDetails[k]);
		}
	}

	internal void AppendReport(StringBuilder output)
	{
		for (int i = 0; i < count; i++)
		{
			Batch batch = saved[i];
			output.AppendLine().AppendFormat(CultureInfo.InvariantCulture, "PhotonSlowBatch frame={0} processed={1} totalMs={2:F4} longestViewId={3} kind={4} viewMs={5:F4} viewStep={6} stepMs={7:F4}", batch.Frame, batch.Processed, Milliseconds(batch.Total), batch.ViewId, batch.Kind ?? "None", Milliseconds(batch.LongestView), (batch.Kind == null) ? "None" : StepNames[(int)batch.Step], Milliseconds(batch.LongestStep));
			for (int j = 0; j < 8; j++)
			{
				output.AppendFormat(CultureInfo.InvariantCulture, " {0}Ms={1:F4}", StepNames[j], Milliseconds(savedTotals[i, j]));
			}
			for (int k = 0; k < DetailNames.Length; k++)
			{
				output.AppendFormat(CultureInfo.InvariantCulture, " view{0}Ms={1:F4}", DetailNames[k], Milliseconds(savedDetails[i, k]));
			}
		}
		output.AppendLine().Append("photonSlowBatchThresholdMs=").Append(5.0.ToString(CultureInfo.InvariantCulture))
			.Append(" savedPhotonSlowBatches=")
			.Append(count)
			.Append(" omittedPhotonSlowBatches=")
			.Append(omitted);
	}
}
