using Microsoft.Maui;
using Microsoft.Maui.Handlers;

namespace Main.Evergine
{
    public partial class EvergineViewHandler
    {
        public static IPropertyMapper<EvergineView, EvergineViewHandler> PropertyMapper = new PropertyMapper<EvergineView, EvergineViewHandler>(ViewMapper)
        {
            [nameof(EvergineView.Application)] = MapApplication,
        };

        public static CommandMapper<EvergineView, EvergineViewHandler> CommandMapper = new(ViewCommandMapper);
    }
}
