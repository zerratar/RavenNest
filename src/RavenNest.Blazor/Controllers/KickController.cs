using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using RavenNest.BusinessLogic.Kick;

namespace RavenNest.Blazor.Controllers
{
    /// <summary>
    ///     Kick's webhooks (the URL set in the Kick app's developer settings: https://www.ravenfall.stream/api/kick): chat messages of the streamers who use
    ///     Kick chat. Checked and handed to the bot by <see cref="KickChat"/>.
    /// </summary>
    [Route("api/kick")]
    [ApiController]
    public class KickController : ControllerBase
    {
        private readonly KickChat kickChat;

        public KickController(KickChat kickChat)
        {
            this.kickChat = kickChat;
        }

        // the Kick app is set to /api/kick; /api/kick/webhook works too
        [HttpPost("")]
        [HttpPost("webhook")]
        public async Task<IActionResult> Webhook()
        {
            // the signature covers the exact bytes Kick sent, so the body is read raw
            string body;
            using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
                body = await reader.ReadToEndAsync();

            var ok = await kickChat.HandleWebhookAsync(
                Request.Headers["Kick-Event-Message-Id"],
                Request.Headers["Kick-Event-Message-Timestamp"],
                Request.Headers["Kick-Event-Signature"],
                Request.Headers["Kick-Event-Type"],
                body);

            return ok ? Ok() : Unauthorized();
        }
    }
}
