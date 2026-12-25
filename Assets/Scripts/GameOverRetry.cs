using UnityEngine;

// Для кнопки «ПОПРОБОВАТЬ СНОВА» на экране GameOver (сцена Леры):
// игра загружается заново, Марк появляется на последнем чекпоинте.
public class GameOverRetry : MonoBehaviour
{
    public void Retry() => GameProgress.Retry();
}
