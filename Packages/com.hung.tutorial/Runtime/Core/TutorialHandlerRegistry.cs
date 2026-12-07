using System;
using System.Collections.Generic;

namespace Hung.Tutorial.Core
{
    public sealed class TutorialHandlerRegistry
    {
        readonly Dictionary<string, ITutorialNodeHandler> _handlers = new Dictionary<string, ITutorialNodeHandler>();

        public void Register(ITutorialNodeHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (_handlers.ContainsKey(handler.TypeId))
                throw new InvalidOperationException($"Handler type '{handler.TypeId}' is already registered.");
            _handlers[handler.TypeId] = handler;
        }

        public bool TryGet(string typeId, out ITutorialNodeHandler handler) => _handlers.TryGetValue(typeId, out handler);

        public ITutorialNodeHandler GetRequired(string typeId)
        {
            if (!_handlers.TryGetValue(typeId, out ITutorialNodeHandler handler))
                throw new InvalidOperationException($"No handler registered for type '{typeId}'.");
            return handler;
        }
    }
}
