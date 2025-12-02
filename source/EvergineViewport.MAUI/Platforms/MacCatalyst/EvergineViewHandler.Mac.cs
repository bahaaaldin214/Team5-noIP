using Evergine.Common.Graphics;
using Evergine.Framework.Graphics;
using Evergine.Framework.Services;
using Evergine.Metal;
using Evergine.iOS;
using Microsoft.Maui.Handlers;
using UIKit;
using Foundation;
using CoreAnimation;

namespace Main.Evergine
{
    public partial class EvergineViewHandler : ViewHandler<EvergineView, UIView>
    {
        private UIView _nativeView;
        private bool _isViewLoaded;
        private bool _isEvergineInitialized;

        public EvergineViewHandler(IPropertyMapper mapper, CommandMapper commandMapper = null)
            : base(mapper, commandMapper)
        {
        }

        protected override UIView CreatePlatformView()
        {
            // Create a standard UIView to host the Metal layer
            _nativeView = new UIView();
            return _nativeView;
        }

        protected override void ConnectHandler(UIView platformView)
        {
            base.ConnectHandler(platformView);
            _isViewLoaded = true;

            // Trigger the mapping to Initialize Evergine
            UpdateValue(nameof(EvergineView.Application));
        }

        protected override void DisconnectHandler(UIView platformView)
        {
            base.DisconnectHandler(platformView);
            _isViewLoaded = false;
        }

        public static void MapApplication(EvergineViewHandler handler, EvergineView view)
        {
            if (!handler._isViewLoaded || view.Application == null || handler._isEvergineInitialized)
            {
                return;
            }

            handler.InitializeEvergine(view.Application);
        }

        private void InitializeEvergine(global::Evergine.Framework.Application application)
        {
            // 1. Create Graphics Context (Metal)
            var graphicsContext = new MetalGraphicsContext();
            application.Container.RegisterInstance(graphicsContext);
            graphicsContext.CreateDevice();

            // 2. Create Windows System (iOS/Catalyst shared)
            var windowsSystem = new iOSWindowsSystem();
            application.Container.RegisterInstance(windowsSystem);

            // 3. Create Surface and SwapChain
            var surface = (iOSSurface)windowsSystem.CreateSurface(_nativeView);
            ConfigureGraphicsContext(application, surface);

            // 4. Run the loop
            // Note: iOS/Mac run loop is handled by the OS, so we hook into Update/Draw
            windowsSystem.Run(
                () => application.Initialize(),
                () =>
                {
                    var gameTime = System.TimeSpan.FromSeconds(1.0 / 60.0); // Simplified timing
                    application.UpdateFrame(gameTime);
                    application.DrawFrame(gameTime);
                });

            _isEvergineInitialized = true;
        }

        private void ConfigureGraphicsContext(global::Evergine.Framework.Application application, iOSSurface surface)
        {
            var graphicsContext = application.Container.Resolve<GraphicsContext>();

            var swapChainDescription = new SwapChainDescription()
            {
                SurfaceInfo = surface.SurfaceInfo,
                Width = surface.Width,
                Height = surface.Height,
                ColorTargetFormat = PixelFormat.R8G8B8A8_UNorm,
                ColorTargetFlags = TextureFlags.RenderTarget | TextureFlags.ShaderResource,
                DepthStencilTargetFormat = PixelFormat.D24_UNorm_S8_UInt,
                DepthStencilTargetFlags = TextureFlags.DepthStencil,
                SampleCount = TextureSampleCount.None,
                IsWindowed = true,
                RefreshRate = 60,
            };

            var swapChain = graphicsContext.CreateSwapChain(swapChainDescription);
            swapChain.VerticalSync = true;
            surface.NativeSurface.SwapChain = swapChain;

            var graphicsPresenter = application.Container.Resolve<GraphicsPresenter>();
            var firstDisplay = new Display(surface, swapChain);
            graphicsPresenter.AddDisplay("DefaultDisplay", firstDisplay);
        }
    }
}