using System.Runtime.CompilerServices;
using GhaylFlow.Framework.Web.Modules;

[assembly: GhaylModule(typeof(GhaylFlow.Modules.Chat.ChatModule), 800)]
[assembly: InternalsVisibleTo("Chat.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
