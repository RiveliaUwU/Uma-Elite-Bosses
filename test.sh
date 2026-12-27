set -eu
cp dist/BepInEx/plugins/UmaBotAPI/UmaSpacing.dll refs/
mcs -r:refs/UmaSpacing.dll,refs/UnityEngine.CoreModule.dll,refs/BepInEx.Unity.IL2CPP.dll -out:refs/UnityEngine.AIModule.exe Test.cs
(cd refs && "${mono:-mono}" UnityEngine.AIModule.exe)
mcs -r:refs/UmaSpacing.dll -out:refs/WaveTest.exe WaveTest.cs
(cd refs && "${mono:-mono}" WaveTest.exe)
