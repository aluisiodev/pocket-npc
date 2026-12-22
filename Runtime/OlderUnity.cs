#if !UNITY_6000_5_OR_NEWER
using System;

namespace Unity.Scripting.LifecycleManagement
{
    /// <summary>Since 6.5, Unity asks which static fields may keep their value from one Play to the next. Older versions do not have this attribute.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Event)]
    sealed class NoAutoStaticsCleanupAttribute : Attribute { }
}
#endif
