using CommunityToolkit.Mvvm.Input;
using DEA.Models;

namespace DEA.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}