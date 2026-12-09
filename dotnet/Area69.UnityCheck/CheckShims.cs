// Compile-check shims ONLY (this file is never part of the Unity project).
//
// The reference assemblies in dotnet/refs come from a desktop player, which does not contain the
// mobile-only UnityEngine.Handheld class. Unity's Editor and Android player assemblies do. The
// shim lets the "#if UNITY_ANDROID" branch that calls Handheld.Vibrate() be compiled here.
namespace UnityEngine
{
    public static class Handheld
    {
        public static void Vibrate() { }
    }
}
