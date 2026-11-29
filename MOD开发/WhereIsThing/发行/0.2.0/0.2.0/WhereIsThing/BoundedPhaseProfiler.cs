using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace WhereIsThing;

internal sealed class BoundedPhaseProfiler
{
	internal struct Context
	{
		internal int Objects;

		internal int Labels;

		internal int Selection;

		internal int Scene;

		internal int SelectedItems;

		internal int LocationScopes;

		internal int MapScope;

		internal int Frame;

		public override string ToString()
		{
			return "objects=" + Objects + " labels=" + Labels + " selection=" + Selection + " scene=" + Scene + " selectedItems=" + SelectedItems + " locationScopes=" + LocationScopes + " mapScope=" + MapScope + " frame=" + Frame;
		}
	}

	internal struct Scope : IDisposable
	{
		private readonly BoundedPhaseProfiler owner;

		private readonly long started;

		private readonly int stage;

		private readonly int generation;

		internal Scope(BoundedPhaseProfiler owner, int stage)
		{
			this.owner = owner;
			this.stage = stage;
			generation = owner.generation;
			started = Stopwatch.GetTimestamp();
		}

		public void Dispose()
		{
			if (owner != null && owner.Active && owner.generation == generation)
			{
				owner.Observe(stage, (double)(Stopwatch.GetTimestamp() - started) * 1000.0 / (double)Stopwatch.Frequency);
			}
		}
	}

	private struct DiscoveryFrame
	{
		internal Context Context;

		internal double UpdateMs;

		internal double StatueMs;

		internal double CleanupMs;

		internal double ProjectionMs;

		internal bool ScannedStatues;

		internal bool RanCleanup;
	}

	private const int Buckets = 64;

	private readonly string[] names;

	private readonly long[] counts;

	private readonly long[] histogram;

	private readonly double[] total;

	private readonly double[] maximum;

	private readonly Context[] peak;

	private readonly DiscoveryFrame[] discoveryFrames = new DiscoveryFrame[128];

	private readonly int updateStage;

	private readonly int statueStage;

	private readonly int cleanupStage;

	private readonly int projectionStage;

	private DiscoveryFrame currentFrame;

	private int discoveryFrameCount;

	private int omittedDiscoveryFrames;

	private readonly int[] gc;

	private int thread;

	private int generation;

	private double started;

	private double deadline;

	private bool armed;

	internal readonly ScanCoverage Coverage = new ScanCoverage();

	internal readonly PhotonBatchProfiler Photon = new PhotonBatchProfiler();

	internal readonly ProjectionProfiler Projection = new ProjectionProfiler();

	private Context current;

	internal bool Active { get; private set; }

	internal Context Current
	{
		get
		{
			return current;
		}
		set
		{
			current = value;
			Coverage.SetContext(value.Scene, value.Selection);
		}
	}

	internal string LastReport { get; private set; } = "";

	internal static string SaveReport(string directory, string report)
	{
		Directory.CreateDirectory(directory);
		string arg = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
		string text = Path.Combine(directory, $"phase-{arg}-{Guid.NewGuid():N}.txt");
		File.WriteAllText(text, report, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return text;
	}

	internal BoundedPhaseProfiler(params string[] names)
	{
		this.names = names;
		counts = new long[names.Length];
		histogram = new long[names.Length * 64];
		total = new double[names.Length];
		maximum = new double[names.Length];
		peak = new Context[names.Length];
		gc = new int[GC.MaxGeneration + 1];
		updateStage = Array.IndexOf(names, "Update");
		statueStage = Array.IndexOf(names, "Scene00Statues");
		cleanupStage = Array.IndexOf(names, "NetworkCleanup");
		projectionStage = Array.IndexOf(names, "LabelProjection");
	}

	internal Scope Measure(int stage)
	{
		if (!Active || Thread.CurrentThread.ManagedThreadId != thread)
		{
			return default;
		}
		return new Scope(this, stage);
	}

	internal bool Tick(bool requested, double seconds, double now, Action<string> output, bool scanActive = true)
	{
		if (!requested)
		{
			armed = false;
			if (Active)
			{
				Stop(now, output, "disabled");
			}
			return false;
		}
		if (!armed)
		{
			if (!scanActive)
			{
				return false;
			}
			StartWindow(seconds, now);
		}
		if (now < deadline)
		{
			return false;
		}
		Stop(now, output, "timeout");
		return true;
	}

	internal void StartWindow(double seconds, double now)
	{
		bool flag = (Active = true);
		armed = flag;
		Coverage.Start();
		Photon.ResetWindow();
		Projection.ResetWindow();
		thread = Thread.CurrentThread.ManagedThreadId;
		generation++;
		currentFrame = default;
		discoveryFrameCount = (omittedDiscoveryFrames = 0);
		started = now;
		deadline = now + Math.Max(30.0, Math.Min(60.0, double.IsNaN(seconds) ? 45.0 : seconds));
		Array.Clear(counts, 0, counts.Length);
		Array.Clear(histogram, 0, histogram.Length);
		Array.Clear(total, 0, total.Length);
		Array.Clear(maximum, 0, maximum.Length);
		Array.Clear(peak, 0, peak.Length);
		for (int i = 0; i < gc.Length; i++)
		{
			gc[i] = GC.CollectionCount(i);
		}
	}

	internal void Observe(int stage, double milliseconds)
	{
		if (!Active || Thread.CurrentThread.ManagedThreadId != thread || stage < 0 || stage >= names.Length || double.IsNaN(milliseconds) || double.IsInfinity(milliseconds) || milliseconds < 0.0)
		{
			return;
		}
		counts[stage]++;
		total[stage] += milliseconds;
		if (milliseconds >= maximum[stage])
		{
			maximum[stage] = milliseconds;
			peak[stage] = Current;
		}
		int num = ((!(milliseconds <= 0.001)) ? Math.Min(63, (int)Math.Ceiling(Math.Log(milliseconds / 0.001, 2.0) * 3.0)) : 0);
		histogram[stage * 64 + num]++;
		if (stage == statueStage)
		{
			currentFrame.ScannedStatues = true;
			currentFrame.StatueMs += milliseconds;
		}
		else if (stage == cleanupStage)
		{
			currentFrame.RanCleanup = true;
			currentFrame.CleanupMs += milliseconds;
		}
		else if (stage == projectionStage)
		{
			currentFrame.ProjectionMs += milliseconds;
		}
		else
		{
			if (stage != updateStage)
			{
				return;
			}
			if (currentFrame.ScannedStatues || currentFrame.RanCleanup)
			{
				currentFrame.Context = Current;
				currentFrame.UpdateMs = milliseconds;
				if (discoveryFrameCount < discoveryFrames.Length)
				{
					discoveryFrames[discoveryFrameCount++] = currentFrame;
				}
				else
				{
					omittedDiscoveryFrames++;
				}
			}
			currentFrame = default;
		}
	}

	internal double P95Upper(int stage)
	{
		long num = (long)Math.Ceiling((double)counts[stage] * 0.95);
		long num2 = 0L;
		if (num == 0L)
		{
			return 0.0;
		}
		for (int i = 0; i < 64; i++)
		{
			num2 += histogram[stage * 64 + i];
			if (num2 >= num)
			{
				if (i != 63)
				{
					return Math.Min(maximum[stage], 0.001 * Math.Pow(2.0, (double)i / 3.0));
				}
				return maximum[stage];
			}
		}
		return maximum[stage];
	}

	internal void Stop(double now, Action<string> output, string reason)
	{
		if (!Active)
		{
			return;
		}
		Active = false;
		StringBuilder stringBuilder = new StringBuilder("PhaseTiming schema=1 reason=").Append(reason).Append(" durationSeconds=").Append((now - started).ToString("F3", CultureInfo.InvariantCulture));
		stringBuilder.Append(" nested=true; do not sum stages; P95UpperMs is a histogram bound; GC deltas are counts, not pause durations.");
		for (int i = 0; i < gc.Length; i++)
		{
			stringBuilder.Append(" gc").Append(i).Append('=')
				.Append(GC.CollectionCount(i) - gc[i]);
		}
		for (int j = 0; j < names.Length; j++)
		{
			if (counts[j] != 0L)
			{
				stringBuilder.AppendLine().Append(names[j]).Append(" Count=")
					.Append(counts[j])
					.Append(" TotalMs=")
					.Append(total[j].ToString("F6", CultureInfo.InvariantCulture))
					.Append(" MaxMs=")
					.Append(maximum[j].ToString("F6", CultureInfo.InvariantCulture))
					.Append(" P95UpperMs=")
					.Append(P95Upper(j).ToString("F6", CultureInfo.InvariantCulture))
					.Append(" peakContext{")
					.Append(peak[j])
					.Append('}');
			}
		}
		for (int k = 0; k < discoveryFrameCount; k++)
		{
			DiscoveryFrame discoveryFrame = discoveryFrames[k];
			stringBuilder.AppendLine().AppendFormat(CultureInfo.InvariantCulture, "DiscoveryFrame {0} scannedStatues={1} ranCleanup={2} updateMs={3:F4} statueMs={4:F4} cleanupMs={5:F4} projectionMs={6:F4}", discoveryFrame.Context, discoveryFrame.ScannedStatues, discoveryFrame.RanCleanup, discoveryFrame.UpdateMs, discoveryFrame.StatueMs, discoveryFrame.CleanupMs, discoveryFrame.ProjectionMs);
		}
		stringBuilder.AppendLine().Append("omittedDiscoveryFrames=").Append(omittedDiscoveryFrames);
		Coverage.Finish(stringBuilder);
		Photon.AppendReport(stringBuilder);
		Projection.AppendReport(stringBuilder);
		LastReport = stringBuilder.ToString();
		output?.Invoke(LastReport);
	}
}
