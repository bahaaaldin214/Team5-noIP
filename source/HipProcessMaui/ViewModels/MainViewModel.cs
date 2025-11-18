using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HipProcessMaui.Services;


namespace HipProcessMaui.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly INativeBridgeService _native;
        private CancellationTokenSource? _cts;

        [ObservableProperty] private double _progress;
        [ObservableProperty] private string _status = "Idle";

        public MainViewModel(INativeBridgeService native)
        {

            Console.WriteLine("Created");
            _native = native;
            _native.SetLogger((lvl, msg) => System.Diagnostics.Debug.WriteLine($"[{lvl}] {msg}"));
            _native.SetProgress(new Progress<(double f, string? m)>(p =>
            {
                Progress = p.f;
                Status = p.m ?? $"Progress: {p.f:P0}";
            }));
        }

        [RelayCommand]
        private async Task RunPipelineAsync()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();

            try
            {
                Status = "Loading mesh…";
                using var mesh = await _native.LoadMeshAsync("/path/to/input.stl", _cts.Token);

                Status = "Preprocessing…";
                _native.Preprocess(mesh);

                Status = "PAO cut…";
                var pao = _native.PaoCut(mesh, new PaoParams
                {
                    CutThicknessMm = 2.0,
                    ToolRadiusMm = 0.5,
                    EnableSmoothing = 1,
                    SmoothLambda = 0.1
                });

                Status = "DEA solve…";
                var res = await _native.DeaSolveAsync(pao, new DeaParams
                {
                    MaxIters = 2000,
                    Tolerance = 1e-6,
                    StepSize = 0.05,
                    Threads = 0,
                    EnableCollisionChecks = 1
                }, _cts.Token);

                Status = "Fetching results…";
                var field = _native.GetScalarField(res);
                // TODO: bind to charts/colormaps in UI
                Status = $"Done. Field samples: {field.Length}";
            }
            catch (OperationCanceledException)
            {
                Status = "Canceled.";
            }
            catch (Exception ex)
            {
                Status = $"Error: {ex.Message}";
            }
        }

        [RelayCommand]
        private void Cancel() => _cts?.Cancel();
    }
}
