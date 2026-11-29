using System.Collections.Generic;

namespace WhereIsThing;

internal static class ThreatWarnings
{
	internal const bool DefaultEnabled = false;

	internal const int DefaultZombieWarningDistance = 30;

	internal const float ZombieExitMargin = 5f;

	internal const float ZombieCheckInterval = 0.25f;

	internal static ThreatKind FromSelection(HashSet<ThingSceneTargetType> targets)
	{
		ThreatKind threatKind = ThreatKind.None;
		if (targets.Contains(ThingSceneTargetType.Condor))
		{
			threatKind |= ThreatKind.Condor;
		}
		if (targets.Contains(ThingSceneTargetType.MushroomZombie))
		{
			threatKind |= ThreatKind.Zombie;
		}
		return threatKind;
	}

	internal static string Message(ThreatKind visible, bool chinese)
	{
		string text = string.Empty;
		if ((visible & ThreatKind.Condor) != 0)
		{
			text = (chinese ? "秃鹫正向你俯冲！" : "Condor diving at you!");
		}
		if ((visible & ThreatKind.Zombie) != 0)
		{
			text = AddLine(text, chinese ? "附近有蘑菇僵尸！" : "Mushroom zombie nearby!");
		}
		return text;
	}

	private static string AddLine(string text, string line)
	{
		if (text.Length != 0)
		{
			return text + "\n" + line;
		}
		return line;
	}
}
