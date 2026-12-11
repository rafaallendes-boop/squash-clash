using SquashClash.Core.Rally;
using UnityEngine;
namespace SquashClash.Runtime.App
{
    // «Reto entre compañeros» (docs/reviews/2026-12-11-reto.md): how a challenge leaves the phone, with no plugin. The text goes to the
    // clipboard (so it can be pasted anywhere) and WhatsApp opens with it through its documented share link (ChallengeCode.WhatsAppUrl);
    // without WhatsApp, iOS opens that link in Safari. A no-op in the Editor and in batch mode (tests, AutoQA): nothing is copied or opened.
    // Tests replace either step with Copy / Open, which then run everywhere; null puts the device's own back.
    public static class ChallengeShare
    {
        public static System.Action<string> Copy,Open;
        public static bool Active=>!Application.isEditor&&!Application.isBatchMode;
        public static void Send(string text)
        {
            if(string.IsNullOrEmpty(text))return;
            if(Copy!=null)Copy(text);else if(Active)GUIUtility.systemCopyBuffer=text;
            string url=ChallengeCode.WhatsAppUrl(text);
            if(Open!=null)Open(url);else if(Active)Application.OpenURL(url);
        }
    }
}
