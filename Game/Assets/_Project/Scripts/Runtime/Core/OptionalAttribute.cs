using System;
using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// Marks an object reference that may be left empty on purpose. The wiring tests check that
    /// every other reference on DEEPFALL components is assigned.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class OptionalAttribute : PropertyAttribute
    {
    }
}
