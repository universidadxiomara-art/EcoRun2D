using UnityEngine;

public class LevelMusicInitializer : MonoBehaviour
{
    void Start()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayGameplayMusic();
        }
    }
}