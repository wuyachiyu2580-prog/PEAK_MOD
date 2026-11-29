using UnityEngine;

namespace WhereIsThing
{
    public sealed partial class WhereIsThingPlugin
    {
        private LabelOutcome? RefreshLuggageLabel(Luggage luggage)
        {
            if (luggage == null || !luggage.gameObject.activeInHierarchy) return null;
            Peak.TrickLuggage trap;
            ThingLuggageType type;
            if (_selectedSceneTargetTypes.Contains(ThingSceneTargetType.TrapChest))
            {
                trap = luggage.GetComponentInChildren<Peak.TrickLuggage>(true);
                if (trap == null && _selectedLuggageTypes.Count == 0) return null;
                type = ThingCatalog.GetLuggageType(luggage);
                if (trap == null && !_selectedLuggageTypes.Contains(type)) return null;
            }
            else
            {
                type = ThingCatalog.GetLuggageType(luggage);
                if (!_selectedLuggageTypes.Contains(type)) return null;
                trap = luggage.GetComponentInChildren<Peak.TrickLuggage>(true);
            }
            if (luggage.IsOpen && !IsTrapActive(trap)) return null;
            return AddLuggageLabel(luggage, type, trap);
        }

        private LabelOutcome AddLuggageLabel(Luggage luggage, ThingLuggageType type, Peak.TrickLuggage trap)
        {
            bool IsValid() => luggage != null && luggage.gameObject.activeInHierarchy &&
                (_selectedLuggageTypes.Contains(type) || (trap != null && _selectedSceneTargetTypes.Contains(ThingSceneTargetType.TrapChest))) &&
                (!luggage.IsOpen || IsTrapActive(trap));
            string key = "luggage:" + luggage.GetInstanceID();
            return AddLabel(key, luggage.transform, delegate
            {
                string name = trap != null
                    ? ThingCatalog.GetSceneTargetDisplayName(ThingSceneTargetType.TrapChest, _nameLanguage.Value)
                    : _nameLanguage.Value == ThingNameLanguage.Game ? luggage.GetName()
                    : ThingCatalog.GetLuggageDisplayName(type, _nameLanguage.Value);
                if (trap != null && luggage.IsOpen && IsTrapActive(trap)) name += "\n" + ThingCatalog.GetActiveTrapSuffix(_nameLanguage.Value);
                return name;
            }, IsValid, () => luggage.Center(), colorId: trap == null ? LuggageColorId(type) : SceneColorId(ThingSceneTargetType.TrapChest));
        }

        private static bool IsTrapActive(Peak.TrickLuggage trap)
        {
            return trap != null && trap.isActiveAndEnabled && trap.statusField != null &&
                trap.statusField.isActiveAndEnabled;
        }
    }
}
