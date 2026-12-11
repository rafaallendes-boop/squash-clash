using UnityEngine;
namespace SquashClash.Runtime.App
{
    // «Reto entre compañeros» (docs/reviews/2026-12-11-reto.md): how a challenge leaves the phone, with no plugin. The text goes to the
    // clipboard and the card says to paste it into WhatsApp. The app opens no link: StorePrepTests bans Application.OpenURL in shipped code,
    // so the game never sends anything off the phone by itself. A no-op in the Editor and in batch mode (tests, AutoQA): nothing is copied.
    // Tests replace the step with Copy, which then runs everywhere; null puts the device's own back.
    public static class ChallengeShare
    {
        public static System.Action<string> Copy;
        public static bool Active=>!Application.isEditor&&!Application.isBatchMode;
        public static void Send(string text)
        {
            if(string.IsNullOrEmpty(text))return;
            if(Copy!=null)Copy(text);else if(Active)GUIUtility.systemCopyBuffer=text;
        }
    }
}
