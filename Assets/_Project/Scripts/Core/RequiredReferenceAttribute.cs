using System;

namespace MidnightProtocol
{
    /// <summary>
    /// Помечает сериализуемое поле со ссылкой на UnityEngine.Object как обязательное для проверки сцены.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RequiredReferenceAttribute : Attribute
    {
    }
}
