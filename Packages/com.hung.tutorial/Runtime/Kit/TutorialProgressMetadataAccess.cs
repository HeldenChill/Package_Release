using System.Linq;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.Kit
{
    /// <summary>
    /// Typed key/value access over <see cref="TutorialProgress.Metadata"/>, the durable store the
    /// runtime already persists flow completion into. Use it for game recovery state that must
    /// outlive a lost event or an app restart, without a second persistence mechanism.
    /// </summary>
    public class TutorialProgressMetadataAccess
    {
        readonly ITutorialProgressStore _store;

        public TutorialProgressMetadataAccess(ITutorialProgressStore store)
        {
            _store = store;
        }

        public bool GetBool(string key) => Get(key) == "true";

        public string Get(string key)
        {
            TutorialProgress progress = _store.Load();
            return progress.Metadata.FirstOrDefault(m => m.Key == key)?.Value;
        }

        public void SetBool(string key, bool value) => Set(key, value ? "true" : "false");

        public void Set(string key, string value)
        {
            TutorialProgress progress = _store.Load();
            TutorialProgressMetadata existing = progress.Metadata.FirstOrDefault(m => m.Key == key);
            if (existing != null) existing.Value = value;
            else progress.Metadata.Add(new TutorialProgressMetadata { Key = key, Value = value });
            _store.Save(progress);
        }

        public void Remove(params string[] keys)
        {
            TutorialProgress progress = _store.Load();
            progress.Metadata.RemoveAll(item => keys.Contains(item.Key));
            _store.Save(progress);
        }

        public bool IsMandatoryFlowCompleted(string flowId)
        {
            TutorialProgress progress = _store.Load();
            return progress.CompletedMandatoryFlowIds.Contains(flowId);
        }
    }
}
