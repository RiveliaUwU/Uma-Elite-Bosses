set -eu
mkdir -p refs dist/BepInEx/plugins/UmaBotAPI
for name in BepInEx.Core BepInEx.Unity.IL2CPP UnityEngine.CoreModule; do
 mcs -target:library -out:refs/$name.dll $name.cs
done
mcs -optimize+ -target:library -r:refs/BepInEx.Core.dll,refs/BepInEx.Unity.IL2CPP.dll,refs/UnityEngine.CoreModule.dll -out:dist/BepInEx/plugins/UmaBotAPI/UmaSpacing.dll Spacing.cs WaveBridge.cs Patrol.cs
