using NUnit.Framework;
using UnityEngine;

/// <summary>Keeps the computer quiet while tests run. Outside any namespace, so it covers the whole assembly.</summary>
[SetUpFixture] public sealed class SilentTests
{
    [OneTimeSetUp] public void Mute() { AudioListener.volume = 0f;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.audioMasterMute = true;
#endif
    }
    [OneTimeTearDown] public void Restore() { AudioListener.volume = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.audioMasterMute = false;
#endif
    }
}
