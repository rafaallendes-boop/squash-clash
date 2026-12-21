using NUnit.Framework;
using UnityEngine;

// SP-98 (spec 2026-12-21-assisted-shot-default-pause-tutorial.md §3.1): with «Golpe asistido» on when no choice is stored, the whole
// SquashClash.Runtime.Tests run stores an explicit off, as ZDeviceFixture stores «Prepara el partido» off. The scenarios written when no key
// meant off keep measuring what they measured; a test of the first launch deletes the key itself and restores it. The editor's own value is
// put back at the end of the run. In the global namespace, so it wraps every fixture of the assembly.
[SetUpFixture]
public sealed class AssistedShotSuitePin
{
    private const string Key = "sc.shot.assisted";
    private int? saved;

    [OneTimeSetUp] public void PinOff()
    {
        saved = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : (int?)null;
        PlayerPrefs.SetInt(Key, 0);
        PlayerPrefs.Save();
    }

    [OneTimeTearDown] public void Restore()
    {
        if (saved.HasValue) PlayerPrefs.SetInt(Key, saved.Value);
        else PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
