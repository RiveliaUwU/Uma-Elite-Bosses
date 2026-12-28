set -eu
mkdir -p refs dist/BepInEx/plugins/UmaBotAPI
mcs -target:library -out:refs/BepInEx.Core.dll BepInEx.Core.cs
mcs -target:library -out:refs/UnityEngine.CoreModule.dll UnityEngine.CoreModule.cs
mcs -target:library -out:refs/BepInEx.Unity.IL2CPP.dll -r:refs/BepInEx.Core.dll,refs/UnityEngine.CoreModule.dll BepInEx.Unity.IL2CPP.cs
mcs -target:library -out:refs/UnityEngine.IMGUIModule.dll -r:refs/UnityEngine.CoreModule.dll UnityEngine.IMGUIModule.cs
mcs -optimize+ -target:library -r:refs/BepInEx.Core.dll,refs/BepInEx.Unity.IL2CPP.dll,refs/UnityEngine.CoreModule.dll,refs/UnityEngine.IMGUIModule.dll -out:dist/BepInEx/plugins/UmaBotAPI/UmaSpacing.dll Spacing.cs SpawnMenu.cs WaveBridge.cs Patrol.cs
