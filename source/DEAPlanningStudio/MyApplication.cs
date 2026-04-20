#nullable enable

using Evergine.Common.IO;
using Evergine.Framework;
using Evergine.Framework.Services;
using Evergine.Framework.Threading;
using System;

namespace DEAPlanningStudio
{
    public partial class MyApplication : Application
    {

        public HipViewerScene ViewerScene { get; private set; } = null!;

        // Optional: notify MAUI when the scene is ready
        public event EventHandler? SceneReady;

        public MyApplication()
        {
            this.Container.Register<Settings>();
            this.Container.Register<Clock>();
            this.Container.Register<TimerFactory>();
            this.Container.Register<Evergine.Framework.Services.Random>();
            this.Container.Register<ErrorHandler>();
            this.Container.Register<ScreenContextManager>();
            this.Container.Register<GraphicsPresenter>();
            this.Container.Register<AssetsDirectory>();
            this.Container.Register<AssetsService>();
            this.Container.Register<ForegroundTaskSchedulerService>();
            this.Container.Register<WorkActionScheduler>();
        }

        public override void Initialize()
        {
            base.Initialize();

            // Get ScreenContextManager
            var screenContextManager = this.Container.Resolve<ScreenContextManager>();
            // Create one scene and keep a reference to it
            ViewerScene = new HipViewerScene();

            var screenContext = new ScreenContext(ViewerScene);
            screenContextManager.To(screenContext);

            SceneReady?.Invoke(this, EventArgs.Empty);
        }
    }
}



