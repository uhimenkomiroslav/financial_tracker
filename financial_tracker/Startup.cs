using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(financial_tracker.Startup))]
namespace financial_tracker
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
