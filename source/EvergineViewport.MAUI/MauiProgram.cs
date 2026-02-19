
using CommunityToolkit.Maui;
using EvergineViewport.MAUI.ViewModels;
using Main.Evergine;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace Main
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            //InitializeNativeDependencies();
            //We might need to initialize other native dependencies here in the future, speceifically when shipping the package

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()

                .UseMauiEvergine()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });
            builder.Services.AddSingleton<MainViewModel>();
            builder.Services.AddSingleton<MainPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }


        public static void InitializeNativeDependencies()
        {
            try
            {
                // 1. HARDCODE THE PATH to the MATLAB Runtime DLL (R2023b = v23.2)
                // Verify this path exists on your machine!
                string matlabRuntimeDll = @"C:\Program Files\MATLAB\MATLAB Runtime\R2023b\runtime\win64\mclmcrrt23_2.dll";

                if (File.Exists(matlabRuntimeDll))
                {
                    System.Diagnostics.Debug.WriteLine($"[NATIVE] Force-loading MATLAB Runtime: {matlabRuntimeDll}");
                    NativeLibrary.Load(matlabRuntimeDll);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[NATIVE] CRITICAL ERROR: MATLAB Runtime not found at {matlabRuntimeDll}");
                }

                string basePath = AppDomain.CurrentDomain.BaseDirectory;

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NATIVE] LOAD FAILURE: {ex.Message}");
            }
        }

    }
}