using System;
using System.Threading.Tasks;
using Hung.UI;

namespace Hung.Tutorial.Kit
{
    /// <summary>
    /// Default canvas source for <see cref="TutorialUiBridge"/>: resolves canvases through the registered
    /// UI service (<see cref="UILocator.Service"/>), whose default prefab provider loads every canvas under
    /// <c>Resources/UI/</c>. The package ships <c>TutorialActionsCanvas</c> and <c>CallOutCanvas</c> there,
    /// so games need no canvas prefabs or loader of their own. The requested address is ignored.
    /// </summary>
    public sealed class ResourcesTutorialCanvasSource : IUIAcquisitionService
    {
        /// <summary>Shared stateless instance; used when a bridge is built without a canvas source.</summary>
        public static readonly ResourcesTutorialCanvasSource Instance = new ResourcesTutorialCanvasSource();

        /// <inheritdoc/>
        public Task<UIAcquireResult<T>> AcquireAsync<T>(string address) where T : UICanvas
        {
            Hung.Base.IUIService ui = UILocator.Service;
            if (ui == null)
                return Task.FromResult(UIAcquireResult<T>.Failed(address, UIAcquireFailure.LoadFailed, "UILocator.Service is not registered"));
            try
            {
                T canvas = ui.GetUI<T>();
                return Task.FromResult(canvas != null
                    ? UIAcquireResult<T>.Success(address, canvas)
                    : UIAcquireResult<T>.Failed(address, UIAcquireFailure.LoadFailed, $"No Resources/UI/{typeof(T).Name} prefab"));
            }
            catch (Exception e)
            {
                return Task.FromResult(UIAcquireResult<T>.Failed(address, UIAcquireFailure.LoadFailed, e.Message));
            }
        }
    }
}
