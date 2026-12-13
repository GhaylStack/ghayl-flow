using System.Runtime.CompilerServices;
using GhaylFlow.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylFlow.Modules.Notifications.NotificationsModule), 750)]
[assembly: InternalsVisibleTo("Notifications.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
