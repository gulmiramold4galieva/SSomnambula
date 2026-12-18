using System;
using UnityEngine;

namespace SOM.Enemies
{
    /// <summary>
    /// Статическая «шина шума»: источник шума (ксерокс) вызывает Emit,
    /// все подписанные MonsterPatrol получают событие и идут проверять шум.
    /// Прямой связи Photocopier → MonsterPatrol нет — только через событие.
    /// </summary>
    public static class NoiseHandler
    {
        /// <summary>Событие шума; параметр — мировая позиция источника.</summary>
        public static event Action<Vector3> OnNoise;

        /// <summary>
        /// Рассылает шум всем монстрам в сцене.
        /// Вызывается Photocopier при запуске печати.
        /// </summary>
        /// <param name="position">Позиция источника шума.</param>
        public static void Emit(Vector3 position)
        {
            OnNoise?.Invoke(position);
        }
    }
}
