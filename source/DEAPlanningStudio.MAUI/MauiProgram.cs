
using CommunityToolkit.Maui;
using DEAPlanningStudio.MAUI.Services;
using DEAPlanningStudio.MAUI.ViewModels;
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
            builder.Services.AddSingleton<PatientListViewModel>();
            builder.Services.AddSingleton<MainViewModel>();
            builder.Services.AddTransient<WorkflowPage>();
            builder.Services.AddSingleton<MainPage>();

#if DEBUG
            builder.Logging.AddDebug();
            try
            {
                Native.DebugDependencies();
                 
            } catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NATIVE] DEBUG FAILURE: {ex.Message}");
            }
#endif

            return builder.Build();
        }


        public static void InitializeNativeDependencies()
        {
            try
            {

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

