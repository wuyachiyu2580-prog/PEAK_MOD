using System;

namespace WhereIsThing;

[Flags]
internal enum ThingLocationScope
{
	None = 0,
	Ground = 1,
	Held = 2,
	Backpack = 4,
	Luggage = 8,
	Statue = 0x10
}
